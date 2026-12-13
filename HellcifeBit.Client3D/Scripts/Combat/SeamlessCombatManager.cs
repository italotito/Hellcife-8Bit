using DungeonVTT.Core;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Interfaces;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;
using Godot;
using HellcifeBit.Client3D.Audio;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Network;
using HellcifeBit.Client3D.Player;
using HellcifeBit.Client3D.UI;
using HellcifeBit.Client3D.VFX;

namespace HellcifeBit.Client3D.Combat;

/// <summary>
/// Gerenciador de Combate Seamless (sem troca de tela) para Hellcife 3D.
/// Integra regras reais D&amp;D 5e do HellcifeBit.Core (CombateService, MagiaService, MotorRpg),
/// Timed Hits (ataque +2/+4 e bloqueio -2), CameraRig25D (Shake + Hitstop) e partículas 3D pixeladas.
/// </summary>
public partial class SeamlessCombatManager : Node
{
    [ExportGroup("Referências da Cena 2.5D")]
    [Export]
    public NodePath HeroPath { get; set; } = new("../Heroi");

    [Export]
    public NodePath CameraPath { get; set; } = new("../Camera3D");

    [Export]
    public NodePath TriggerAreaPath { get; set; } = new("../TriggerCombate");

    [Export]
    public NodePath HudPath { get; set; } = new("../CombatHUD");

    [Export]
    public NodePath TimedHitSystemPath { get; set; } = new("../TimedHitSystem");

    [Export]
    public NodePath MultiplayerSyncPath { get; set; } = new("../MultiplayerSyncManager");

    [Export]
    public NodePath Enemy1Path { get; set; } = new("../Inimigos/PneuAmaldicoado");

    [Export]
    public NodePath Enemy2Path { get; set; } = new("../Inimigos/MotorAssombrado");

    [Export]
    public NodePath PartySlot1Path { get; set; } = new("../TacticalSlots/PartySlot_1");

    [Export]
    public NodePath PartySlot2Path { get; set; } = new("../TacticalSlots/PartySlot_2");

    [Export]
    public NodePath PartySlot3Path { get; set; } = new("../TacticalSlots/PartySlot_3");

    [Export]
    public NodePath PartySlot4Path { get; set; } = new("../TacticalSlots/PartySlot_4");

    [Export]
    public NodePath EnemySlot1Path { get; set; } = new("../TacticalSlots/EnemySlot_1");

    [Export]
    public NodePath EnemySlot2Path { get; set; } = new("../TacticalSlots/EnemySlot_2");

    [Export]
    public NodePath EnemySlot3Path { get; set; } = new("../TacticalSlots/EnemySlot_3");

    [Export]
    public NodePath EnemySlot4Path { get; set; } = new("../TacticalSlots/EnemySlot_4");

    [ExportGroup("Câmera Cinematográfica de Combate")]
    [Export]
    public Vector3 CombatCameraOffsetFromArena { get; set; } = new(0.0f, 4.95f, 9.2f);

    [Export]
    public Vector3 CombatCameraRotationDegrees { get; set; } = new(-25.0f, 0.0f, 0.0f);

    [Export]
    public float CombatCameraFov { get; set; } = 36.0f;

    private HeroController25D? _hero;
    private Camera3D? _camera;
    private CameraRig25D? _cameraRig;
    private Area3D? _triggerArea;
    private CombatHUD? _hud;
    private TimedHitSystem? _timedHits;
    private MultiplayerSyncManager? _multiplayerSync;

    private PackedScene? _vfxHitSparksScene;
    private PackedScene? _vfxFireSpellScene;
    private PackedScene? _vfxHealAuraScene;
    private PackedScene? _vfxCosmicBurstScene;
    private PackedScene? _vfxSonicWaveScene;

    private readonly List<EnemyEntity3D> _inimigos3D = new();
    private readonly List<Monstro> _monstros = new();

    private readonly List<Marker3D> _partySlots = new();
    private Marker3D? _partySlot1;
    private Marker3D? _enemySlot1;
    private Marker3D? _enemySlot2;
    private Marker3D? _enemySlot3;
    private Marker3D? _enemySlot4;

    private MotorRpg _motor = null!;
    private CombateService _combate = null!;
    private MagiaService _magia = null!;
    private Personagem _heroiDados = null!;
    private SignalRClientService? _rede;
    private Estagio? _estagioAtual;
    private string _nomeMapaAtual = "Mapa 1: Caos do Ipsep";

    private bool _encontroAtivo;
    private bool _encontroConcluido;
    private bool _cutsceneExibida;
    private bool _processandoAcao;
    private int _indiceAlvoSelecionado;

    private Vector3 _cameraRotacaoExploracao = new(-35.0f, 0.0f, 0.0f);
    private float _cameraFovExploracao = 38.0f;

    public bool EmCombate => _encontroAtivo;
    public bool EncontroConcluido => _encontroConcluido;

    public void MarcarCutsceneJaExibida() => _cutsceneExibida = true;
    public event Action<bool>? EncontroFinalizado;

