using System.Net.Http.Json;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using Godot;
using Microsoft.AspNetCore.SignalR.Client;

namespace HellcifeBit.Client3D.Network;

/// <summary>
/// Ponte SignalR + Autenticação JWT entre o cliente Godot 4 (.NET) e o HellcifeBit.Server (/gamehub).
/// Todos os callbacks recebidos do servidor são despachados para a thread principal do Godot via CallDeferred.
/// </summary>
public partial class SignalRClientService : Node
{
    public static SignalRClientService? Instance { get; private set; }

    [Export]
    public string ServerBaseUrl { get; set; } = "http://localhost:5236";

    [Export]
    public string HubPath { get; set; } = "/gamehub";

    private readonly System.Net.Http.HttpClient _httpClient = new();
    private HubConnection? _connection;

    public string? JwtToken { get; private set; }
    public string? MeuApelido { get; private set; }
    public int? MeuUsuarioId { get; private set; }
    public bool IsMestre { get; private set; }

    public bool Conectado => _connection?.State == HubConnectionState.Connected;
    public HubConnectionState EstadoConexao => _connection?.State ?? HubConnectionState.Disconnected;
    public string? MeuConnectionId => _connection?.ConnectionId;
    public SalaOnline? SalaAtual { get; private set; }
    public Campanha? CampanhaAtual { get; private set; }

    // ── Eventos despachados na Main Thread do Godot ───────────────────────────

    public event Action<SalaOnline>? SalaAtualizada;
    public event Action<JogadorOnline>? JogadorEntrou;
    public event Action<string>? JogadorSaiu;
    public event Action<Campanha>? CampanhaIniciada;
    public event Action<AcaoCombateDto>? AcaoCombateRealizada;
    public event Action<string>? LogCombateRecebido;
    public event Action<string>? ErroServidorRecebido;
    public event Action<HubConnectionState>? EstadoConexaoAlterado;

    public override void _EnterTree()
    {
        if (Instance != null && Instance != this)
        {
            GD.PushWarning("[SignalRClientService] Instância duplicada detectada; substituindo referência estática.");
        }

        Instance = this;
    }

