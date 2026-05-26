using DungeonVTT.Core.Enums;
using HellcifeBit.Server.Services;
using Microsoft.AspNetCore.SignalR;

namespace HellcifeBit.Server.Hubs;

public class GameHub : Hub
{
    private readonly GerenciadorSalas _salas;

    public GameHub(GerenciadorSalas salas)
    {
        _salas = salas;
    }

    public async Task CriarSala(string apelido, int? usuarioId)
    {
        var sala = _salas.CriarSala(Context.ConnectionId, apelido, usuarioId);
        await Groups.AddToGroupAsync(Context.ConnectionId, sala.Id);
        await Clients.Caller.SendAsync("SalaAtualizada", sala);
    }

    public async Task EntrarSala(string codigoSala, string apelido, int? usuarioId)
    {
        var sala = _salas.EntrarNaSala(codigoSala, Context.ConnectionId, apelido, usuarioId);
        if (sala == null)
        {
            await Clients.Caller.SendAsync("ErroServidor", "Sala não encontrada ou cheia.");
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, sala.Id);
        var novoJogador = sala.Jogadores.Last();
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

        var jogador = sala.Jogadores.FirstOrDefault(j => j.ConnectionId == Context.ConnectionId);
        if (jogador == null || !jogador.IsHost) return;

        if (sala.PodeIniciar)
        {
            _salas.IniciarCampanha(sala.Id);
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

    // Passar estado e logs adiante
    public async Task AtualizarEstadoJogo(object estadoDto)
    {
        var sala = _salas.ObterSalaPorConexao(Context.ConnectionId);
        if (sala != null)
        {
            // Opcional: validação de turno, mas enviando para os outros por enquanto
            await Clients.GroupExcept(sala.Id, Context.ConnectionId).SendAsync("EstadoCombateAtualizado", estadoDto);
        }
    }

    public async Task EnviarLog(string mensagem)
    {
        var sala = _salas.ObterSalaPorConexao(Context.ConnectionId);
        if (sala != null)
        {
            await Clients.Group(sala.Id).SendAsync("LogCombate", mensagem);
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await SairDaSala();
        await base.OnDisconnectedAsync(exception);
    }
}
