using DungeonVTT.Core.Enums;
using HellcifeBit.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HellcifeBit.Server.Hubs;

/// <summary>
/// Hub SignalR central do jogo.
/// [Authorize] garante que apenas usuários com JWT válido podem se conectar.
/// UsuarioId é extraído do Claims — NUNCA aceito como parâmetro do cliente.
/// </summary>
[Authorize]
public class GameHub : Hub
{
    private readonly GerenciadorSalas _salas;
    private const int MaxLogLength = 500; // limite para flood/XSS via EnviarLog

    public GameHub(GerenciadorSalas salas)
    {
        _salas = salas;
    }

    // ── Identidade do usuário autenticado ────────────────────────────────────

    private string Apelido =>
        Context.User?.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
        ?? Context.ConnectionId[..8];

    private int? UsuarioId
    {
        get
        {
            var claim = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out int id) ? id : null;
        }
    }

    // ── Gestão de Salas ───────────────────────────────────────────────────────

    public async Task CriarSala()
    {
        // FIX: Apelido e UsuarioId vêm do Claims JWT — não do cliente
        var sala = _salas.CriarSala(Context.ConnectionId, Apelido, UsuarioId);
        await Groups.AddToGroupAsync(Context.ConnectionId, sala.Id);
        await Clients.Caller.SendAsync("SalaAtualizada", sala);
    }

    public async Task EntrarSala(string codigoSala)
    {
        // FIX: usa tupla retornada por EntrarNaSala — sem .Last() race condition
        var (sala, novoJogador) = _salas.EntrarNaSala(codigoSala, Context.ConnectionId, Apelido, UsuarioId);
        if (sala == null || novoJogador == null)
        {
            await Clients.Caller.SendAsync("ErroServidor", "Sala não encontrada ou cheia.");
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, sala.Id);
        await Clients.Group(sala.Id).SendAsync("JogadorEntrou", novoJogador);
        await Clients.Group(sala.Id).SendAsync("SalaAtualizada", sala);
    }

    public async Task SelecionarClasse(ClassePersonagem classe)
    {
        var sala = _salas.ObterSalaPorConexao(Context.ConnectionId);
        if (sala == null) return;

        _salas.SelecionarPersonagem(Context.ConnectionId, classe);
        await Clients.Group(sala.Id).SendAsync("SalaAtualizada", sala);
    }

    public async Task AlternarPronto()
    {
        var sala = _salas.ObterSalaPorConexao(Context.ConnectionId);
        if (sala == null) return;

        _salas.AlternarPronto(Context.ConnectionId);
        await Clients.Group(sala.Id).SendAsync("SalaAtualizada", sala);
    }

    public async Task IniciarCampanha()
    {
        var sala = _salas.ObterSalaPorConexao(Context.ConnectionId);
        if (sala == null) return;

        // FIX: IniciarCampanha no GerenciadorSalas é atômico — verifica host + PodeIniciar internamente
        var jogador = sala.Jogadores.FirstOrDefault(j => j.ConnectionId == Context.ConnectionId);
        if (jogador == null || !jogador.IsHost) return;

        _salas.IniciarCampanha(sala.Id);

        if (sala.Campanha != null)
        {
            await Clients.Group(sala.Id).SendAsync("CampanhaIniciada", sala.Campanha);
            await Clients.Group(sala.Id).SendAsync("SalaAtualizada", sala);
        }
    }

    public async Task SairDaSala()
    {
        var sala = _salas.SairDaSala(Context.ConnectionId);
        if (sala != null)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, sala.Id);
            await Clients.Group(sala.Id).SendAsync("JogadorSaiu", Context.ConnectionId);
            await Clients.Group(sala.Id).SendAsync("SalaAtualizada", sala);
        }
    }

    // ── Ações de Jogo ────────────────────────────────────────────────────────

    public async Task AtualizarEstadoJogo(DungeonVTT.Core.Models.AcaoCombateDto acao)
    {
        var sala = _salas.ObterSalaPorConexao(Context.ConnectionId);
        if (sala != null)
        {
            await Clients.GroupExcept(sala.Id, Context.ConnectionId).SendAsync("AcaoCombateRealizada", acao);
        }
    }

    /// <summary>
    /// Broadcast de log de combate.
    /// FIX: valida comprimento máximo para evitar flood e XSS. Prefixo com apelido server-side.
    /// </summary>
    public async Task EnviarLog(string mensagem)
    {
        if (string.IsNullOrWhiteSpace(mensagem)) return;

        // Trunca mensagens longas demais (flood/DoS)
        if (mensagem.Length > MaxLogLength)
            mensagem = mensagem[..MaxLogLength] + "…";

        var sala = _salas.ObterSalaPorConexao(Context.ConnectionId);
        if (sala != null)
        {
            // Prefixo com apelido server-side — não confiar no cliente para identificar quem enviou
            var logFormatado = $"[{Apelido}] {mensagem}";
            await Clients.Group(sala.Id).SendAsync("LogCombate", logFormatado);
        }
    }

    // ── Desconexão ────────────────────────────────────────────────────────────

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // FIX: try/finally garante que base é sempre chamado, mesmo se SairDaSala lançar
        try
        {
            await SairDaSala();
        }
        finally
        {
            await base.OnDisconnectedAsync(exception);
        }
    }
}