    public override void _ExitTree()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        _ = DesconectarAsync();
        _httpClient.Dispose();
    }

    // ── Autenticação REST (AuthController: /api/auth/*) ───────────────────────

    public async Task<AuthResponse?> AutenticarAsync(string emailOuApelido, string senha)
    {
        try
        {
            var endpoint = $"{ServerBaseUrl.TrimEnd('/')}/api/auth/login";
            var req = new LoginRequest
            {
                EmailOuApelido = emailOuApelido,
                Senha = senha
            };

            var response = await _httpClient.PostAsJsonAsync(endpoint, req);
            if (!response.IsSuccessStatusCode)
            {
                DespacharMainThread(() => ErroServidorRecebido?.Invoke("Credenciais inválidas."));
                return null;
            }

            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth != null)
            {
                JwtToken = auth.Token;
                MeuUsuarioId = auth.UsuarioId;
                MeuApelido = auth.Apelido;
                IsMestre = auth.IsMestre;
                GD.Print($"[SignalRClientService] Autenticado como {auth.Apelido} (ID: {auth.UsuarioId}).");
            }

            return auth;
        }
        catch (Exception ex)
        {
            GD.PushError($"[SignalRClientService] Erro no login HTTP: {ex.Message}");
            DespacharMainThread(() => ErroServidorRecebido?.Invoke($"Erro ao autenticar: {ex.Message}"));
            return null;
        }
    }

    public async Task<bool> RegistrarAsync(RegisterRequest req)
    {
        try
        {
            var endpoint = $"{ServerBaseUrl.TrimEnd('/')}/api/auth/registrar";
            var response = await _httpClient.PostAsJsonAsync(endpoint, req);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            GD.PushError($"[SignalRClientService] Erro no registro HTTP: {ex.Message}");
            DespacharMainThread(() => ErroServidorRecebido?.Invoke($"Erro ao registrar: {ex.Message}"));
            return false;
        }
    }

    public void DefinirSessaoJwt(string token, string? apelido = null, int? usuarioId = null, bool isMestre = false)
    {
        JwtToken = token;
        MeuApelido = apelido;
        MeuUsuarioId = usuarioId;
        IsMestre = isMestre;
    }

    // ── Conexão SignalR (/gamehub) ────────────────────────────────────────────

    public async Task<bool> ConectarAsync(string? jwtTokenOverride = null)
    {
        if (!string.IsNullOrWhiteSpace(jwtTokenOverride))
        {
            JwtToken = jwtTokenOverride;
        }

        if (Conectado)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(JwtToken))
        {
            GD.PushWarning("[SignalRClientService] Tentativa de conexão ao GameHub sem token JWT.");
            DespacharMainThread(() => ErroServidorRecebido?.Invoke("Token JWT ausente. Faça login antes de conectar."));
            return false;
        }

        try
        {
            var hubUrl = $"{ServerBaseUrl.TrimEnd('/')}/{HubPath.TrimStart('/')}";

            _connection = new HubConnectionBuilder()
                .WithUrl(hubUrl, options =>
                {
                    options.AccessTokenProvider = () => Task.FromResult<string?>(JwtToken);
                })
                .WithAutomaticReconnect()
                .Build();

            RegistrarEventosHub(_connection);

            _connection.Reconnecting += _ =>
            {
                DespacharMainThread(() => EstadoConexaoAlterado?.Invoke(HubConnectionState.Reconnecting));
                return Task.CompletedTask;
            };

            _connection.Reconnected += _ =>
            {
                DespacharMainThread(() => EstadoConexaoAlterado?.Invoke(HubConnectionState.Connected));
                return Task.CompletedTask;
            };

            _connection.Closed += _ =>
            {
                DespacharMainThread(() => EstadoConexaoAlterado?.Invoke(HubConnectionState.Disconnected));
                return Task.CompletedTask;
            };

            await _connection.StartAsync();
            GD.Print($"[SignalRClientService] Conectado ao GameHub em {hubUrl} (ConnectionId: {_connection.ConnectionId}).");
            DespacharMainThread(() => EstadoConexaoAlterado?.Invoke(HubConnectionState.Connected));
            return true;
        }
        catch (Exception ex)
        {
            GD.PushError($"[SignalRClientService] Falha ao conectar ao GameHub: {ex.Message}");
            DespacharMainThread(() =>
            {
                EstadoConexaoAlterado?.Invoke(HubConnectionState.Disconnected);
                ErroServidorRecebido?.Invoke($"Falha ao conectar ao servidor: {ex.Message}");
            });
            return false;
        }
    }

    public async Task DesconectarAsync()
    {
        if (_connection == null) return;

        try
        {
            await _connection.DisposeAsync();
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[SignalRClientService] Aviso ao encerrar conexão: {ex.Message}");
        }
        finally
        {
            _connection = null;
            SalaAtual = null;
        }
    }

    private void RegistrarEventosHub(HubConnection connection)
    {
        connection.On<SalaOnline>("SalaAtualizada", sala =>
        {
            DespacharMainThread(() =>
            {
                SalaAtual = sala;
                SalaAtualizada?.Invoke(sala);
            });
        });

        connection.On<JogadorOnline>("JogadorEntrou", jogador =>
        {
            DespacharMainThread(() => JogadorEntrou?.Invoke(jogador));
        });

        connection.On<string>("JogadorSaiu", connectionId =>
        {
            DespacharMainThread(() => JogadorSaiu?.Invoke(connectionId));
        });

        connection.On<Campanha>("CampanhaIniciada", campanha =>
        {
            DespacharMainThread(() =>
            {
                CampanhaAtual = campanha;
                CampanhaIniciada?.Invoke(campanha);
            });
        });

        connection.On<AcaoCombateDto>("AcaoCombateRealizada", acao =>
        {
            DespacharMainThread(() => AcaoCombateRealizada?.Invoke(acao));
        });

        connection.On<string>("LogCombate", mensagem =>
        {
            DespacharMainThread(() => LogCombateRecebido?.Invoke(mensagem));
        });

        connection.On<string>("ErroServidor", erro =>
        {
            DespacharMainThread(() => ErroServidorRecebido?.Invoke(erro));
        });
    }

    // ── Métodos do GameHub (Cliente -> Servidor) ──────────────────────────────

    public async Task CriarSalaAsync()
    {
        if (!Conectado) return;
        await _connection!.SendAsync("CriarSala");
    }

    public async Task EntrarSalaAsync(string codigoSala)
    {
        if (!Conectado || string.IsNullOrWhiteSpace(codigoSala)) return;
        await _connection!.SendAsync("EntrarSala", codigoSala.Trim().ToUpperInvariant());
    }

    public async Task SelecionarClasseAsync(ClassePersonagem classe)
    {
        if (!Conectado) return;
        await _connection!.SendAsync("SelecionarClasse", classe);
    }

    public async Task AlternarProntoAsync()
    {
        if (!Conectado) return;
        await _connection!.SendAsync("AlternarPronto");
    }

    public async Task IniciarCampanhaAsync()
    {
        if (!Conectado) return;
        await _connection!.SendAsync("IniciarCampanha");
    }

    public async Task SairDaSalaAsync()
    {
        if (!Conectado) return;
        await _connection!.SendAsync("SairDaSala");
        SalaAtual = null;
    }

    public async Task EnviarAcaoCombateAsync(AcaoCombateDto acao)
    {
        if (!Conectado) return;
        await _connection!.SendAsync("AtualizarEstadoJogo", acao);
    }

    public async Task EnviarLogAsync(string mensagem)
    {
        if (!Conectado || string.IsNullOrWhiteSpace(mensagem)) return;
        await _connection!.SendAsync("EnviarLog", mensagem);
    }

    // ── Helpers de Identidade na Sala ─────────────────────────────────────────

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
        return !string.IsNullOrEmpty(MeuConnectionId) &&
               string.Equals(SalaAtual.HostConnectionId, MeuConnectionId, StringComparison.OrdinalIgnoreCase);
    }

    public bool SouEu(JogadorOnline? jogador)
    {
        if (jogador == null) return false;
        var eu = ObterMeuJogador();
        if (eu != null && ReferenceEquals(eu, jogador)) return true;
        if (!string.IsNullOrEmpty(MeuConnectionId) && string.Equals(jogador.ConnectionId, MeuConnectionId, StringComparison.OrdinalIgnoreCase)) return true;
        if (MeuUsuarioId.HasValue && jogador.UsuarioId.HasValue && jogador.UsuarioId.Value == MeuUsuarioId.Value) return true;
        if (!string.IsNullOrEmpty(MeuApelido) && string.Equals(jogador.Apelido, MeuApelido, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private static void DespacharMainThread(Action acao)
    {
        Callable.From(acao).CallDeferred();
    }
}
