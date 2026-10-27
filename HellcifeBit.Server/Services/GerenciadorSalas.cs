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

    public SalaOnline? ObterOuAtualizarSala(string connectionId, string apelido, int? usuarioId)
    {
        foreach (var sala in _salas.Values)
        {
            lock (ObterLock(sala.Id))
            {
                var jogador = sala.Jogadores.FirstOrDefault(j =>
                    j.ConnectionId == connectionId ||
                    (usuarioId.HasValue && j.UsuarioId.HasValue && j.UsuarioId.Value == usuarioId.Value) ||
                    (!string.IsNullOrEmpty(apelido) && string.Equals(j.Apelido, apelido, StringComparison.OrdinalIgnoreCase)));

                if (jogador != null)
                {
                    if (jogador.ConnectionId != connectionId)
                    {
                        if (jogador.IsHost || sala.HostConnectionId == jogador.ConnectionId)
                        {
                            sala.HostConnectionId = connectionId;
                        }
                        jogador.ConnectionId = connectionId;
                    }
                    return sala;
                }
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
            jogador.Personagem = CriarPersonagemPorClasse(classe, jogador.Apelido);
            jogador.Pronto = true; // Ao escolher classe, já fica pronto por padrão
        }
    }

    public void AlternarPronto(string connectionId)
    {
        var sala = ObterSalaPorConexao(connectionId);
        if (sala == null) return;

        lock (ObterLock(sala.Id))
        {
            var jogador = sala.Jogadores.FirstOrDefault(j => j.ConnectionId == connectionId);
            if (jogador != null)
            {
                if (jogador.ClasseSelecionada != null && jogador.Personagem == null)
                {
                    jogador.Personagem = CriarPersonagemPorClasse(jogador.ClasseSelecionada.Value, jogador.Apelido);
                }
                jogador.Pronto = !jogador.Pronto;
            }
        }
    }

    public void IniciarCampanha(string salaId)
    {
        if (!_salas.TryGetValue(salaId, out var sala)) return;

        lock (ObterLock(salaId))
        {
            if (sala.Status == StatusSala.Aguardando && sala.Jogadores.Count > 0 && sala.Jogadores.All(j => j.ClasseSelecionada != null))
            {
                foreach (var j in sala.Jogadores)
                {
                    j.Pronto = true;
                    if (j.Personagem == null && j.ClasseSelecionada != null)
                    {
                        j.Personagem = CriarPersonagemPorClasse(j.ClasseSelecionada.Value, j.Apelido);
                    }
                }
                sala.Status   = StatusSala.EmJogo;
                sala.Campanha = CampanhaService.CriarCampanhaHellcife();
            }
        }
    }

    public static Personagem CriarPersonagemPorClasse(ClassePersonagem classe, string apelido) => classe switch
    {
        ClassePersonagem.Guerreiro  => FichaService.CriarGuerreiroBasico(apelido),
        ClassePersonagem.Mago       => FichaService.CriarMagoBasico(apelido),
        ClassePersonagem.Ladino     => FichaService.CriarLadinoBasico(apelido),
        ClassePersonagem.Druida     => FichaService.CriarDruidaBasico(apelido),
        ClassePersonagem.Clerigo    => FichaService.CriarClerigoBasico(apelido),
        ClassePersonagem.Paladino   => FichaService.CriarPaladinoBasico(apelido),
        ClassePersonagem.Bardo      => FichaService.CriarBardoBasico(apelido),
        ClassePersonagem.Monge      => FichaService.CriarMongeBasico(apelido),
        ClassePersonagem.Ranger     => FichaService.CriarRangerBasico(apelido),
        ClassePersonagem.Feiticeiro => FichaService.CriarFeiticeiroBasico(apelido),
        ClassePersonagem.Necromante => FichaService.CriarNecromanteBasico(apelido),
        _                           => FichaService.CriarGuerreiroBasico(apelido)
    };

    // ── Geração de ID ─────────────────────────────────────────────────────────

    private string GerarIdSala()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        const int    maxTentativas = 100;

        for (int tentativa = 0; tentativa < maxTentativas; tentativa++)
        {
            var id = new string(Enumerable.Repeat(chars, 6)
                .Select(s => s[Random.Shared.Next(s.Length)])
                .ToArray());

            if (!_salas.ContainsKey(id))
                return id;
        }

        return Guid.NewGuid().ToString("N")[..6].ToUpper();
    }
}
