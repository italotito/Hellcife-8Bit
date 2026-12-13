using DungeonVTT.Core;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Interfaces;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;
using Godot;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Network;
using HellcifeBit.Client3D.Player;
using HellcifeBit.Client3D.UI;

namespace HellcifeBit.Client3D.Combat;

/// <summary>
/// Gerenciador de Combate Seamless (sem troca de tela) para Hellcife 3D.
/// Orquestra o gatilho Area3D, cutscene/intro pulável pelo Host, transição suave de câmera e posições via Tween,
/// e execução real das regras D&amp;D 5e via CombateService, MagiaService e MotorRpg do HellcifeBit.Core.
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
    public NodePath Enemy1Path { get; set; } = new("../Inimigos/PneuAmaldicoado");

    [Export]
    public NodePath Enemy2Path { get; set; } = new("../Inimigos/MotorAssombrado");

    [Export]
    public NodePath PartySlot1Path { get; set; } = new("../TacticalSlots/PartySlot_1");

    [Export]
    public NodePath EnemySlot1Path { get; set; } = new("../TacticalSlots/EnemySlot_1");

    [Export]
    public NodePath EnemySlot2Path { get; set; } = new("../TacticalSlots/EnemySlot_2");

    [ExportGroup("Câmera Cinematográfica de Combate")]
    [Export]
    public Vector3 CombatCameraPosition { get; set; } = new(0.8f, 4.35f, 6.25f);

    [Export]
    public Vector3 CombatCameraRotationDegrees { get; set; } = new(-31.0f, 0.0f, 0.0f);

    [Export]
    public float CombatCameraFov { get; set; } = 32.0f;

    private HeroController25D? _hero;
    private Camera3D? _camera;
    private Area3D? _triggerArea;
    private CombatHUD? _hud;

    private readonly List<EnemyEntity3D> _inimigos3D = new();
    private readonly List<Monstro> _monstros = new();

    private Marker3D? _partySlot1;
    private Marker3D? _enemySlot1;
    private Marker3D? _enemySlot2;

    private MotorRpg _motor = null!;
    private CombateService _combate = null!;
    private MagiaService _magia = null!;
    private Personagem _heroiDados = null!;
    private SignalRClientService? _rede;

    private bool _encontroAtivo;
    private bool _encontroConcluido;
    private bool _cutsceneExibida;
    private bool _processandoAcao;
    private int _indiceAlvoSelecionado;

    private Vector3 _cameraRotacaoExploracao = new(-35.0f, 0.0f, 0.0f);
    private float _cameraFovExploracao = 38.0f;

    public bool EmCombate => _encontroAtivo;

    public override void _Ready()
    {
        InicializarServicosCore();
        MapearNosCena();
        VincularEventos();
        ConfigurarInimigosArea1();

        _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);
        _hud?.DefinirModoExploracao();
        _hud?.AdicionarLog("📍 Oficina do Marquinhos (Ipsep). Avance ao pátio para investigar.");
    }

    public override void _ExitTree()
    {
        if (_motor != null) _motor.AoRolar -= OnMotorRolouDado;
        if (_combate != null) _combate.AoLogar -= OnCombateLogou;
        if (_magia != null) _magia.AoLogar -= OnMagiaLogou;
    }

    /// <summary>Permite trocar o herói local em tempo de execução (ex: testar Guerreiro vs Feiticeiro com Tomo Arcano).</summary>
    public void AtualizarHeroiLocal(Personagem novoHeroi)
    {
        if (_encontroAtivo) return;
        _heroiDados = novoHeroi;
        _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);
        _hud?.AdicionarLog($"🎭 Classe ativa: {_heroiDados.Classe} ({_heroiDados.ArmaEquipada?.NomeExibicao ?? "Desarmado"}).");
    }

    private void InicializarServicosCore()
    {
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
            // Permite rodar Mapa01_OficinaMarquinhos.tscn isoladamente direto pelo F6 do Godot!
            _motor = new MotorRpg();
            _combate = new CombateService(_motor);
            _magia = new MagiaService(_motor);
            _heroiDados = FichaService.CriarGuerreiroBasico("Sobrevivente do Ipsep");
            _rede = SignalRClientService.Instance;
        }
    }

    private void MapearNosCena()
    {
        _hero = GetNodeOrNull<HeroController25D>(HeroPath);
        _camera = GetNodeOrNull<Camera3D>(CameraPath);
        _triggerArea = GetNodeOrNull<Area3D>(TriggerAreaPath);
        _hud = GetNodeOrNull<CombatHUD>(HudPath);

        _partySlot1 = GetNodeOrNull<Marker3D>(PartySlot1Path);
        _enemySlot1 = GetNodeOrNull<Marker3D>(EnemySlot1Path);
        _enemySlot2 = GetNodeOrNull<Marker3D>(EnemySlot2Path);

        var e1 = GetNodeOrNull<EnemyEntity3D>(Enemy1Path);
        var e2 = GetNodeOrNull<EnemyEntity3D>(Enemy2Path);
        _inimigos3D.Clear();
        if (e1 != null) _inimigos3D.Add(e1);
        if (e2 != null) _inimigos3D.Add(e2);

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

        // 1. Cutscene / Introdução narrativa (suporta vídeo .ogv ou overlay HD-2D pulável pelo Host)
        if (!_cutsceneExibida && _hud != null)
        {
            _cutsceneExibida = true;
            bool podePular = _rede == null || !_rede.Conectado || _rede.IsHost();
            string dialogoIntro =
                "Marquinhos Mecânico: \"Socorro, Magão me ajuda aqui!! Sai daí, Têca!! E cadê Siro pelo amor de Deus???\"\n" +
                "Magão: \"E eu sei lá onde tá Siro, Marquinho! Vou fazer uma reza braba aqui pra a gente não morrer!\"\n" +
                "[Cena: Borracharia-Monstros.mp4 pronta em Assets/Videos — Pneu Amaldiçoado e Motor Assombrado avançam!]";

            await _hud.MostrarCutsceneIntroAsync(
                "ÁREA 1 — OFICINA DO MARQUINHOS (IPSEP)",
                dialogoIntro,
                "res://Assets/Videos/Borracharia-Monstros.ogv",
                podePular);
        }

        // 2. Transição Seamless da Câmera e Posicionamento Tático (Marker3D) via Tween
        await TransicionarParaArenaCombateAsync();

        // 3. Inicia o Encontro real no CombateService (rola iniciativa D20)
        var participantes = new List<ICriatura> { _heroiDados };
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
        var tween = CreateTween();
        tween.SetParallel(true);

        if (_camera != null)
        {
            tween.TweenProperty(_camera, "global_position", CombatCameraPosition, 0.75f)
                 .SetTrans(Tween.TransitionType.Cubic)
                 .SetEase(Tween.EaseType.InOut);
            tween.TweenProperty(_camera, "rotation_degrees", CombatCameraRotationDegrees, 0.75f)
                 .SetTrans(Tween.TransitionType.Cubic)
                 .SetEase(Tween.EaseType.InOut);
            tween.TweenProperty(_camera, "fov", CombatCameraFov, 0.75f)
                 .SetTrans(Tween.TransitionType.Cubic)
                 .SetEase(Tween.EaseType.InOut);
        }

        if (_hero != null && _partySlot1 != null)
        {
            tween.TweenProperty(_hero, "global_position", _partySlot1.GlobalPosition, 0.65f)
                 .SetTrans(Tween.TransitionType.Quad)
                 .SetEase(Tween.EaseType.Out);
            if (_hero.SpriteNode != null)
            {
                _hero.SpriteNode.FlipH = false;
            }
        }

        if (_inimigos3D.Count > 0 && _enemySlot1 != null && (_inimigos3D[0].Dados?.EstaVivo ?? true))
        {
            tween.TweenProperty(_inimigos3D[0], "global_position", _enemySlot1.GlobalPosition, 0.65f)
                 .SetTrans(Tween.TransitionType.Quad)
                 .SetEase(Tween.EaseType.Out);
        }

        if (_inimigos3D.Count > 1 && _enemySlot2 != null && (_inimigos3D[1].Dados?.EstaVivo ?? true))
        {
            tween.TweenProperty(_inimigos3D[1], "global_position", _enemySlot2.GlobalPosition, 0.65f)
                 .SetTrans(Tween.TransitionType.Quad)
                 .SetEase(Tween.EaseType.Out);
        }

        await ToSignal(tween, Tween.SignalName.Finished);
    }

    // ── Loop de Turnos D&D 5e ─────────────────────────────────────────────────

    private async Task ProcessarTurnoAtualAsync()
    {
        if (!_encontroAtivo) return;

        if (!_combate.EmCombate)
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

        if (daVez.Criatura is Personagem)
        {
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

        if (!_combate.EmCombate)
        {
            _ = EncerrarEncontroAsync(vitoria: _monstros.All(m => !m.EstaVivo));
            return;
        }

        _combate.FinalizarTurno();
        _ = ProcessarTurnoAtualAsync();
    }

    // ── Ações do Jogador ──────────────────────────────────────────────────────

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

        if (_hero != null)
        {
            await _hero.PlayLungeAsync(alvoEntity.GlobalPosition);
        }

        int hpAntes = alvoEntity.Dados.VidaAtual;
        var resultado = _combate.ResolverAtaque(
            _heroiDados,
            alvoEntity.Dados,
            dadoDano,
            bonusAtaque,
            modAtrib,
            tipoDano);

        int danoReal = Math.Max(0, hpAntes - alvoEntity.Dados.VidaAtual);
        AplicarFeedbackAtaqueNoInimigo(alvoEntity, resultado, danoReal);

        await TransmitirAcaoOnlineAsync(TipoAcaoCombate.AtaqueNormal, _heroiDados.Nome, alvoEntity.Dados.Nome, danoReal, resultado);

        await Task.Delay(750);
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

        // Se a classe possui feitiços (Mago, Feiticeiro, Clérigo, etc.), usa o MagiaService real do Core
        var feiticoDano = _heroiDados.FeiticosPreparados.FirstOrDefault(f => f.Efeito == EfeitoFeitico.Dano)
                       ?? _heroiDados.FeiticosConhecidos.FirstOrDefault(f => f.Efeito == EfeitoFeitico.Dano)
                       ?? _heroiDados.FeiticosConhecidos.FirstOrDefault();

        if (feiticoDano != null)
        {
            int circulo = feiticoDano.EhTruque
                ? 0
                : _heroiDados.SlotsDeMagia.FirstOrDefault(kv => kv.Key >= feiticoDano.Circulo && kv.Value > 0).Key;

            // Se acabou slot de 1º círculo, tenta truque de dano (ex: Raio de Gelo)
            if (!feiticoDano.EhTruque && circulo == 0)
            {
                feiticoDano = _heroiDados.FeiticosConhecidos.FirstOrDefault(f => f.EhTruque) ?? Feitico.RaioDeGelo();
                circulo = 0;
            }

            if (_hero != null)
            {
                await _hero.PlayLungeAsync(alvoEntity.GlobalPosition);
            }

            int hpAntes = alvoEntity.Dados.VidaAtual;
            var resMagia = _magia.Conjurar(_heroiDados, feiticoDano, circulo, alvoEntity.Dados);
            int danoReal = Math.Max(0, hpAntes - alvoEntity.Dados.VidaAtual);

            if (resMagia == ResultadoMagia.AtaqueErrou)
            {
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.35f, "ERROU!", new Color(0.8f, 0.8f, 0.9f));
            }
            else if (danoReal > 0)
            {
                alvoEntity.PlayHitFlash(new Color(0.45f, 0.9f, 1.0f));
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.4f, $"-{danoReal} ✨", new Color(0.35f, 0.92f, 1.0f), danoReal >= 10);
            }

            alvoEntity.AtualizarVisualHp();
            _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);
        }
        else
        {
            // Classes marciais Nível 1 (ex: Guerreiro): Golpe Tático com Vantagem (2d20 via MotorRpg)
            var arma = _heroiDados.ArmaEquipada?.Base;
            string dadoDano = arma?.DadoDano ?? "1d8";
            TipoDano tipoDano = arma?.TipoDanoArma ?? TipoDano.Cortante;
            int modAtrib = ObterModificadorAtaqueHeroi(_heroiDados, arma);
            int bonusAtaque = _heroiDados.BonusProficiencia + modAtrib;

            if (_hero != null)
            {
                await _hero.PlayLungeAsync(alvoEntity.GlobalPosition);
            }

            int hpAntes = alvoEntity.Dados.VidaAtual;
            var resultado = _combate.ResolverAtaque(
                _heroiDados,
                alvoEntity.Dados,
                dadoDano,
                bonusAtaque,
                modAtrib + 1,
                tipoDano,
                temVantagem: true);

            int danoReal = Math.Max(0, hpAntes - alvoEntity.Dados.VidaAtual);
            AplicarFeedbackAtaqueNoInimigo(alvoEntity, resultado, danoReal);
        }

        await Task.Delay(750);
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
        if (_hero != null)
        {
            _hero.PlayHitFlash(new Color(0.35f, 1.0f, 0.55f));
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

    // ── Turno da IA dos Monstros ──────────────────────────────────────────────

    private async Task ExecutarTurnoInimigoAsync(Monstro monstro)
    {
        _processandoAcao = true;
        await Task.Delay(550);

        var entity = _inimigos3D.FirstOrDefault(e => ReferenceEquals(e.Dados, monstro));
        var acao = monstro.Acoes.FirstOrDefault() ?? new AcaoMonstro
        {
            Nome = "Investida",
            BonusAtaque = 3,
            DadoDano = "1d6",
            ModificadorDano = 0,
            TipoDano = TipoDano.Concussao
        };

        if (entity != null && _hero != null)
        {
            await entity.PlayLungeAsync(_hero.GlobalPosition);
        }

        int hpAntes = _heroiDados.VidaAtual;
        var resultado = _combate.ResolverAtaque(
            monstro,
            _heroiDados,
            acao.DadoDano,
            acao.BonusAtaque,
            acao.ModificadorDano,
            acao.TipoDano,
            temDesvantagem: _heroiDados.Esquivando);

        int danoSofrido = Math.Max(0, hpAntes - _heroiDados.VidaAtual);

        if (_hero != null)
        {
            if (resultado is ResultadoAtaque.Acerto or ResultadoAtaque.AcertoCritico)
            {
                bool crit = resultado == ResultadoAtaque.AcertoCritico;
                _hero.PlayHitFlash(crit ? new Color(1.0f, 0.2f, 0.2f) : new Color(1.0f, 0.55f, 0.55f));
                FloatingDamageText.Spawn(
                    GetParent(),
                    _hero.GlobalPosition + Vector3.Up * 1.45f,
                    crit ? $"CRIT -{danoSofrido}!" : $"-{danoSofrido}",
                    crit ? new Color(1.0f, 0.25f, 0.25f) : new Color(1.0f, 0.45f, 0.35f),
                    crit);
            }
            else
            {
                string txt = resultado == ResultadoAtaque.ErroCritico ? "FUMBLE!" : "ESQUIVOU!";
                FloatingDamageText.Spawn(GetParent(), _hero.GlobalPosition + Vector3.Up * 1.45f, txt, new Color(0.65f, 0.92f, 1.0f));
            }
        }

        _hud?.AtualizarParty(ObterPartyAtual(), _heroiDados);

        await Task.Delay(750);
        _processandoAcao = false;
        AvancarTurno();
    }

    // ── Fim do Encontro (Vitória / Retorno Suave à Exploração) ────────────────

    private async Task EncerrarEncontroAsync(bool vitoria)
    {
        if (!_encontroAtivo) return;

        foreach (var e in _inimigos3D)
        {
            e.DefinirAlvoSelecionado(false);
        }

        if (vitoria)
        {
            int xpTotal = _monstros.Sum(m => m.XP);
            int niveisGanhos = _heroiDados.GanharXP(xpTotal);
            _hud?.AdicionarLog($"🏆 VITÓRIA! + {xpTotal} XP conquistados na Oficina do Marquinhos!");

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
            if (_hero != null)
            {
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
            ConfigurarInimigosArea1();

            await Task.Delay(1300);
            await RetornarParaExploracaoAsync(encontroVencido: false);
        }
    }

    private async Task RetornarParaExploracaoAsync(bool encontroVencido)
    {
        _encontroAtivo = false;
        _encontroConcluido = encontroVencido;

        if (!encontroVencido && _hero != null)
        {
            // Afasta levemente o herói da área do gatilho para poder re-entrar quando quiser
            _hero.GlobalPosition = new Vector3(-6.5f, 0.05f, 2.2f);
        }

        if (_camera != null && _hero != null)
        {
            var tween = CreateTween();
            tween.SetParallel(true);
            tween.TweenProperty(_camera, "global_position", _hero.GlobalPosition + _hero.CameraOffset, 0.7f)
                 .SetTrans(Tween.TransitionType.Cubic)
                 .SetEase(Tween.EaseType.InOut);
            tween.TweenProperty(_camera, "rotation_degrees", _cameraRotacaoExploracao, 0.7f)
                 .SetTrans(Tween.TransitionType.Cubic)
                 .SetEase(Tween.EaseType.InOut);
            tween.TweenProperty(_camera, "fov", _cameraFovExploracao, 0.7f)
                 .SetTrans(Tween.TransitionType.Cubic)
                 .SetEase(Tween.EaseType.InOut);
            await ToSignal(tween, Tween.SignalName.Finished);
        }

        if (_hero != null)
        {
            _hero.CameraFollowAtivo = true;
            _hero.MovimentoBloqueado = false;
        }

        string statusFinal = encontroVencido
            ? "OFICINA LIBERADA! • Continue explorando (I: Inventário)"
            : "EXPLORAÇÃO • Aproxime-se do pátio para desafiar os monstros";
        _hud?.DefinirModoExploracao(statusFinal);
    }

    // ── Auxiliares ────────────────────────────────────────────────────────────

    private void AplicarFeedbackAtaqueNoInimigo(EnemyEntity3D alvoEntity, ResultadoAtaque resultado, int danoReal)
    {
        switch (resultado)
        {
            case ResultadoAtaque.AcertoCritico:
                alvoEntity.PlayHitFlash(new Color(1.0f, 0.92f, 0.35f));
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.45f, $"CRIT -{danoReal}!", new Color(1.0f, 0.92f, 0.25f), true);
                break;
            case ResultadoAtaque.Acerto:
                alvoEntity.PlayHitFlash(Colors.White);
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.35f, $"-{danoReal}", new Color(1.0f, 0.35f, 0.32f));
                break;
            case ResultadoAtaque.ErroCritico:
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.35f, "FUMBLE!", new Color(0.95f, 0.25f, 0.45f), true);
                break;
            default:
                FloatingDamageText.Spawn(GetParent(), alvoEntity.GlobalPosition + Vector3.Up * 1.35f, "ERROU!", new Color(0.75f, 0.78f, 0.85f));
                break;
        }

        alvoEntity.AtualizarVisualHp();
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
        _hud?.DefinirTurnoCombate(
            $"RODADA {_combate.Rodada} • SEU TURNO ({_heroiDados.Nome})",
            turnoDoJogador: true,
            nomeAlvoAtual: alvo.Dados?.Nome ?? "-",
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
