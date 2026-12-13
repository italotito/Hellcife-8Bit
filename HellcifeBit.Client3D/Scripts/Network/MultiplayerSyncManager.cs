using DungeonVTT.Core.Models;
using Godot;
using HellcifeBit.Client3D.Player;

namespace HellcifeBit.Client3D.Network;

/// <summary>
/// Sincroniza a party multiplayer (até 4 jogadores) em tempo real no cenário 2.5D via SignalRClientService:
/// - Instancia e remove RemoteHero3D para cada aliado da sala.
/// - Envia posição 3D do herói local a ~18 Hz somente quando houver deslocamento.
/// - Fornece referências dos aliados para posicionamento nos PartySlot_1..4 durante o combate seamless.
/// </summary>
public partial class MultiplayerSyncManager : Node
{
    [Export]
    public NodePath LocalHeroPath { get; set; } = new("../Heroi");

    [Export]
    public float SendRateHz { get; set; } = 18.0f;

    [Export]
    public float MinMoveDelta { get; set; } = 0.03f;

    private HeroController25D? _localHero;
    private SignalRClientService? _signalR;
    private readonly Dictionary<string, RemoteHero3D> _aliadosRemotos = new(StringComparer.OrdinalIgnoreCase);

    private double _sendTimer;
    private Vector3 _ultimaPosicaoEnviada;
    private bool _ultimoFlipEnviado;
    private bool _ultimoAndandoEnviado;

    public IReadOnlyCollection<RemoteHero3D> AliadosRemotos => _aliadosRemotos.Values;

    public override void _Ready()
    {
        _localHero = GetNodeOrNull<HeroController25D>(LocalHeroPath);
        _signalR = SignalRClientService.Instance;

        if (_localHero != null)
        {
            _ultimaPosicaoEnviada = _localHero.GlobalPosition;
        }

        if (_signalR != null)
        {
            _signalR.SalaAtualizada += OnSalaAtualizada;
            _signalR.JogadorEntrou += OnJogadorEntrou;
            _signalR.JogadorSaiu += OnJogadorSaiu;
            _signalR.PosicaoRemotaRecebida += OnPosicaoRemotaRecebida;

            if (_signalR.SalaAtual != null)
            {
                SincronizarAliadosDaSala(_signalR.SalaAtual);
            }
        }
    }

    public override void _ExitTree()
    {
        if (_signalR != null)
        {
            _signalR.SalaAtualizada -= OnSalaAtualizada;
            _signalR.JogadorEntrou -= OnJogadorEntrou;
            _signalR.JogadorSaiu -= OnJogadorSaiu;
            _signalR.PosicaoRemotaRecebida -= OnPosicaoRemotaRecebida;
        }
    }

    public override void _Process(double delta)
    {
        if (_localHero == null || _signalR == null || !_signalR.Conectado) return;
        if (NetworkSessionState.Instance?.ModoSoloOffline == true) return;
        if (_localHero.MovimentoBloqueado) return;

        _sendTimer += delta;
        double intervalo = 1.0 / Math.Max(5.0, SendRateHz);
        if (_sendTimer < intervalo) return;
        _sendTimer = 0.0;

        Vector3 posAtual = _localHero.GlobalPosition;
        bool flipAtual = _localHero.SpriteNode?.FlipH ?? false;
        bool andandoAtual = new Vector2(_localHero.Velocity.X, _localHero.Velocity.Z).Length() > 0.2f;

        bool mudou = posAtual.DistanceTo(_ultimaPosicaoEnviada) >= MinMoveDelta
                  || flipAtual != _ultimoFlipEnviado
                  || andandoAtual != _ultimoAndandoEnviado;

        if (!mudou) return;

        _ultimaPosicaoEnviada = posAtual;
        _ultimoFlipEnviado = flipAtual;
        _ultimoAndandoEnviado = andandoAtual;

        string meuId = _signalR.MeuApelido ?? NetworkSessionState.Instance?.HeroiLocal.Nome ?? _signalR.MeuConnectionId ?? "Heroi";
        _ = _signalR.EnviarPosicao3DAsync(meuId, posAtual, flipAtual, andandoAtual);
    }

    public RemoteHero3D? ObterAliadoPorNome(string nome)
    {
        if (_aliadosRemotos.TryGetValue(nome, out var aliado))
            return aliado;

        return _aliadosRemotos.Values.FirstOrDefault(a =>
            string.Equals(a.Apelido, nome, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a.PersonagemDados?.Nome, nome, StringComparison.OrdinalIgnoreCase));
    }

    private void OnSalaAtualizada(SalaOnline sala)
    {
        SincronizarAliadosDaSala(sala);
    }

    private void OnJogadorEntrou(JogadorOnline jogador)
    {
        if (_signalR?.SalaAtual != null)
        {
            SincronizarAliadosDaSala(_signalR.SalaAtual);
        }
    }

    private void OnJogadorSaiu(string connectionId)
    {
        if (_signalR?.SalaAtual != null)
        {
            SincronizarAliadosDaSala(_signalR.SalaAtual);
        }
    }

    private void OnPosicaoRemotaRecebida(string jogadorId, Vector3 pos, bool flipH, bool andando)
    {
        var aliado = ObterAliadoPorNome(jogadorId);
        aliado?.AtualizarAlvoRede(pos, flipH, andando);
    }

    private void SincronizarAliadosDaSala(SalaOnline sala)
    {
        if (_signalR == null) return;

        var ativosIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Vector3 basePos = _localHero?.GlobalPosition ?? new Vector3(-7.0f, 0.05f, 1.4f);

        int offsetIdx = 1;
        foreach (var jogador in sala.Jogadores.OrderBy(j => j.Slot))
        {
            if (_signalR.SouEu(jogador)) continue;

            string key = !string.IsNullOrEmpty(jogador.Apelido) ? jogador.Apelido : jogador.ConnectionId;
            ativosIds.Add(key);

            if (!_aliadosRemotos.ContainsKey(key))
            {
                var remote = new RemoteHero3D();
                GetParent().AddChild(remote);
                Vector3 spawn = basePos + new Vector3(-0.9f * offsetIdx, 0, 0.7f * offsetIdx);
                remote.Configurar(jogador, spawn);
                _aliadosRemotos[key] = remote;
            }

            offsetIdx++;
        }

        // Remove aliados que desconectaram
        foreach (var key in _aliadosRemotos.Keys.ToList())
        {
            if (!ativosIds.Contains(key))
            {
                if (IsInstanceValid(_aliadosRemotos[key]))
                {
                    _aliadosRemotos[key].QueueFree();
                }
                _aliadosRemotos.Remove(key);
            }
        }
    }
}
