using System.Collections.Concurrent;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;

namespace HellcifeBit.Server.Services;

public class GerenciadorSalas
{
    private readonly ConcurrentDictionary<string, SalaOnline> _salas = new();

    public SalaOnline CriarSala(string hostConnectionId, string apelido, int? usuarioId)
    {
        string salaId = GerarIdSala();
        var sala = new SalaOnline
        {
            Id = salaId,
            NomeSala = $"Sala de {apelido}",
            HostConnectionId = hostConnectionId
        };
        
        var host = new JogadorOnline
        {
            ConnectionId = hostConnectionId,
            Apelido = apelido,
            UsuarioId = usuarioId,
            IsHost = true,
            Slot = 0
        };
        
        sala.Jogadores.Add(host);
        _salas.TryAdd(salaId, sala);
        return sala;
    }

    public SalaOnline? EntrarNaSala(string salaId, string connectionId, string apelido, int? usuarioId)
    {
        salaId = salaId.ToUpper();
        if (_salas.TryGetValue(salaId, out var sala))
        {
            if (sala.SalaCheia) return null; // Sala cheia

            var novoSlot = Enumerable.Range(0, sala.MaxJogadores)
                .First(s => sala.Jogadores.All(j => j.Slot != s));

            var jogador = new JogadorOnline
            {
                ConnectionId = connectionId,
                Apelido = apelido,
                UsuarioId = usuarioId,
                IsHost = false,
                Slot = novoSlot
            };

            sala.Jogadores.Add(jogador);
            return sala;
        }
        return null;
    }

    public SalaOnline? SairDaSala(string connectionId)
    {
        foreach (var sala in _salas.Values)
        {
            var jogador = sala.Jogadores.FirstOrDefault(j => j.ConnectionId == connectionId);
            if (jogador != null)
            {
                sala.Jogadores.Remove(jogador);
                if (sala.Jogadores.Count == 0)
                {
                    _salas.TryRemove(sala.Id, out _);
                    return null;
                }
                if (jogador.IsHost)
                {
                    sala.Jogadores[0].IsHost = true;
                    sala.HostConnectionId = sala.Jogadores[0].ConnectionId;
                }
                return sala;
            }
        }
        return null;
    }

    public SalaOnline? ObterSala(string salaId)
    {
        _salas.TryGetValue(salaId.ToUpper(), out var sala);
        return sala;
    }

    public SalaOnline? ObterSalaPorConexao(string connectionId)
    {
        return _salas.Values.FirstOrDefault(s => s.Jogadores.Any(j => j.ConnectionId == connectionId));
    }

    /// <summary>Retorna quantas salas estão ativas no momento (para o painel do GM).</summary>
    public int ContarSalasAtivas() => _salas.Count;


    public void SelecionarPersonagem(string connectionId, ClassePersonagem classe)
    {
        var sala = ObterSalaPorConexao(connectionId);
        if (sala == null) return;

        var jogador = sala.Jogadores.First(j => j.ConnectionId == connectionId);
        jogador.ClasseSelecionada = classe;
        
        // FichaService is in DungeonVTT.Core.Services
        jogador.Personagem = classe switch
        {
            ClassePersonagem.Guerreiro => FichaService.CriarGuerreiroBasico(jogador.Apelido),
            ClassePersonagem.Mago      => FichaService.CriarMagoBasico(jogador.Apelido),
            ClassePersonagem.Ladino    => FichaService.CriarLadinoBasico(jogador.Apelido),
            ClassePersonagem.Druida    => FichaService.CriarDruidaBasico(jogador.Apelido),
            ClassePersonagem.Clerigo   => FichaService.CriarClerigoBasico(jogador.Apelido),
            ClassePersonagem.Paladino  => FichaService.CriarPaladinoBasico(jogador.Apelido),
            ClassePersonagem.Bardo     => FichaService.CriarBardoBasico(jogador.Apelido),
            ClassePersonagem.Monge     => FichaService.CriarMongeBasico(jogador.Apelido),
            ClassePersonagem.Ranger    => FichaService.CriarRangerBasico(jogador.Apelido),
            ClassePersonagem.Feiticeiro=> FichaService.CriarFeiticeiroBasico(jogador.Apelido),
            _ => FichaService.CriarGuerreiroBasico(jogador.Apelido)
        };
        // Reset ready state if changing character
        jogador.Pronto = false;
    }

    public void AlternarPronto(string connectionId)
    {
        var sala = ObterSalaPorConexao(connectionId);
        if (sala == null) return;
        var jogador = sala.Jogadores.First(j => j.ConnectionId == connectionId);
        if (jogador.Personagem != null)
        {
            jogador.Pronto = !jogador.Pronto;
        }
    }

    public void IniciarCampanha(string salaId)
    {
        if (_salas.TryGetValue(salaId, out var sala) && sala.PodeIniciar)
        {
            sala.Status = StatusSala.EmJogo;
            sala.Campanha = CampanhaService.CriarCampanhaHellcife();
        }
    }

    private string GerarIdSala()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        string id;
        do
        {
            id = new string(Enumerable.Repeat(chars, 6).Select(s => s[random.Next(s.Length)]).ToArray());
        } while (_salas.ContainsKey(id));
        return id;
    }
}