    public override void _Ready()
    {
        InicializarServicosCore();
        CarregarPrefabsVfx();
        MapearNosCena();
        VincularEventos();
        ConfigurarInimigosArea1();

        _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);
        _hud?.DefinirModoExploracao("EXPLORAÇÃO • WASD: Andar | ESPAÇO: Pular | F1: Classe | F2: TimedHits");
        _hud?.AdicionarLog("📍 Oficina do Marquinhos (Ipsep). Avance ao pátio para investigar.");
    }

    public override void _ExitTree()
    {
        if (_motor != null) _motor.AoRolar -= OnMotorRolouDado;
        if (_combate != null) _combate.AoLogar -= OnCombateLogou;
        if (_magia != null) _magia.AoLogar -= OnMagiaLogou;
        if (_rede != null) _rede.AcaoCombateRealizada -= OnAcaoRemotaRecebida;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.F2 && _timedHits != null)
        {
            _timedHits.TimedHitsEnabled = !_timedHits.TimedHitsEnabled;
            if (AudioDirector3D.Instance != null)
            {
                AudioDirector3D.Instance.TimedHitsPreference = _timedHits.TimedHitsEnabled;
            }
            RetroSfxPlayer.Play(SfxId.UiConfirm);
            string estado = _timedHits.TimedHitsEnabled ? "ATIVADOS" : "DESATIVADOS";
            _hud?.AdicionarLog($"⏱ Timed Hits {estado} (acessibilidade/latência).");
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Permite trocar o herói local em tempo de execução (ex: testar Guerreiro vs Feiticeiro com Tomo Arcano).</summary>
    public void AtualizarHeroiLocal(Personagem novoHeroi)
    {
        if (_encontroAtivo) return;
        _heroiDados = novoHeroi;
        _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);
        _hud?.AdicionarLog($"🎭 Classe ativa: {_heroiDados.Classe} ({_heroiDados.ArmaEquipada?.NomeExibicao ?? "Desarmado"}).");
    }

    /// <summary>Chamado pelo CampaignStageDirector para carregar inimigos reais de qualquer estágio dos 6 mapas.</summary>
    public void CarregarEstagioDinamico(string nomeMapa, Estagio estagio, List<Monstro> inimigos)
    {
        _nomeMapaAtual = nomeMapa;
        _estagioAtual = estagio;
        _encontroAtivo = false;
        _processandoAcao = false;
        _cutsceneExibida = false;
        _encontroConcluido = inimigos.Count == 0;

        _monstros.Clear();
        _monstros.AddRange(inimigos);

        // Garante que exista um EnemyEntity3D para cada monstro do estágio (inclusive 3-4 inimigos)
        var inimigosParent = GetNodeOrNull<Node3D>("../Inimigos") ?? GetParent() as Node3D;
        while (_inimigos3D.Count < _monstros.Count && inimigosParent != null)
        {
            var extra = new EnemyEntity3D
            {
                Name = $"InimigoExtra_{_inimigos3D.Count + 1}",
                TargetWorldHeight = 1.35f
            };
            inimigosParent.AddChild(extra);
            _inimigos3D.Add(extra);
        }

        Vector3[] posPadraoLocais =
        {
            new(3.2f, 0.0f, -0.9f),
            new(5.0f, 0.0f, 2.2f),
            new(6.2f, 0.0f, -1.6f),
            new(7.4f, 0.0f, 1.4f)
        };

        for (int i = 0; i < _inimigos3D.Count; i++)
        {
            if (i < _monstros.Count)
            {
                // Usa Position (espaço local do mapa) para ser imune a qualquer offset do nó pai
                _inimigos3D[i].Position = posPadraoLocais[i % posPadraoLocais.Length];
                _inimigos3D[i].VincularMonstro(_monstros[i]);
                _inimigos3D[i].Visible = true;
            }
            else
            {
                _inimigos3D[i].Visible = false;
            }
        }
    }

    private void InicializarServicosCore()
    {
        var session = NetworkSessionState.Instance;
        if (session != null)
        {
            _motor = session.Motor;
            _combate = session.Combate;
            _magia = session.Magia;
            _heroiDados = session.HeroiLocal;
            _rede = SignalRClientService.Instance;
            return;
        }

        var bootstrap = GameBootstrap.Instance;
        if (bootstrap != null)
        {
            _motor = bootstrap.Motor;
            _combate = bootstrap.Combate;
            _magia = bootstrap.Magia;
            _heroiDados = bootstrap.HeroiLocal ?? FichaService.CriarGuerreiroBasico("Sobrevivente do Ipsep");
            _rede = bootstrap.Rede;
        }
        else
        {
            _motor = new MotorRpg();
            _combate = new CombateService(_motor);
            _magia = new MagiaService(_motor);
            _heroiDados = FichaService.CriarGuerreiroBasico("Sobrevivente do Ipsep");
            _rede = SignalRClientService.Instance;
        }
    }

    private void CarregarPrefabsVfx()
    {
        _vfxHitSparksScene = ResourceLoader.Load<PackedScene>("res://Scenes/VFX/VFX_HitSparks.tscn");
        _vfxFireSpellScene = ResourceLoader.Load<PackedScene>("res://Scenes/VFX/VFX_FireSpell.tscn");
        _vfxHealAuraScene = ResourceLoader.Load<PackedScene>("res://Scenes/VFX/VFX_HealAura.tscn");
        _vfxCosmicBurstScene = ResourceLoader.Load<PackedScene>("res://Scenes/VFX/VFX_CosmicBurst.tscn");
        _vfxSonicWaveScene = ResourceLoader.Load<PackedScene>("res://Scenes/VFX/VFX_SonicWave.tscn");
    }

    private void MapearNosCena()
    {
        _hero = GetNodeOrNull<HeroController25D>(HeroPath);
        _camera = GetNodeOrNull<Camera3D>(CameraPath);
        _cameraRig = _camera as CameraRig25D;
        _triggerArea = GetNodeOrNull<Area3D>(TriggerAreaPath);
        _hud = GetNodeOrNull<CombatHUD>(HudPath);
        _timedHits = GetNodeOrNull<TimedHitSystem>(TimedHitSystemPath);
        _multiplayerSync = GetNodeOrNull<MultiplayerSyncManager>(MultiplayerSyncPath);

        if (_timedHits == null)
        {
            _timedHits = new TimedHitSystem { Name = "TimedHitSystem" };
            AddChild(_timedHits);
        }

        _partySlot1 = GetNodeOrNull<Marker3D>(PartySlot1Path);
        _partySlots.Clear();
        foreach (var path in new[] { PartySlot1Path, PartySlot2Path, PartySlot3Path, PartySlot4Path })
        {
            var m = GetNodeOrNull<Marker3D>(path);
            if (m != null) _partySlots.Add(m);
        }
        _enemySlot1 = GetNodeOrNull<Marker3D>(EnemySlot1Path);
        _enemySlot2 = GetNodeOrNull<Marker3D>(EnemySlot2Path);
        _enemySlot3 = GetNodeOrNull<Marker3D>(EnemySlot3Path);
        _enemySlot4 = GetNodeOrNull<Marker3D>(EnemySlot4Path);

        _inimigos3D.Clear();
        var inimigosContainer = GetNodeOrNull<Node3D>("../Inimigos");
        if (inimigosContainer != null)
        {
            foreach (Node child in inimigosContainer.GetChildren())
            {
                if (child is EnemyEntity3D enemyNode)
                    _inimigos3D.Add(enemyNode);
            }
        }
        if (_inimigos3D.Count == 0)
        {
            var e1 = GetNodeOrNull<EnemyEntity3D>(Enemy1Path);
            var e2 = GetNodeOrNull<EnemyEntity3D>(Enemy2Path);
            if (e1 != null) _inimigos3D.Add(e1);
            if (e2 != null) _inimigos3D.Add(e2);
        }

        if (_camera != null)
        {
            _cameraRotacaoExploracao = _camera.RotationDegrees;
            _cameraFovExploracao = _camera.Fov;
        }
    }

    private void VincularEventos()
    {
        _motor.AoRolar += OnMotorRolouDado;
        _combate.AoLogar += OnCombateLogou;
        _magia.AoLogar += OnMagiaLogou;
        if (_rede != null) _rede.AcaoCombateRealizada += OnAcaoRemotaRecebida;

        if (_triggerArea != null)
        {
            _triggerArea.BodyEntered += OnTriggerBodyEntered;
        }

        if (_hud != null)
        {
            _hud.OnAtacarSolicitado += () => _ = ExecutarAtaqueJogadorAsync();
            _hud.OnMagiaSolicitada += () => _ = ExecutarMagiaOuHabilidadeAsync();
            _hud.OnDefenderSolicitado += () => _ = ExecutarDefenderAsync();
            _hud.OnFugirSolicitado += () => _ = ExecutarFugaAsync();
            _hud.OnTrocarAlvoSolicitado += SelecionarProximoAlvoVivo;
            _hud.OnUsarItemSolicitado += item => _ = ExecutarUsarPocaoAsync(item);
        }
    }

    private void ConfigurarInimigosArea1()
    {
        _monstros.Clear();
        var pneu = Monstro.CriarPneuAmaldicoado();       // 15 HP, CA 12
        var motor = Monstro.CriarMotorAmaldicoado();     // 15 HP, CA 14
        _monstros.Add(pneu);
        _monstros.Add(motor);

        if (_inimigos3D.Count > 0) _inimigos3D[0].VincularMonstro(pneu);
        if (_inimigos3D.Count > 1) _inimigos3D[1].VincularMonstro(motor);
    }

    // ── Gatilho Area3D -> Cutscene -> Combate Seamless ────────────────────────

    private void OnTriggerBodyEntered(Node3D body)
    {
        if (_encontroAtivo || _encontroConcluido) return;
        if (body != _hero) return;

        _ = IniciarFluxoEncontroAsync();
    }

    private async Task IniciarFluxoEncontroAsync()
    {
        _encontroAtivo = true;
        _processandoAcao = true;

        if (_hero != null)
        {
            _hero.MovimentoBloqueado = true;
            _hero.Velocity = Vector3.Zero;
            _hero.CameraFollowAtivo = false;
        }

        if (_cameraRig != null)
        {
            _cameraRig.FollowEnabled = false;
        }

        if (!_cutsceneExibida)
        {
            _cutsceneExibida = true;
            bool podePular = NetworkSessionState.Instance?.EhHostLocal() ?? (_rede == null || !_rede.Conectado || _rede.IsHost());
            var campanha = NetworkSessionState.Instance?.CampanhaAtual;
            var mapaAtual = campanha?.MapaAtual;
            int mapaIdxCut = campanha?.MapaAtualIndex ?? 0;
            int estagioIdxCut = mapaAtual?.EstagioAtualIndex ?? 0;

            if (StageTransitionUI.Instance != null && mapaAtual != null && _estagioAtual != null)
            {
                await StageTransitionUI.Instance.ShowStageTransitionAsync(
                    mapaAtual,
                    mapaIdxCut + 1,
                    _estagioAtual,
                    estagioIdxCut + 1,
                    podePular);
            }
            else if (_hud != null)
            {
                string tituloCena = _estagioAtual != null
                    ? $"{_nomeMapaAtual.ToUpperInvariant()} — {_estagioAtual.Nome.ToUpperInvariant()}"
                    : "ÁREA ATUAL";
                string dialogoIntro = _estagioAtual != null && !string.IsNullOrWhiteSpace(_estagioAtual.Descricao)
                    ? $"{_estagioAtual.Descricao}\n[Dica HD-2D: Pressione ESPAÇO no brilho do anel durante ataques (+2 dano) ou golpes inimigos (Bloqueio -2)!]"
                    : "[Dica HD-2D: Pressione ESPAÇO no brilho do anel durante ataques ou defesas!]";
                string ogvPath = CampaignStageDirector.ResolverCaminhoCutsceneOgv(_estagioAtual?.VideoCutscene);
                string backdropPath = CampaignStageDirector.ResolverImagemMapaFundo(_estagioAtual?.ImagemFundo, mapaIdxCut, estagioIdxCut);

                await _hud.MostrarCutsceneIntroAsync(
                    tituloCena,
                    dialogoIntro,
                    ogvPath,
                    podePular,
                    backdropPath);
            }
        }

        await TransicionarParaArenaCombateAsync();

        // Trilha sonora adaptativa de Combate ou Boss Fight
        int mapaIdx = NetworkSessionState.Instance?.CampanhaAtual.MapaAtualIndex ?? 0;
        bool ehBoss = _monstros.Any(m => m.CR >= 3 || m.VidaMaxima >= 60);
        bool lowPass = (NetworkSessionState.Instance?.DesvantagemAmbientalAtiva ?? false) || mapaIdx == 3;
        AudioDirector3D.Instance?.SetBiomeAndState(mapaIdx, ehBoss ? MusicGameState.Boss : MusicGameState.Combat, aplicarReverb: mapaIdx == 5, aplicarLowPass: lowPass);

        var participantes = new List<ICriatura>();
        foreach (var p in ObterPartyAtual())
        {
            if (p.EstaVivo) participantes.Add(p);
        }
        if (participantes.Count == 0) participantes.Add(_heroiDados);
        participantes.AddRange(_monstros.Where(m => m.EstaVivo));

        _combate.IniciarEncontro(participantes);

        _indiceAlvoSelecionado = 0;
        AtualizarDestaqueAlvo();
        _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);

        _processandoAcao = false;
        await ProcessarTurnoAtualAsync();
    }

    private async Task TransicionarParaArenaCombateAsync()
    {
        var moveEntitiesTween = CreateTween();
        moveEntitiesTween.SetParallel(true);

        if (_hero != null && _partySlot1 != null)
        {
            moveEntitiesTween.TweenProperty(_hero, "global_position", _partySlot1.GlobalPosition, 0.65f)
                             .SetTrans(Tween.TransitionType.Quad)
                             .SetEase(Tween.EaseType.Out);
            _hero.DefinirDirecaoHorizontal(false);
        }

        // Posiciona até 3 aliados remotos conectados nos PartySlot_2..4
        if (_multiplayerSync != null)
        {
            int slotIdx = 1;
            foreach (var aliado in _multiplayerSync.AliadosRemotos)
            {
                if (slotIdx < _partySlots.Count)
                {
                    aliado.DefinirModoCombate(true);
                    moveEntitiesTween.TweenProperty(aliado, "global_position", _partySlots[slotIdx].GlobalPosition, 0.65f)
                                     .SetTrans(Tween.TransitionType.Quad)
                                     .SetEase(Tween.EaseType.Out);
                    slotIdx++;
                }
            }
        }

        Vector3 slot1 = _enemySlot1?.GlobalPosition ?? new Vector3(2.8f, 0.0f, -0.7f);
        Vector3 slot2 = _enemySlot2?.GlobalPosition ?? new Vector3(4.5f, 0.0f, 2.2f);
        // Garante espaçamento mínimo de 2.4u entre inimigos para evitar sobreposição de Label3D
        if (slot1.DistanceTo(slot2) < 2.4f)
        {
            slot2 = slot1 + new Vector3(1.6f, 0.0f, 2.4f);
        }
        Vector3 slot3 = _enemySlot3?.GlobalPosition ?? (slot1 + new Vector3(2.4f, 0.0f, -1.1f));
        if (slot3.DistanceTo(slot1) < 2.2f) slot3 = slot1 + new Vector3(2.4f, 0.0f, -1.1f);
        Vector3 slot4 = _enemySlot4?.GlobalPosition ?? (slot2 + new Vector3(2.2f, 0.0f, 0.8f));
        if (slot4.DistanceTo(slot2) < 2.2f) slot4 = slot2 + new Vector3(2.2f, 0.0f, 0.8f);

        Vector3[] enemySlotGlobals = { slot1, slot2, slot3, slot4 };

        for (int i = 0; i < _inimigos3D.Count; i++)
        {
            if (_inimigos3D[i].Visible && (_inimigos3D[i].Dados?.EstaVivo ?? true))
            {
                moveEntitiesTween.TweenProperty(_inimigos3D[i], "global_position", enemySlotGlobals[i % enemySlotGlobals.Length], 0.65f)
                                 .SetTrans(Tween.TransitionType.Quad)
                                 .SetEase(Tween.EaseType.Out);
            }
        }

        // Calcula o centro real da arena de combate a partir dos slots globais (imune a offset do mapa!)
        Vector3 partyCenter = _partySlot1?.GlobalPosition ?? (_hero?.GlobalPosition ?? new Vector3(-2.0f, 0.05f, 0.5f));
        Vector3 enemyCenter = (_enemySlot1 != null && _enemySlot2 != null)
            ? (_enemySlot1.GlobalPosition + _enemySlot2.GlobalPosition) * 0.5f
            : enemySlotGlobals[0];
        Vector3 arenaCenter = (partyCenter + enemyCenter) * 0.5f;
        Vector3 combatCamGlobal = new Vector3(arenaCenter.X, MathF.Min(partyCenter.Y, enemyCenter.Y), arenaCenter.Z) + CombatCameraOffsetFromArena;

        Task camTask;
        if (_cameraRig != null)
        {
            camTask = _cameraRig.TransitionToCombatAsync(combatCamGlobal, CombatCameraRotationDegrees, CombatCameraFov, 0.75f);
        }
        else if (_camera != null)
        {
            var camTween = CreateTween();
            camTween.SetParallel(true);
            camTween.TweenProperty(_camera, "global_position", combatCamGlobal, 0.75f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            camTween.TweenProperty(_camera, "rotation_degrees", CombatCameraRotationDegrees, 0.75f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            camTween.TweenProperty(_camera, "fov", CombatCameraFov, 0.75f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            camTask = WaitTweenAsync(camTween);
        }
        else
        {
            camTask = Task.CompletedTask;
        }

        await Task.WhenAll(WaitTweenAsync(moveEntitiesTween), camTask);
    }

    // ── Loop de Turnos D&D 5e ─────────────────────────────────────────────────

    private async Task ProcessarTurnoAtualAsync()
    {
        if (!_encontroAtivo) return;

        if (!_combate.EmCombate || _monstros.All(m => !m.EstaVivo))
        {
            await EncerrarEncontroAsync(vitoria: _monstros.All(m => !m.EstaVivo));
            return;
        }

        var daVez = _combate.CriaturaDaVez;
        if (daVez == null)
        {
            await EncerrarEncontroAsync(vitoria: _monstros.All(m => !m.EstaVivo));
            return;
        }

        AtualizarDestaqueAlvo();
        _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);

        if (daVez.Criatura is Personagem personagemTurno)
        {
            bool ehMeuTurno = ReferenceEquals(personagemTurno, _heroiDados)
                           || string.Equals(personagemTurno.Nome, _heroiDados.Nome, StringComparison.OrdinalIgnoreCase);

            if (!ehMeuTurno)
            {
                _hero?.DefinirDestaqueTurno(false);
                var aliadoRemoto = _multiplayerSync?.ObterAliadoPorNome(personagemTurno.Nome);
                aliadoRemoto?.DefinirDestaqueTurno(true);
                _hud?.DefinirTurnoCombate(
                    $"RODADA {_combate.Rodada} • TURNO DE {personagemTurno.Nome}...",
                    turnoDoJogador: false,
                    nomeAlvoAtual: ObterAlvoAtual()?.Dados?.Nome ?? "-",
                    rotuloMagia: "MAGIA");
                return;
            }

            if (_multiplayerSync != null)
            {
                foreach (var a in _multiplayerSync.AliadosRemotos) a.DefinirDestaqueTurno(false);
            }

            _hero?.DefinirDestaqueTurno(true, new Color(0.0f, 0.9608f, 0.8314f, 1.0f));

            if (_heroiDados.EstaMorrendo)
            {
                _processandoAcao = true;
                _hud?.DefinirTurnoCombate($"RODADA {_combate.Rodada} — TESTE DE MORTE", false, "-", "MAGIA");
                await Task.Delay(650);
                _combate.RealizarTesteDeMorte(_heroiDados);
                _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);
                await Task.Delay(750);
                _processandoAcao = false;
                AvancarTurno();
                return;
            }

            var alvo = ObterAlvoAtual();
            string rotuloMagia = _heroiDados.FeiticosConhecidos.Count > 0 ? "MAGIA" : "GOLPE ESP.";
            _hud?.DefinirTurnoCombate(
                $"RODADA {_combate.Rodada} • SEU TURNO ({_heroiDados.Nome})",
                turnoDoJogador: true,
                nomeAlvoAtual: alvo?.Dados?.Nome ?? "Nenhum",
                rotuloMagia: rotuloMagia);
        }
        else if (daVez.Criatura is Monstro monstroAtivo)
        {
            _hero?.DefinirDestaqueTurno(false);

            _hud?.DefinirTurnoCombate(
                $"RODADA {_combate.Rodada} • TURNO INIMIGO: {monstroAtivo.Nome}",
                turnoDoJogador: false,
                nomeAlvoAtual: monstroAtivo.Nome,
                rotuloMagia: "MAGIA");

            await ExecutarTurnoInimigoAsync(monstroAtivo);
        }
    }

    private void AvancarTurno()
    {
        if (!_encontroAtivo) return;

        if (!_combate.EmCombate || _monstros.All(m => !m.EstaVivo))
        {
            _ = EncerrarEncontroAsync(vitoria: _monstros.All(m => !m.EstaVivo));
            return;
        }

        _combate.FinalizarTurno();
        _ = ProcessarTurnoAtualAsync();
    }

    // ── Ações do Jogador + Timed Hits + VFX 3D ────────────────────────────────

    private async Task ExecutarAtaqueJogadorAsync()
    {
        if (_processandoAcao || !_encontroAtivo) return;

        var alvoEntity = ObterAlvoAtual();
        if (alvoEntity?.Dados == null || !alvoEntity.Dados.EstaVivo) return;

        _processandoAcao = true;
        _hud?.DefinirTurnoCombate("ATACANDO...", false, alvoEntity.Dados.Nome, "MAGIA");

        var arma = _heroiDados.ArmaEquipada?.Base;
        string dadoDano = arma?.DadoDano ?? "1d4";
        TipoDano tipoDano = arma?.TipoDanoArma ?? TipoDano.Concussao;
        int modAtrib = ObterModificadorAtaqueHeroi(_heroiDados, arma);
        int bonusAtaque = _heroiDados.BonusProficiencia + modAtrib;

        // 1. Resolução D&D 5e real via MotorRpg / CombateService (respeitando desvantagem ambiental)
        bool desvantagemAmb = NetworkSessionState.Instance?.DesvantagemAmbientalAtiva ?? false;
        int hpAntes = alvoEntity.Dados.VidaAtual;
        var resultado = _combate.ResolverAtaque(
            _heroiDados,
            alvoEntity.Dados,
            dadoDano,
            bonusAtaque,
            modAtrib,
            tipoDano,
            temDesvantagem: desvantagemAmb);

        bool acertou = resultado is ResultadoAtaque.Acerto or ResultadoAtaque.AcertoCritico;
        bool ehCritico = resultado == ResultadoAtaque.AcertoCritico;
        int danoReal = Math.Max(0, hpAntes - alvoEntity.Dados.VidaAtual);

        // 2. Animação de Lunge + Janela de Timed Hit Ofensivo (apenas se MotorRpg confirmou acerto)
        bool timedHitSucesso = false;
        if (acertou && _timedHits != null)
        {
            var timedTask = _timedHits.RunWindowAsync(GetParent(), alvoEntity.GlobalPosition, TimedHitMode.OffensiveAttack);
            if (_hero != null)
            {
                await _hero.PlayLungeAsync(alvoEntity.GlobalPosition);
            }
            timedHitSucesso = await timedTask;
        }
        else if (_hero != null)
        {
            await _hero.PlayLungeAsync(alvoEntity.GlobalPosition);
        }

        // 3. Bônus tático de Timed Hit (+2 normal, +4 em Natural 20)
        int bonusTimed = TimedHitSystem.CalcularBonusDanoOfensivo(timedHitSucesso, ehCritico);
        if (bonusTimed > 0 && alvoEntity.Dados.EstaVivo)
        {
            alvoEntity.Dados.ReceberDano(bonusTimed, tipoDano);
            danoReal += bonusTimed;
            _hud?.AdicionarLog($"⚡ TIMED HIT! +{bonusTimed} de dano tático em {alvoEntity.Dados.Nome}!");
        }
        else if (bonusTimed > 0)
        {
            danoReal += bonusTimed;
            _hud?.AdicionarLog($"⚡ TIMED HIT! +{bonusTimed} de dano tático (golpe finalizador)!");
        }

        await AplicarFeedbackAtaqueNoInimigoAsync(alvoEntity, resultado, danoReal, timedHitSucesso, bonusTimed);
        await TransmitirAcaoOnlineAsync(TipoAcaoCombate.AtaqueNormal, _heroiDados.Nome, alvoEntity.Dados.Nome, danoReal, resultado);

        await Task.Delay(720);
        _processandoAcao = false;
        AvancarTurno();
    }

    private async Task ExecutarMagiaOuHabilidadeAsync()
    {
        if (_processandoAcao || !_encontroAtivo) return;

        var alvoEntity = ObterAlvoAtual();
        if (alvoEntity?.Dados == null || !alvoEntity.Dados.EstaVivo) return;

        _processandoAcao = true;
        _hud?.DefinirTurnoCombate("CONJURANDO...", false, alvoEntity.Dados.Nome, "MAGIA");

        var feiticoDano = _heroiDados.FeiticosPreparados.FirstOrDefault(f => f.Efeito == EfeitoFeitico.Dano)
                       ?? _heroiDados.FeiticosConhecidos.FirstOrDefault(f => f.Efeito == EfeitoFeitico.Dano)
                       ?? _heroiDados.FeiticosConhecidos.FirstOrDefault();

        if (feiticoDano != null)
        {
            int circulo = feiticoDano.EhTruque
                ? 0
                : _heroiDados.SlotsDeMagia.FirstOrDefault(kv => kv.Key >= feiticoDano.Circulo && kv.Value > 0).Key;

            if (!feiticoDano.EhTruque && circulo == 0)
            {
                feiticoDano = _heroiDados.FeiticosConhecidos.FirstOrDefault(f => f.EhTruque) ?? Feitico.RaioDeGelo();
                circulo = 0;
            }

            // Resolução real via MagiaService (já inclui sinergia do Feiticeiro +2 ATK/+2 Dano com Tomo Arcano)
            int hpAntes = alvoEntity.Dados.VidaAtual;
            var resMagia = _magia.Conjurar(_heroiDados, feiticoDano, circulo, alvoEntity.Dados);
            bool acertou = resMagia != ResultadoMagia.AtaqueErrou && resMagia != ResultadoMagia.Erro && resMagia != ResultadoMagia.SemSlots;
            int danoReal = Math.Max(0, hpAntes - alvoEntity.Dados.VidaAtual);

            // Dispara projétil VFX_FireSpell.tscn (luz laranja iluminando o cenário durante o trajeto!)
            RetroSfxPlayer.Play(SfxId.FireSpellCast);
            Vector3 origemMagia = (_hero?.GlobalPosition ?? Vector3.Zero) + Vector3.Up * 0.95f;
            Vector3 destinoMagia = alvoEntity.GlobalPosition + Vector3.Up * 0.95f;
            Task projTask = DispararProjetilFogoAsync(origemMagia, destinoMagia);

            bool timedHitSucesso = false;
            if (acertou && _timedHits != null)
            {
                var timedTask = _timedHits.RunWindowAsync(GetParent(), alvoEntity.GlobalPosition, TimedHitMode.OffensiveAttack);
                await projTask;
                timedHitSucesso = await timedTask;
            }
            else
            {
                await projTask;
            }

            if (!acertou)
            {
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.35f, "ERROU!", new Color(0.8f, 0.8f, 0.9f));
            }
            else
            {
                int bonusTimed = TimedHitSystem.CalcularBonusDanoOfensivo(timedHitSucesso, false);
                if (bonusTimed > 0)
                {
                    if (alvoEntity.Dados.EstaVivo)
                    {
                        alvoEntity.Dados.ReceberDano(bonusTimed, feiticoDano.TipoDanoFeitico ?? TipoDano.Fogo);
                    }
                    danoReal += bonusTimed;
                    _hud?.AdicionarLog($"🔥 TIMED SPELL! +{bonusTimed} de dano arcano em {alvoEntity.Dados.Nome}!");
                }

                Color corFlash = timedHitSucesso ? new Color(1.0f, 0.9f, 0.25f) : new Color(1.0f, 0.55f, 0.2f);
                RetroSfxPlayer.Play(timedHitSucesso ? SfxId.HeavyImpact : SfxId.EnemyHit);
                alvoEntity.PlayHitFlash(corFlash);
                SpawnVfxOneShot(_vfxCosmicBurstScene, alvoEntity.GlobalPosition + Vector3.Up * 0.9f);

                if (timedHitSucesso)
                {
                    FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.8f, $"TIMED HIT! +{bonusTimed}", new Color(1.0f, 0.92f, 0.25f), true);
                    _cameraRig?.Shake(0.22f, 0.22f);
                    if (_cameraRig != null) await _cameraRig.TriggerHitstopAsync(0.05f);
                }
                else
                {
                    _cameraRig?.Shake(0.12f, 0.14f);
                }

                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.38f, $"-{danoReal} 🔥", new Color(1.0f, 0.65f, 0.22f), danoReal >= 10 || timedHitSucesso);
            }

            if (alvoEntity.Dados != null && !alvoEntity.Dados.EstaVivo)
        {
            RetroSfxPlayer.Play(SfxId.EnemyDefeat);
        }
        alvoEntity.AtualizarVisualHp();
            _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);
        }
        else
        {
            // Classes marciais Nível 1: Golpe Tático com Vantagem + Timed Hit + VFX_CosmicBurst
            var arma = _heroiDados.ArmaEquipada?.Base;
            string dadoDano = arma?.DadoDano ?? "1d8";
            TipoDano tipoDano = arma?.TipoDanoArma ?? TipoDano.Cortante;
            int modAtrib = ObterModificadorAtaqueHeroi(_heroiDados, arma);
            int bonusAtaque = _heroiDados.BonusProficiencia + modAtrib;

            int hpAntes = alvoEntity.Dados.VidaAtual;
            var resultado = _combate.ResolverAtaque(
                _heroiDados,
                alvoEntity.Dados,
                dadoDano,
                bonusAtaque,
                modAtrib + 1,
                tipoDano,
                temVantagem: true);

            bool acertou = resultado is ResultadoAtaque.Acerto or ResultadoAtaque.AcertoCritico;
            bool ehCritico = resultado == ResultadoAtaque.AcertoCritico;
            int danoReal = Math.Max(0, hpAntes - alvoEntity.Dados.VidaAtual);

            bool timedHitSucesso = false;
            if (acertou && _timedHits != null)
            {
                var timedTask = _timedHits.RunWindowAsync(GetParent(), alvoEntity.GlobalPosition, TimedHitMode.OffensiveAttack);
                if (_hero != null) await _hero.PlayLungeAsync(alvoEntity.GlobalPosition);
                timedHitSucesso = await timedTask;
            }
            else if (_hero != null)
            {
                await _hero.PlayLungeAsync(alvoEntity.GlobalPosition);
            }

            int bonusTimed = TimedHitSystem.CalcularBonusDanoOfensivo(timedHitSucesso, ehCritico);
            if (bonusTimed > 0)
            {
                if (alvoEntity.Dados.EstaVivo)
                {
                    alvoEntity.Dados.ReceberDano(bonusTimed, tipoDano);
                }
                danoReal += bonusTimed;
                _hud?.AdicionarLog($"⚡ TIMED HIT! +{bonusTimed} de dano tático!");
            }

            if (acertou)
            {
                SpawnVfxOneShot(_vfxCosmicBurstScene, alvoEntity.GlobalPosition + Vector3.Up * 0.85f);
            }

            await AplicarFeedbackAtaqueNoInimigoAsync(alvoEntity, resultado, danoReal, timedHitSucesso, bonusTimed);
        }

        await Task.Delay(720);
        _processandoAcao = false;
        AvancarTurno();
    }

    private async Task ExecutarUsarPocaoAsync(ItemInstancia item)
    {
        if (_processandoAcao) return;
        if (item.Base.Tipo != TipoItem.Pocao) return;

        _processandoAcao = true;

        string expressaoCura = item.Base.Nome.Contains("Grande", StringComparison.OrdinalIgnoreCase) ? "4d4+4"
                             : item.Base.Nome.Contains("Pequena", StringComparison.OrdinalIgnoreCase) ? "1d4+1"
                             : "2d4+2";

        var rolagemCura = _motor.RolarExpressao(expressaoCura);
        int cura = Math.Max(1, rolagemCura.Total);
        _heroiDados.Curar(cura);

        item.Quantidade--;
        if (item.Quantidade <= 0)
        {
            _heroiDados.RemoverItem(item.Id);
        }

        _hud?.AdicionarLog($"🧪 {_heroiDados.Nome} usou {item.NomeExibicao} e recuperou +{cura} HP!");
        RetroSfxPlayer.Play(SfxId.PotionDrink);
        RetroSfxPlayer.Play(SfxId.HealChime, -2.0f);
        if (_hero != null)
        {
            _hero.PlayHitFlash(new Color(0.25f, 1.0f, 0.52f));
            SpawnVfxOneShot(_vfxHealAuraScene, _hero.GlobalPosition + Vector3.Up * 0.25f);
            FloatingDamageText.Spawn(GetParent(), _hero.GlobalPosition + Vector3.Up * 1.45f, $"+{cura} HP", new Color(0.3f, 1.0f, 0.55f));
        }

        _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);

        await Task.Delay(700);
        _processandoAcao = false;

        if (_encontroAtivo)
        {
            AvancarTurno();
        }
    }

    private async Task ExecutarDefenderAsync()
    {
        if (_processandoAcao || !_encontroAtivo) return;

        _processandoAcao = true;
        _heroiDados.Esquivando = true;
        _hud?.AdicionarLog($"🛡 {_heroiDados.Nome} assumiu postura defensiva (Esquivar: inimigos têm Desvantagem).");

        if (_hero != null)
        {
            _hero.PlayHitFlash(new Color(0.3f, 0.85f, 1.0f));
            FloatingDamageText.Spawn(GetParent(), _hero.GlobalPosition + Vector3.Up * 1.45f, "ESQUIVAR!", new Color(0.45f, 0.85f, 1.0f));
        }

        await Task.Delay(600);
        _processandoAcao = false;
        AvancarTurno();
    }

    private async Task ExecutarFugaAsync()
    {
        if (_processandoAcao || !_encontroAtivo) return;

        _processandoAcao = true;
        var rolagemFuga = _motor.RolarD20(_heroiDados.ModDestreza, $"Fugir — {_heroiDados.Nome}");
        if (rolagemFuga.Passou(12))
        {
            _hud?.AdicionarLog($"🏃 {_heroiDados.Nome} conseguiu recuar! ({rolagemFuga.Total} vs CD 12)");
            _combate.EncerrarCombate();
            int mapaIdxFuga = NetworkSessionState.Instance?.CampanhaAtual.MapaAtualIndex ?? 0;
            AudioDirector3D.Instance?.SetBiomeAndState(mapaIdxFuga, MusicGameState.Exploration, aplicarReverb: mapaIdxFuga == 5, aplicarLowPass: mapaIdxFuga == 3);
            await Task.Delay(700);
            _processandoAcao = false;
            await RetornarParaExploracaoAsync(encontroVencido: false);
            return;
        }

        _hud?.AdicionarLog($"❌ Fuga bloqueada pelos monstros! ({rolagemFuga.Total} vs CD 12)");
        await Task.Delay(700);
        _processandoAcao = false;
        AvancarTurno();
    }

    // ── Turno Inimigo + Defesa Cronometrada (Timed Block) ─────────────────────

    private async Task ExecutarTurnoInimigoAsync(Monstro monstro)
    {
        _processandoAcao = true;
        await Task.Delay(450);

        var entity = _inimigos3D.FirstOrDefault(e => ReferenceEquals(e.Dados, monstro));
        var acao = monstro.Acoes.FirstOrDefault() ?? new AcaoMonstro
        {
            Nome = "Investida",
            BonusAtaque = 3,
            DadoDano = "1d6",
            ModificadorDano = 0,
            TipoDano = TipoDano.Concussao
        };

        // 1. Resolve ataque inimigo via CombateService real
        int hpAntes = _heroiDados.VidaAtual;
        bool estavaMortoAntes = _heroiDados.EstaMorto;
        var resultado = _combate.ResolverAtaque(
            monstro,
            _heroiDados,
            acao.DadoDano,
            acao.BonusAtaque,
            acao.ModificadorDano,
            acao.TipoDano,
            temDesvantagem: _heroiDados.Esquivando);

        bool acertou = resultado is ResultadoAtaque.Acerto or ResultadoAtaque.AcertoCritico;
        int danoOriginal = Math.Max(0, hpAntes - _heroiDados.VidaAtual);

        // 2. Abre janela de Defesa Cronometrada (0.22s) enquanto o inimigo avança
        bool bloqueou = false;
        if (acertou && _hero != null && _timedHits != null)
        {
            var blockTask = _timedHits.RunWindowAsync(GetParent(), _hero.GlobalPosition, TimedHitMode.DefensiveBlock);
            if (entity != null)
            {
                await entity.PlayLungeAsync(_hero.GlobalPosition);
            }
            bloqueou = await blockTask;
        }
        else if (entity != null && _hero != null)
        {
            await entity.PlayLungeAsync(_hero.GlobalPosition);
        }

        if (_hero != null)
        {
            if (acertou)
            {
                bool crit = resultado == ResultadoAtaque.AcertoCritico;
                int danoFinal = TimedHitSystem.CalcularDanoAposBloqueio(danoOriginal, bloqueou);
                int mitigado = Math.Max(0, danoOriginal - danoFinal);

                if (bloqueou && mitigado > 0)
                {
                    if (!estavaMortoAntes) _heroiDados.EstaMorto = false;
                    _heroiDados.Curar(mitigado);
                }

                if (bloqueou)
                {
                    _hud?.AdicionarLog($"🛡 BLOQUEADO! Dano reduzido de {danoOriginal} para {danoFinal}!");
                    _hero.PlayHitFlash(new Color(0.25f, 0.85f, 1.0f));
                    entity?.PlayKnockback(_hero.GlobalPosition);

                    var spark = SpawnVfxOneShot(_vfxHitSparksScene, _hero.GlobalPosition + Vector3.Up * 0.9f);
                    spark?.OverrideColor(new Color(0.25f, 0.85f, 1.0f));

                    FloatingDamageText.Spawn(GetParent(), _hero.GlobalPosition + Vector3.Up * 1.85f, "BLOQUEADO!", new Color(0.25f, 0.92f, 1.0f), true);
                    if (danoFinal > 0)
                    {
                        FloatingDamageText.Spawn(GetParent(), _hero.GlobalPosition + Vector3.Up * 1.35f, $"-{danoFinal}", new Color(0.7f, 0.88f, 1.0f));
                    }

                    _cameraRig?.Shake(0.14f, 0.16f);
                    if (_cameraRig != null) await _cameraRig.TriggerHitstopAsync(0.05f);
                }
                else
                {
                    _hero.PlayHitFlash(crit ? new Color(1.0f, 0.2f, 0.2f) : new Color(1.0f, 0.55f, 0.55f));
                    bool ehAtaqueSonicoBoss = EhAtaqueSonicoOuBoss(monstro, acao);
                    if (ehAtaqueSonicoBoss && _vfxSonicWaveScene != null)
                    {
                        RetroSfxPlayer.Play(SfxId.SonicPulse);
                        var wave = _vfxSonicWaveScene.Instantiate<Node3D>();
                        GetParent().AddChild(wave);
                        wave.GlobalPosition = (entity?.GlobalPosition ?? _hero.GlobalPosition) + Vector3.Up * 0.7f;
                        _cameraRig?.Shake(0.26f, 0.28f);
                    }
                    else
                    {
                        RetroSfxPlayer.Play(crit ? SfxId.HeavyImpact : SfxId.EnemyHit);
                        SpawnVfxOneShot(_vfxHitSparksScene, _hero.GlobalPosition + Vector3.Up * 0.85f);
                        _cameraRig?.Shake(crit ? 0.24f : 0.15f, crit ? 0.24f : 0.16f);
                    }

                    // Status negativos temáticos de chefes / monstros avançados
                    AplicarFeedbackStatusBoss(monstro, acao);

                    FloatingDamageText.Spawn(
                        GetParent(),
                        _hero.GlobalPosition + Vector3.Up * 1.45f,
                        crit ? $"CRIT -{danoFinal}!" : $"-{danoFinal}",
                        crit ? new Color(1.0f, 0.25f, 0.25f) : new Color(1.0f, 0.45f, 0.35f),
                        crit);

                    if (crit && _cameraRig != null) await _cameraRig.TriggerHitstopAsync(0.05f);
                }
            }
            else
            {
                string txt = resultado == ResultadoAtaque.ErroCritico ? "FUMBLE!" : "ESQUIVOU!";
                FloatingDamageText.Spawn(GetParent(), _hero.GlobalPosition + Vector3.Up * 1.45f, txt, new Color(0.65f, 0.92f, 1.0f));
            }
        }

        _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);

        await Task.Delay(720);
        _processandoAcao = false;
        AvancarTurno();
    }

    // ── Fim do Encontro (Vitória / Retorno Suave à Exploração) ────────────────

    private async Task EncerrarEncontroAsync(bool vitoria)
    {
        if (!_encontroAtivo) return;

        _hero?.DefinirDestaqueTurno(false);
        foreach (var e in _inimigos3D)
        {
            e.DefinirAlvoSelecionado(false);
        }

        if (vitoria)
        {
            int xpTotal = _monstros.Sum(m => m.XP);
            int niveisGanhos = _heroiDados.GanharXP(xpTotal);
            _hud?.AdicionarLog($"🏆 VITÓRIA! +{xpTotal} XP conquistados na Oficina do Marquinhos!");

            if (niveisGanhos > 0)
            {
                _hud?.AdicionarLog($"✨ LEVEL UP! {_heroiDados.Nome} subiu para o Nível {_heroiDados.Nivel}!");
            }

            foreach (var monstro in _monstros)
            {
                foreach (var loot in monstro.LootGerado)
                {
                    _heroiDados.AdicionarItem(loot);
                    _hud?.AdicionarLog($"🎒 Loot obtido: {loot.NomeExibicao}");
                }
            }

            _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);
            int mapaIdxVit = NetworkSessionState.Instance?.CampanhaAtual.MapaAtualIndex ?? 0;
            AudioDirector3D.Instance?.PlayVictoryFanfareAndResume(mapaIdxVit, ehSafeHub: false);
            if (_hero != null)
            {
                SpawnVfxOneShot(_vfxCosmicBurstScene, _hero.GlobalPosition + Vector3.Up * 1.0f);
                FloatingDamageText.Spawn(GetParent(), _hero.GlobalPosition + Vector3.Up * 1.7f, $"VITÓRIA! +{xpTotal} XP", new Color(1.0f, 0.92f, 0.3f), true);
            }

            await Task.Delay(1400);
            await RetornarParaExploracaoAsync(encontroVencido: true);
        }
        else
        {
            _hud?.AdicionarLog("💀 Você caiu no Ipsep! Marquinhos te puxou pra oficina com metade do HP.");
            _heroiDados.EstaMorto = false;
            _heroiDados.VidaAtual = Math.Max(1, _heroiDados.VidaMaxima / 2);
            _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);
            int mapaIdxDerrota = NetworkSessionState.Instance?.CampanhaAtual.MapaAtualIndex ?? 0;
            AudioDirector3D.Instance?.SetBiomeAndState(mapaIdxDerrota, MusicGameState.Exploration, aplicarReverb: mapaIdxDerrota == 5, aplicarLowPass: mapaIdxDerrota == 3);
            ConfigurarInimigosArea1();

            await Task.Delay(1300);
            await RetornarParaExploracaoAsync(encontroVencido: false);
        }
    }

    private async Task RetornarParaExploracaoAsync(bool encontroVencido)
    {
        _encontroAtivo = false;
        _encontroConcluido = encontroVencido;
        _hero?.DefinirDestaqueTurno(false);

        if (!encontroVencido && _hero != null)
        {
            _hero.Position = new Vector3(-6.5f, 0.05f, 2.2f);
        }

        if (_cameraRig != null)
        {
            await _cameraRig.TransitionToExplorationAsync(0.7f);
        }
        else if (_camera != null && _hero != null)
        {
            var tween = CreateTween();
            tween.SetParallel(true);
            tween.TweenProperty(_camera, "global_position", _hero.GlobalPosition + _hero.CameraOffset, 0.7f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            tween.TweenProperty(_camera, "rotation_degrees", _cameraRotacaoExploracao, 0.7f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            tween.TweenProperty(_camera, "fov", _cameraFovExploracao, 0.7f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            await WaitTweenAsync(tween);
        }

        if (_hero != null)
        {
            _hero.CameraFollowAtivo = true;
            _hero.MovimentoBloqueado = false;
        }

        if (_multiplayerSync != null)
        {
            foreach (var aliado in _multiplayerSync.AliadosRemotos)
            {
                aliado.DefinirDestaqueTurno(false);
                aliado.DefinirModoCombate(false);
            }
        }

        string statusFinal = encontroVencido
            ? "ÁREA LIBERADA! • Avance de estágio ou fale com NPCs [E]"
            : "EXPLORAÇÃO • Aproxime-se do pátio para desafiar os monstros";
        _hud?.DefinirModoExploracao(statusFinal);
        EncontroFinalizado?.Invoke(encontroVencido);
    }

    private void OnAcaoRemotaRecebida(AcaoCombateDto acao)
    {
        if (!_encontroAtivo) return;
        _ = ReproduzirAcaoRemotaAsync(acao);
    }

    private async Task ReproduzirAcaoRemotaAsync(AcaoCombateDto acao)
    {
        var aliado = _multiplayerSync?.ObterAliadoPorNome(acao.AtacanteId);
        var alvo = _inimigos3D.FirstOrDefault(e =>
            e.Dados != null && string.Equals(e.Dados.Nome, acao.AlvoId, StringComparison.OrdinalIgnoreCase))
            ?? ObterAlvoAtual();

        if (aliado != null && alvo != null)
        {
            await aliado.PlayLungeAsync(alvo.GlobalPosition);
        }

        if (alvo?.Dados != null && acao.DanoOuCura > 0 && acao.TipoAcao is TipoAcaoCombate.AtaqueNormal or TipoAcaoCombate.AtaqueEspecial or TipoAcaoCombate.MagiaDano)
        {
            alvo.Dados.ReceberDano(acao.DanoOuCura, TipoDano.Cortante);
            alvo.PlayHitFlash(acao.EhAcertoCritico ? new Color(1.0f, 0.92f, 0.35f) : Colors.White);
            SpawnVfxOneShot(acao.EhAcertoCritico ? _vfxCosmicBurstScene : _vfxHitSparksScene, alvo.GlobalPosition + Vector3.Up * 0.85f);
            FloatingDamageText.Spawn(GetParent(), alvo.GlobalPosition + Vector3.Up * 1.4f, $"-{acao.DanoOuCura}", new Color(1.0f, 0.55f, 0.3f), acao.EhAcertoCritico);
            alvo.AtualizarVisualHp();
        }

        if (!string.IsNullOrWhiteSpace(acao.LogTexto))
        {
            _hud?.AdicionarLog($"🌐 {acao.LogTexto}");
        }

        aliado?.DefinirDestaqueTurno(false);
        AvancarTurno();
    }

    // ── VFX, Feedback & Auxiliares ────────────────────────────────────────────

    private async Task AplicarFeedbackAtaqueNoInimigoAsync(
        EnemyEntity3D alvoEntity,
        ResultadoAtaque resultado,
        int danoReal,
        bool timedHitSucesso,
        int bonusTimed)
    {
        Vector3 impactPos = alvoEntity.GlobalPosition + Vector3.Up * 0.85f;

        switch (resultado)
        {
            case ResultadoAtaque.AcertoCritico:
                RetroSfxPlayer.Play(SfxId.SwordSlash);
                RetroSfxPlayer.Play(SfxId.HeavyImpact);
                alvoEntity.PlayHitFlash(new Color(1.0f, 0.92f, 0.35f));
                SpawnVfxOneShot(_vfxCosmicBurstScene, impactPos);
                SpawnVfxOneShot(_vfxHitSparksScene, impactPos);
                if (timedHitSucesso)
                {
                    FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.9f, $"TIMED HIT! +{bonusTimed}", new Color(0.0f, 0.96f, 0.85f), true);
                }
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.45f, $"CRIT -{danoReal}!", new Color(1.0f, 0.92f, 0.25f), true);
                _cameraRig?.Shake(0.24f, 0.24f);
                if (_cameraRig != null) await _cameraRig.TriggerHitstopAsync(0.05f);
                break;

            case ResultadoAtaque.Acerto:
                RetroSfxPlayer.Play(SfxId.SwordSlash);
                RetroSfxPlayer.Play(SfxId.EnemyHit);
                alvoEntity.PlayHitFlash(timedHitSucesso ? new Color(1.0f, 0.9f, 0.28f) : Colors.White);
                SpawnVfxOneShot(_vfxHitSparksScene, impactPos);
                if (timedHitSucesso)
                {
                    SpawnVfxOneShot(_vfxCosmicBurstScene, impactPos);
                    FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.85f, $"TIMED HIT! +{bonusTimed}", new Color(1.0f, 0.92f, 0.25f), true);
                    _cameraRig?.Shake(0.19f, 0.20f);
                    if (_cameraRig != null) await _cameraRig.TriggerHitstopAsync(0.05f);
                }
                else
                {
                    _cameraRig?.Shake(0.09f, 0.11f);
                }
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.35f, $"-{danoReal}", new Color(1.0f, 0.35f, 0.32f), timedHitSucesso);
                break;

            case ResultadoAtaque.ErroCritico:
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.35f, "FUMBLE!", new Color(0.95f, 0.25f, 0.45f), true);
                break;

            default:
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.35f, "ERROU!", new Color(0.75f, 0.78f, 0.85f));
                break;
        }

        if (alvoEntity.Dados != null && !alvoEntity.Dados.EstaVivo)
        {
            RetroSfxPlayer.Play(SfxId.EnemyDefeat);
        }
        alvoEntity.AtualizarVisualHp();
    }

    private static bool EhAtaqueSonicoOuBoss(Monstro monstro, AcaoMonstro acao)
    {
        if (monstro.CR >= 4 || acao.TipoDano == TipoDano.Trovao || acao.TipoDano == TipoDano.Psiquico)
            return true;

        string texto = $"{monstro.Nome} {acao.Nome}";
        return texto.Contains("Caranguejo", StringComparison.OrdinalIgnoreCase)
            || texto.Contains("Valança", StringComparison.OrdinalIgnoreCase)
            || texto.Contains("Capiba", StringComparison.OrdinalIgnoreCase)
            || texto.Contains("Colosso", StringComparison.OrdinalIgnoreCase)
            || texto.Contains("Microfonia", StringComparison.OrdinalIgnoreCase)
            || texto.Contains("Sônic", StringComparison.OrdinalIgnoreCase);
    }

    private void AplicarFeedbackStatusBoss(Monstro monstro, AcaoMonstro acao)
    {
        string texto = $"{monstro.Nome} {acao.Nome}";
        if (texto.Contains("Argila", StringComparison.OrdinalIgnoreCase) || texto.Contains("Barro", StringComparison.OrdinalIgnoreCase))
        {
            _heroiDados.AdicionarCondicao(CondicaoStatus.Imobilizado);
            _hud?.AdicionarLog($"🧱 LENTIDÃO DE ARGILA aplicada em {_heroiDados.Nome}!");
        }
        else if (acao.TipoDano == TipoDano.Veneno)
        {
            _heroiDados.AdicionarCondicao(CondicaoStatus.Envenenado);
        }
        else if (texto.Contains("Garra", StringComparison.OrdinalIgnoreCase) || texto.Contains("Sangr", StringComparison.OrdinalIgnoreCase))
        {
            _heroiDados.AdicionarCondicao(CondicaoStatus.Sangrando);
        }

        if (NetworkSessionState.Instance != null)
        {
            _hero?.AtualizarBadgeStatus(CampaignStageDirector.ObterResumoStatusHeroi(NetworkSessionState.Instance));
        }
    }

    private VfxOneShot3D? SpawnVfxOneShot(PackedScene? prefab, Vector3 worldPos)
    {
        if (prefab == null) return null;

        var instance = prefab.Instantiate<Node3D>();
        GetParent().AddChild(instance);
        instance.GlobalPosition = worldPos;
        return instance as VfxOneShot3D;
    }

    private async Task DispararProjetilFogoAsync(Vector3 origem, Vector3 destino)
    {
        if (_vfxFireSpellScene == null)
        {
            await Task.Delay(260);
            return;
        }

        var proj = _vfxFireSpellScene.Instantiate<VfxFireProjectile3D>();
        GetParent().AddChild(proj);
        await proj.LaunchAsync(origem, destino, 0.34f);
    }

    private async Task WaitTweenAsync(Tween tween)
    {
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    private EnemyEntity3D? ObterAlvoAtual()
    {
        var vivos = _inimigos3D.Where(e => e.Dados != null && e.Dados.EstaVivo).ToList();
        if (vivos.Count == 0) return null;

        if (_indiceAlvoSelecionado >= vivos.Count)
            _indiceAlvoSelecionado = 0;

        return vivos[_indiceAlvoSelecionado];
    }

    private void SelecionarProximoAlvoVivo()
    {
        var vivos = _inimigos3D.Where(e => e.Dados != null && e.Dados.EstaVivo).ToList();
        if (vivos.Count == 0) return;

        _indiceAlvoSelecionado = (_indiceAlvoSelecionado + 1) % vivos.Count;
        AtualizarDestaqueAlvo();

        var alvo = vivos[_indiceAlvoSelecionado];
        string rotuloMagia = _heroiDados.FeiticosConhecidos.Count > 0 ? "MAGIA" : "GOLPE ESP.";
        string resumoAlvo = alvo.Dados != null
            ? $"{alvo.Dados.Nome} ({alvo.Dados.VidaAtual}/{alvo.Dados.VidaMaxima} HP | CA {alvo.Dados.ClasseArmadura})"
            : "-";
        _hud?.DefinirTurnoCombate(
            $"RODADA {_combate.Rodada} • SEU TURNO ({_heroiDados.Nome})",
            turnoDoJogador: true,
            nomeAlvoAtual: resumoAlvo,
            rotuloMagia: rotuloMagia);
    }

    private void AtualizarDestaqueAlvo()
    {
        var alvoAtual = ObterAlvoAtual();
        foreach (var e in _inimigos3D)
        {
            e.DefinirAlvoSelecionado(_encontroAtivo && ReferenceEquals(e, alvoAtual));
        }
    }

    private static int ObterModificadorAtaqueHeroi(Personagem heroi, ItemBase? arma)
    {
        if (arma != null && arma.EhArmaDeDistancia)
            return heroi.ModDestreza;

        return heroi.Classe switch
        {
            ClassePersonagem.Ladino or ClassePersonagem.Monge or ClassePersonagem.Ranger => Math.Max(heroi.ModForca, heroi.ModDestreza),
            ClassePersonagem.Mago or ClassePersonagem.Necromante => heroi.ModInteligencia,
            ClassePersonagem.Feiticeiro or ClassePersonagem.Bardo => heroi.ModCarisma,
            ClassePersonagem.Clerigo or ClassePersonagem.Druida => heroi.ModSabedoria,
            _ => heroi.ModForca
        };
    }

    private IReadOnlyList<Personagem> ObterPartyAtual()
    {
        if (NetworkSessionState.Instance != null && NetworkSessionState.Instance.Party.Count > 0)
            return NetworkSessionState.Instance.Party;

        if (GameBootstrap.Instance != null && GameBootstrap.Instance.Party.Count > 0)
            return GameBootstrap.Instance.Party;

        return new[] { _heroiDados };
    }

    private async Task TransmitirAcaoOnlineAsync(TipoAcaoCombate tipo, string atacante, string alvo, int dano, ResultadoAtaque res)
    {
        if (_rede == null || !_rede.Conectado) return;

        await _rede.EnviarAcaoCombateAsync(new AcaoCombateDto
        {
            TipoAcao = tipo,
            AtacanteId = atacante,
            AlvoId = alvo,
            DanoOuCura = dano,
            EhAcertoCritico = res == ResultadoAtaque.AcertoCritico,
            EhErroCritico = res == ResultadoAtaque.ErroCritico,
            LogTexto = $"{atacante} atacou {alvo} ({dano} dano)"
        });
    }

    private void OnMotorRolouDado(ResultadoRolagem rolagem)
    {
        if (rolagem.Faces == 20)
        {
            _hud?.ExibirRolagemDado(rolagem);
        }
    }

    private void OnCombateLogou(LogCombate log)
    {
        _hud?.AdicionarLog(log.Mensagem);
    }

    private void OnMagiaLogou(string msg)
    {
        _hud?.AdicionarLog(msg);
    }
}
