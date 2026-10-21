using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using Microsoft.AspNetCore.SignalR.Client;

namespace HellcifeBit.Blazor.Services;

public class MultiplayerService : IAsyncDisposable
{
    private HubConnection? _connection;
    private readonly EstadoJogo _estadoJogo;
    private readonly AuthClientService _authClient;

    public bool Conectado => _connection?.State == HubConnectionState.Connected;
    public SalaOnline? SalaAtual { get; private set; }
    public string? MeuConnectionId => _connection?.ConnectionId;
    public string? MeuApelido { get; private set; }
    public int? MeuUsuarioId { get; private set; }

    public event Action? OnSalaAtualizada;
    public event Action<string>? OnErro;
    public event Action<AcaoCombateDto>? OnAcaoRecebida;

    public MultiplayerService(EstadoJogo estadoJogo, AuthClientService authClient)
    {
        _estadoJogo = estadoJogo;
        _authClient = authClient;
        _estadoJogo.OnAcaoLocal += async acao => await EnviarAcaoJogoAsync(acao);
        _estadoJogo.OnLogLocal += async msg => await EnviarLogAsync(msg);
    }

    public JogadorOnline? ObterMeuJogador()
    {
        if (SalaAtual == null) return null;

        return SalaAtual.Jogadores.FirstOrDefault(j =>
            (!string.IsNullOrEmpty(MeuConnectionId) && string.Equals(j.ConnectionId, MeuConnectionId, StringComparison.OrdinalIgnoreCase)) ||
            (MeuUsuarioId.HasValue && j.UsuarioId.HasValue && j.UsuarioId.Value == MeuUsuarioId.Value) ||
            (!string.IsNullOrEmpty(MeuApelido) && string.Equals(j.Apelido, MeuApelido, StringComparison.OrdinalIgnoreCase)));
    }

    public bool IsHost()
    {
        if (SalaAtual == null) return false;
        var eu = ObterMeuJogador();
        if (eu != null && eu.IsHost) return true;
        if (!string.IsNullOrEmpty(MeuConnectionId) &&
            string.Equals(SalaAtual.HostConnectionId, MeuConnectionId, StringComparison.OrdinalIgnoreCase))
            return true;
        return false;
    }

    public bool SouEu(JogadorOnline? jogador)
    {
        if (jogador == null) return false;
        var eu = ObterMeuJogador();
        if (eu != null && eu == jogador) return true;
        if (!string.IsNullOrEmpty(MeuConnectionId) && string.Equals(jogador.ConnectionId, MeuConnectionId, StringComparison.OrdinalIgnoreCase)) return true;
        if (MeuUsuarioId.HasValue && jogador.UsuarioId.HasValue && jogador.UsuarioId.Value == MeuUsuarioId.Value) return true;
        if (!string.IsNullOrEmpty(MeuApelido) && string.Equals(jogador.Apelido, MeuApelido, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public async Task ConectarAsync(string url)
    {
        try
        {
            MeuApelido = await _authClient.GetApelidoAsync();
            MeuUsuarioId = await _authClient.GetUsuarioIdAsync();
        }
        catch { }

        if (Conectado) return;

        try
        {
            _connection = new HubConnectionBuilder()
                .WithUrl(url, options =>
                {
                    options.AccessTokenProvider = async () =>
                    {
                        return await _authClient.GetTokenAsync();
                    };
                })
                .WithAutomaticReconnect()
                .Build();

            _connection.On<SalaOnline>("SalaAtualizada", sala =>
            {
                SalaAtual = sala;
                
                // Sync EstadoJogo with online players
                _estadoJogo.Jogadores.Clear();
                foreach (var j in sala.Jogadores)
                {
                    if (j.Personagem != null)
                    {
                        _estadoJogo.Jogadores.Add(j.Personagem);
                    }
                }
                
                OnSalaAtualizada?.Invoke();
            });

            _connection.On<JogadorOnline>("JogadorEntrou", jogador =>
            {
                _estadoJogo.AdicionarLog($"[SISTEMA] {jogador.Apelido} entrou na sala.");
            });

            _connection.On<string>("JogadorSaiu", connectionId =>
            {
                _estadoJogo.AdicionarLog($"[SISTEMA] Um jogador saiu da sala.");
            });

            _connection.On<Campanha>("CampanhaIniciada", campanha =>
            {
                _estadoJogo.IniciarCampanhaOnline(campanha);
            });

            _connection.On<AcaoCombateDto>("AcaoCombateRealizada", acao =>
            {
                OnAcaoRecebida?.Invoke(acao);
                _estadoJogo.ProcessarAcaoRede(acao);
            });

            _connection.On<string>("LogCombate", mensagem =>
            {
                _estadoJogo.AdicionarLog(mensagem, isLocal: false);
            });

            _connection.On<string>("ErroServidor", erro =>
            {
                OnErro?.Invoke(erro);
            });

            await _connection.StartAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MultiplayerService] Erro ao conectar ao SignalR: {ex.Message}");
            OnErro?.Invoke($"Falha ao conectar ao servidor: {ex.Message}");
        }
    }

    public async Task CriarSalaAsync(string apelido, int? usuarioId)
    {
        if (_connection != null)
            await _connection.SendAsync("CriarSala");
    }

    public async Task EntrarSalaAsync(string codigoSala, string apelido, int? usuarioId)
    {
        if (_connection != null)
            await _connection.SendAsync("EntrarSala", codigoSala);
    }

    public async Task SelecionarClasseAsync(ClassePersonagem classe)
    {
        if (_connection != null)
            await _connection.SendAsync("SelecionarClasse", classe);
    }

    public async Task AlternarProntoAsync()
    {
        if (_connection != null)
            await _connection.SendAsync("AlternarPronto");
    }

    public async Task IniciarCampanhaAsync()
    {
        if (_connection != null)
            await _connection.SendAsync("IniciarCampanha");
    }

    public async Task SairDaSalaAsync()
    {
        if (_connection != null)
        {
            await _connection.SendAsync("SairDaSala");
            SalaAtual = null;
        }
    }

    public async Task EnviarAcaoJogoAsync(AcaoCombateDto acao)
    {
        if (_connection != null)
        {
            await _connection.SendAsync("AtualizarEstadoJogo", acao);
        }
    }

    public async Task EnviarLogAsync(string mensagem)
    {
        if (_connection != null)
        {
            await _connection.SendAsync("EnviarLog", mensagem);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection != null)
        {
            await _connection.DisposeAsync();
        }
    }
}
