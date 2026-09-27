using System.Collections.Concurrent;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;

namespace HellcifeBit.Server.Services;

/// <summary>
/// Gerencia o estado de todas as salas online ativas.
/// É registrado como Singleton no DI — todas as operações de lista
/// de jogadores usam lock para garantir thread-safety com SignalR concorrente.
/// </summary>
public class GerenciadorSalas
{
    private readonly ConcurrentDictionary<string, SalaOnline> _salas = new();

    // Lock por sala: evita race conditions sem bloquear salas diferentes entre si.
    private readonly ConcurrentDictionary<string, object> _locksPortSala = new();

    private object ObterLock(string salaId)
        => _locksPortSala.GetOrAdd(salaId, _ => new object());

    // ── Criação de Sala ───────────────────────────────────────────────────────

    public SalaOnline CriarSala(string hostConnectionId, string apelido, int? usuarioId)
    {
        string salaId = GerarIdSala();
        var sala = new SalaOnline
        {
            Id               = salaId,
            NomeSala         = $"Sala de {apelido}",
            HostConnectionId = hostConnectionId
        };

        var host = new JogadorOnline
        {
            ConnectionId = hostConnectionId,
            Apelido      = apelido,
            UsuarioId    = usuarioId,
            IsHost       = true,
            Slot         = 0
        };

        lock (ObterLock(salaId))
        {
            sala.Jogadores.Add(host);
        }

        _salas.TryAdd(salaId, sala);
        return sala;
    }

    // ── Entrada na Sala ───────────────────────────────────────────────────────

    /// <summary>
    /// Tenta entrar em uma sala. Retorna (sala, novoJogador) em caso de sucesso,
    /// ou (null, null) se a sala não existir ou estiver cheia.
    /// A verificação de capacidade + adição do jogador é atômica via lock.
    /// </summary>
    public (SalaOnline? sala, JogadorOnline? novoJogador) EntrarNaSala(
        string salaId, string connectionId, string apelido, int? usuarioId)
    {
        salaId = salaId.ToUpper();
        if (!_salas.TryGetValue(salaId, out var sala))
            return (null, null);

        lock (ObterLock(salaId))
        {
            // FIX: verificação de capacidade DENTRO do lock — atômica
            if (sala.SalaCheia) return (null, null);

            var novoSlot = Enumerable.Range(0, sala.MaxJogadores)
                .First(s => sala.Jogadores.All(j => j.Slot != s));

            var jogador = new JogadorOnline
            {
                ConnectionId = connectionId,
                Apelido      = apelido,
                UsuarioId    = usuarioId,
                IsHost       = false,
                Slot         = novoSlot
            };

            sala.Jogadores.Add(jogador);
            return (sala, jogador); // FIX: retorna o jogador diretamente, sem Last()
        }
    }

    // ── Saída da Sala ─────────────────────────────────────────────────────────

    public SalaOnline? SairDaSala(string connectionId)
    {
        foreach (var sala in _salas.Values)
        {
            lock (ObterLock(sala.Id))
            {
                var jogador = sala.Jogadores.FirstOrDefault(j => j.ConnectionId == connectionId);
                if (jogador == null) continue;

                sala.Jogadores.Remove(jogador);

                if (sala.Jogadores.Count == 0)
                {
                    _salas.TryRemove(sala.Id, out _);
                    _locksPortSala.TryRemove(sala.Id, out _);
                    return null;
                }

                // Se o host saiu, transfere para o primeiro jogador restante
                if (jogador.IsHost)
                {
                    sala.Jogadores[0].IsHost = true;
                    sala.HostConnectionId    = sala.Jogadores[0].ConnectionId;
                }

                return sala;
            }
        }
        return null;
    }

    // ── Consultas ─────────────────────────────────────────────────────────────

    public SalaOnline? ObterSala(string salaId)
    {
        _salas.TryGetValue(salaId.ToUpper(), out var sala);
        return sala;
    }

    public SalaOnline? ObterSalaPorConexao(string connectionId)
    {
        foreach (var sala in _salas.Values)
        {
            lock (ObterLock(sala.Id))
            {
                if (sala.Jogadores.Any(j => j.ConnectionId == connectionId))
                    return sala;
            }
        }
        return null;
    }

    // ── Ações de Jogador ──────────────────────────────────────────────────────

    public void SelecionarPersonagem(string connectionId, ClassePersonagem classe)
    {
        var sala = ObterSalaPorConexao(connectionId);
        if (sala == null) return;

        lock (ObterLock(sala.Id))
        {
            // FIX: usar FirstOrDefault para evitar InvalidOperationException
            var jogador = sala.Jogadores.FirstOrDefault(j => j.ConnectionId == connectionId);
            if (jogador == null) return;

            jogador.ClasseSelecionada = classe;
            jogador.Personagem = classe switch
            {
                ClassePersonagem.Guerreiro  => FichaService.CriarGuerreiroBasico(jogador.Apelido),
                ClassePersonagem.Mago       => FichaService.CriarMagoBasico(jogador.Apelido),
                ClassePersonagem.Ladino     => FichaService.CriarLadinoBasico(jogador.Apelido),
                ClassePersonagem.Druida     => FichaService.CriarDruidaBasico(jogador.Apelido),
                ClassePersonagem.Clerigo    => FichaService.CriarClerigoBasico(jogador.Apelido),
                ClassePersonagem.Paladino   => FichaService.CriarPaladinoBasico(jogador.Apelido),
                ClassePersonagem.Bardo      => FichaService.CriarBardoBasico(jogador.Apelido),
                ClassePersonagem.Monge      => FichaService.CriarMongeBasico(jogador.Apelido),
                ClassePersonagem.Ranger     => FichaService.CriarRangerBasico(jogador.Apelido),
                ClassePersonagem.Feiticeiro => FichaService.CriarFeiticeiroBasico(jogador.Apelido),
                _                           => FichaService.CriarGuerreiroBasico(jogador.Apelido)
            };
            jogador.Pronto = false;
        }
    }

    public void AlternarPronto(string connectionId)
    {
        var sala = ObterSalaPorConexao(connectionId);
        if (sala == null) return;

        lock (ObterLock(sala.Id))
        {
            // FIX: usar FirstOrDefault para evitar InvalidOperationException
            var jogador = sala.Jogadores.FirstOrDefault(j => j.ConnectionId == connectionId);
            if (jogador?.Personagem != null)
                jogador.Pronto = !jogador.Pronto;
        }
    }

    public void IniciarCampanha(string salaId)
    {
        if (!_salas.TryGetValue(salaId, out var sala)) return;

        lock (ObterLock(salaId))
        {
            // FIX: verificação atômica de PodeIniciar + modificação de estado
            if (sala.PodeIniciar)
            {
                sala.Status   = StatusSala.EmJogo;
                sala.Campanha = CampanhaService.CriarCampanhaHellcife();
            }
        }
    }

    // ── Geração de ID ─────────────────────────────────────────────────────────

    private string GerarIdSala()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        const int    maxTentativas = 100;

        for (int tentativa = 0; tentativa < maxTentativas; tentativa++)
        {
            // FIX: usar Random.Shared (thread-safe no .NET 6+) em vez de new Random() por chamada
            var id = new string(Enumerable.Repeat(chars, 6)
                .Select(s => s[Random.Shared.Next(s.Length)])
                .ToArray());

            if (!_salas.ContainsKey(id))
                return id;
        }

        // Fallback extremamente improvável — usa Guid truncado
        return Guid.NewGuid().ToString("N")[..6].ToUpper();
    }
}
