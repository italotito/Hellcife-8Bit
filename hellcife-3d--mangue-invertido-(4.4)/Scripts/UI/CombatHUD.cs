using DungeonVTT.Core;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;
using Godot;
using HellcifeBit.Client3D.Core;

namespace HellcifeBit.Client3D.UI;

/// <summary>
/// HUD 32-bit estilizada (640x360 pixel-perfect) para exploração, cutscene introdutória e combate seamless.
/// Exibe painel da party (HP/XP), menu de ações D&amp;D, overlay de rolagem D20, gaveta de inventário
/// com tooltips/quantidades e log compacto das últimas 4 ações.
/// </summary>
public partial class CombatHUD : CanvasLayer
{
    public event Action? OnAtacarSolicitado;
    public event Action? OnMagiaSolicitada;
    public event Action? OnDefenderSolicitado;
    public event Action? OnFugirSolicitado;
    public event Action? OnTrocarAlvoSolicitado;
    public event Action<ItemInstancia>? OnUsarItemSolicitado;

    // Nós da cena CombatHUD.tscn
    private Label _partyNameLabel = null!;
    private Label _partyStatsLabel = null!;
    private ProgressBar _hpBar = null!;
    private Label _hpValueLabel = null!;
    private ProgressBar _xpBar = null!;
    private Label _xpValueLabel = null!;
    private Label _synergyBadge = null!;

    private Label _statusBannerLabel = null!;

    private PanelContainer _actionPanel = null!;
    private Button _btnAlvo = null!;
    private Button _btnAtacar = null!;
    private Button _btnMagia = null!;
    private Button _btnInventario = null!;
    private Button _btnDefender = null!;
    private Button _btnFugir = null!;

    private PanelContainer _dicePanel = null!;
    private TextureRect _diceIcon = null!;
    private Label _diceTitleLabel = null!;
    private Label _diceNumberLabel = null!;
    private Label _diceFormulaLabel = null!;
    private Label _diceBadgeLabel = null!;

    private PanelContainer _inventoryPanel = null!;
    private VBoxContainer _inventoryList = null!;
    private Label _inventoryTooltip = null!;
    private Button _btnFecharInventario = null!;

    private Label _combatLogLabel = null!;

    // Cutscene / Intro overlay
    private Control _cutsceneOverlay = null!;
    private TextureRect _cutsceneBackdrop = null!;
    private VideoStreamPlayer _cutsceneVideo = null!;
    private Label _cutsceneTitleLabel = null!;
    private Label _cutsceneDialogueLabel = null!;
    private Button _btnPularCutscene = null!;

    private readonly Queue<string> _logLinhas = new();
    private const int MaxLogLinhas = 4;

    private IReadOnlyList<Personagem> _partyAtual = Array.Empty<Personagem>();
    private Personagem? _heroiAtual;
    private bool _emTurnoJogador;
    private TaskCompletionSource<bool>? _cutsceneTcs;
    private CancellationTokenSource? _diceAnimCts;

    public override void _Ready()
    {
        MapearNos();
        AplicarEstiloRetroNeon();
        ConectarBotoes();

        _actionPanel.Visible = false;
        _dicePanel.Visible = false;
        _inventoryPanel.Visible = false;
        _cutsceneOverlay.Visible = false;

        var dadoTex = PixelArtTextureFactory.LoadTexture("res://Assets/UI/dado.png");
        if (dadoTex != null)
        {
            _diceIcon.Texture = dadoTex;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_cutsceneOverlay.Visible && _cutsceneTcs != null)
        {
            if (@event.IsActionPressed("jump") || @event.IsActionPressed("interact") || @event.IsActionPressed("ui_accept"))
            {
                FinalizarCutscene();
                GetViewport().SetInputAsHandled();
            }
            return;
        }

        if (@event is InputEventKey key && key.Pressed && !key.Echo)
        {
            if (key.Keycode == Key.I)
            {
                AlternarGavetaInventario();
                GetViewport().SetInputAsHandled();
            }
            else if (key.Keycode == Key.Tab && _emTurnoJogador)
            {
                OnTrocarAlvoSolicitado?.Invoke();
                GetViewport().SetInputAsHandled();
            }
        }
    }

    // ── Atualização da Party / Exploração / Turno ─────────────────────────────

    public void AtualizarParty(IReadOnlyList<Personagem> party, Personagem? heroiAtivo)
    {
        _partyAtual = party;
        _heroiAtual = heroiAtivo ?? party.FirstOrDefault();

        if (_heroiAtual == null) return;

        _partyNameLabel.Text = $"{_heroiAtual.Nome}  [{_heroiAtual.Classe} Nv.{_heroiAtual.Nivel}]";
        _partyStatsLabel.Text = $"CA {_heroiAtual.ClasseArmadura} | Arma: {_heroiAtual.ArmaEquipada?.NomeExibicao ?? "Desarmado"}";

        _hpBar.MaxValue = Math.Max(1, _heroiAtual.VidaMaxima);
        _hpBar.Value = Math.Clamp(_heroiAtual.VidaAtual, 0, _heroiAtual.VidaMaxima);
        _hpValueLabel.Text = $"HP {_heroiAtual.VidaAtual}/{_heroiAtual.VidaMaxima}";

        int xpProx = CalcularXpProximoNivel(_heroiAtual.Nivel);
        _xpBar.MaxValue = Math.Max(1, xpProx);
        _xpBar.Value = Math.Clamp(_heroiAtual.XP, 0, xpProx);
        _xpValueLabel.Text = $"XP {_heroiAtual.XP}/{xpProx}";

        bool sinergiaTomo = _heroiAtual.Classe == ClassePersonagem.Feiticeiro &&
                            _heroiAtual.Inventario.Any(i => i.Equipado && i.Base.Nome.Contains("Tomo", StringComparison.OrdinalIgnoreCase));
        _synergyBadge.Visible = sinergiaTomo;
        if (sinergiaTomo)
        {
            _synergyBadge.Text = "★ TOMO ARCANO (+2 ATK / +2 DANO)";
        }

        if (_inventoryPanel.Visible)
        {
            PopularGavetaInventario();
        }
    }

    public void DefinirModoExploracao(string textoStatus = "EXPLORAÇÃO • WASD: Andar | ESPAÇO: Pular | I: Bolsa | F1: Classe")
    {
        _emTurnoJogador = false;
        _actionPanel.Visible = false;
        _statusBannerLabel.Text = textoStatus;
        _statusBannerLabel.Modulate = new Color(0.55f, 0.95f, 1.0f);
    }

    public void DefinirTurnoCombate(string textoStatus, bool turnoDoJogador, string nomeAlvoAtual, string rotuloMagia)
    {
        _emTurnoJogador = turnoDoJogador;
        _statusBannerLabel.Text = textoStatus;
        _statusBannerLabel.Modulate = turnoDoJogador
            ? new Color(0.25f, 1.0f, 0.85f)
            : new Color(1.0f, 0.45f, 0.45f);

        _actionPanel.Visible = turnoDoJogador;
        _btnAlvo.Text = $"ALVO: {nomeAlvoAtual} [TAB]";
        _btnMagia.Text = $"[{rotuloMagia}]";

        if (!turnoDoJogador)
        {
            _inventoryPanel.Visible = false;
        }
    }

    public void AdicionarLog(string mensagem)
    {
        if (string.IsNullOrWhiteSpace(mensagem)) return;

        string limpa = mensagem.Replace("\n", " ").Trim();
        if (limpa.Length > 68)
            limpa = limpa[..67] + "…";

        _logLinhas.Enqueue(limpa);
        while (_logLinhas.Count > MaxLogLinhas)
        {
            _logLinhas.Dequeue();
        }

        _combatLogLabel.Text = string.Join("\n", _logLinhas);
    }

    // ── Overlay de Rolagem de Dado D20 ────────────────────────────────────────

    public void ExibirRolagemDado(ResultadoRolagem rolagem)
    {
        _diceAnimCts?.Cancel();
        _diceAnimCts = new CancellationTokenSource();
        _ = AnimarRolagemDadoAsync(rolagem, _diceAnimCts.Token);
    }

    private async Task AnimarRolagemDadoAsync(ResultadoRolagem rolagem, CancellationToken ct)
    {
        _dicePanel.Visible = true;
        _diceTitleLabel.Text = rolagem.Rotulo.ToUpperInvariant();
        _diceFormulaLabel.Text = $"Rolando {rolagem.Quantidade}d{rolagem.Faces}...";
        _diceBadgeLabel.Visible = false;

        var rng = Random.Shared;
        int faces = Math.Max(4, rolagem.Faces);

        try
        {
            for (int i = 0; i < 6; i++)
            {
                ct.ThrowIfCancellationRequested();
                _diceNumberLabel.Text = rng.Next(1, faces + 1).ToString();
                _diceNumberLabel.Modulate = new Color(0.75f, 0.95f, 1.0f);
                await Task.Delay(45, ct);
            }

            ct.ThrowIfCancellationRequested();

            _diceNumberLabel.Text = rolagem.DadoEscolhido.ToString();
            _diceFormulaLabel.Text = rolagem.FormulaFormatada;

            if (rolagem.EhCritico)
            {
                _diceNumberLabel.Modulate = new Color(1.0f, 0.92f, 0.25f);
                _diceBadgeLabel.Text = "★ NATURAL 20 ★";
                _diceBadgeLabel.Modulate = new Color(1.0f, 0.88f, 0.2f);
                _diceBadgeLabel.Visible = true;
            }
            else if (rolagem.EhFumble)
            {
                _diceNumberLabel.Modulate = new Color(1.0f, 0.25f, 0.30f);
                _diceBadgeLabel.Text = "☠ FUMBLE ☠";
                _diceBadgeLabel.Modulate = new Color(1.0f, 0.3f, 0.35f);
                _diceBadgeLabel.Visible = true;
            }
            else
            {
                _diceNumberLabel.Modulate = new Color(0.25f, 0.95f, 1.0f);
                _diceBadgeLabel.Visible = false;
            }

            await Task.Delay(2100, ct);
            ct.ThrowIfCancellationRequested();
            _dicePanel.Visible = false;
        }
        catch (OperationCanceledException)
        {
            // Nova rolagem substituiu a animação atual
        }
    }

    // ── Cutscene / Intro Overlay (Vídeo .ogv ou Overlay Narrativo HD-2D) ──────

    public async Task MostrarCutsceneIntroAsync(string titulo, string dialogo, string? ogvPath, bool podePular)
    {
        _cutsceneTcs = new TaskCompletionSource<bool>();
        _cutsceneOverlay.Visible = true;
        _cutsceneTitleLabel.Text = titulo;
        _cutsceneDialogueLabel.Text = dialogo;
        _btnPularCutscene.Visible = podePular;
        _btnPularCutscene.Text = podePular ? "[PULAR / INICIAR COMBATE (ESPAÇO)]" : "Aguardando Host...";

        bool videoTocando = false;
        if (!string.IsNullOrWhiteSpace(ogvPath) && ResourceLoader.Exists(ogvPath))
        {
            var stream = ResourceLoader.Load<VideoStream>(ogvPath);
            if (stream != null)
            {
                _cutsceneVideo.Stream = stream;
                _cutsceneVideo.Visible = true;
                _cutsceneVideo.Play();
                videoTocando = true;
            }
        }

        if (!videoTocando)
        {
            _cutsceneVideo.Visible = false;
            var bgTex = PixelArtTextureFactory.LoadTexture("res://Assets/UI/Mapa_Oficina_Invertido.png");
            if (bgTex != null)
            {
                _cutsceneBackdrop.Texture = bgTex;
            }

            // Zoom cinematográfico leve no backdrop HD-2D
            _cutsceneBackdrop.Scale = Vector2.One;
            var tween = CreateTween();
            tween.TweenProperty(_cutsceneBackdrop, "scale", new Vector2(1.08f, 1.08f), 4.5f)
                 .SetTrans(Tween.TransitionType.Sine)
                 .SetEase(Tween.EaseType.InOut);
        }

        await _cutsceneTcs.Task;
    }

    private void FinalizarCutscene()
    {
        if (_cutsceneVideo.IsPlaying())
        {
            _cutsceneVideo.Stop();
        }
        _cutsceneOverlay.Visible = false;
        _cutsceneTcs?.TrySetResult(true);
        _cutsceneTcs = null;
    }

    // ── Gaveta de Inventário ──────────────────────────────────────────────────

    public void AlternarGavetaInventario()
    {
        _inventoryPanel.Visible = !_inventoryPanel.Visible;
        if (_inventoryPanel.Visible)
        {
            PopularGavetaInventario();
        }
    }

    private void PopularGavetaInventario()
    {
        foreach (Node child in _inventoryList.GetChildren())
        {
            child.QueueFree();
        }

        if (_heroiAtual == null || _heroiAtual.Inventario.Count == 0)
        {
            _inventoryTooltip.Text = "Inventário vazio.";
            return;
        }

        _inventoryTooltip.Text = "Passe o mouse para detalhes. Clique em uma Poção para usar.";

        // Agrupa itens idênticos para exibir quantidade limpa (ex: Poção de Vida x2)
        var grupos = _heroiAtual.Inventario
            .GroupBy(i => new { i.Base.Nome, i.Equipado })
            .ToList();

        foreach (var grupo in grupos)
        {
            var itemRef = grupo.First();
            int qtdTotal = grupo.Sum(x => x.Quantidade);
            string sufixoEquip = itemRef.Equipado ? " [EQ]" : "";
            string sufixoQtd = qtdTotal > 1 ? $" x{qtdTotal}" : "";
            string acaoHint = itemRef.Base.Tipo == TipoItem.Pocao ? " (USAR)" : "";

            var btn = new Button
            {
                Text = $"{itemRef.NomeExibicao}{sufixoQtd}{sufixoEquip}{acaoHint}",
                Alignment = HorizontalAlignment.Left,
                CustomMinimumSize = new Vector2(0, 22),
                ExpandIcon = true
            };
            btn.AddThemeFontSizeOverride("font_size", 9);

            var icon = PixelArtTextureFactory.LoadItemIcon(itemRef.Base);
            if (icon != null)
            {
                btn.Icon = icon;
            }

            btn.MouseEntered += () =>
            {
                string extra = !string.IsNullOrWhiteSpace(itemRef.Base.DadoDano)
                    ? $" | Dano: {itemRef.Base.DadoDano} ({itemRef.Base.TipoDanoArma})"
                    : "";
                _inventoryTooltip.Text = $"{itemRef.NomeExibicao}{sufixoQtd}{extra}\n{itemRef.Base.Descricao}";
            };

            btn.Pressed += () =>
            {
                if (itemRef.Base.Tipo == TipoItem.Pocao)
                {
                    _inventoryPanel.Visible = false;
                    OnUsarItemSolicitado?.Invoke(itemRef);
                }
                else if (itemRef.Base.Tipo == TipoItem.Arma && !itemRef.Equipado)
                {
                    _heroiAtual.EquiparItem(itemRef);
                    AdicionarLog($"⚔ {_heroiAtual.Nome} equipou {itemRef.NomeExibicao}.");
                    AtualizarParty(_partyAtual, _heroiAtual);
                }
            };

            _inventoryList.AddChild(btn);
        }
    }

    // ── Mapeamento e Estilo 32-bit Cyberpunk/Neon ─────────────────────────────

    private void MapearNos()
    {
        _partyNameLabel = GetNode<Label>("RootControl/PartyPanel/Margin/VBox/HeroNameLabel");
        _partyStatsLabel = GetNode<Label>("RootControl/PartyPanel/Margin/VBox/HeroStatsLabel");
        _hpBar = GetNode<ProgressBar>("RootControl/PartyPanel/Margin/VBox/HpRow/HpBar");
        _hpValueLabel = GetNode<Label>("RootControl/PartyPanel/Margin/VBox/HpRow/HpValueLabel");
        _xpBar = GetNode<ProgressBar>("RootControl/PartyPanel/Margin/VBox/XpRow/XpBar");
        _xpValueLabel = GetNode<Label>("RootControl/PartyPanel/Margin/VBox/XpRow/XpValueLabel");
        _synergyBadge = GetNode<Label>("RootControl/PartyPanel/Margin/VBox/SynergyBadge");

        _statusBannerLabel = GetNode<Label>("RootControl/StatusBanner/Margin/StatusLabel");

        _actionPanel = GetNode<PanelContainer>("RootControl/ActionPanel");
        _btnAlvo = GetNode<Button>("RootControl/ActionPanel/Margin/VBox/BtnAlvo");
        _btnAtacar = GetNode<Button>("RootControl/ActionPanel/Margin/VBox/Row1/BtnAtacar");
        _btnMagia = GetNode<Button>("RootControl/ActionPanel/Margin/VBox/Row1/BtnMagia");
        _btnInventario = GetNode<Button>("RootControl/ActionPanel/Margin/VBox/Row2/BtnInventario");
        _btnDefender = GetNode<Button>("RootControl/ActionPanel/Margin/VBox/Row2/BtnDefender");
        _btnFugir = GetNode<Button>("RootControl/ActionPanel/Margin/VBox/Row2/BtnFugir");

        _dicePanel = GetNode<PanelContainer>("RootControl/DiceOverlay");
        _diceIcon = GetNode<TextureRect>("RootControl/DiceOverlay/Margin/HBox/DiceIcon");
        _diceTitleLabel = GetNode<Label>("RootControl/DiceOverlay/Margin/HBox/VBox/DiceTitleLabel");
        _diceNumberLabel = GetNode<Label>("RootControl/DiceOverlay/Margin/HBox/VBox/DiceNumberLabel");
        _diceFormulaLabel = GetNode<Label>("RootControl/DiceOverlay/Margin/HBox/VBox/DiceFormulaLabel");
        _diceBadgeLabel = GetNode<Label>("RootControl/DiceOverlay/Margin/HBox/VBox/DiceBadgeLabel");

        _inventoryPanel = GetNode<PanelContainer>("RootControl/InventoryDrawer");
        _inventoryList = GetNode<VBoxContainer>("RootControl/InventoryDrawer/Margin/VBox/Scroll/ItemList");
        _inventoryTooltip = GetNode<Label>("RootControl/InventoryDrawer/Margin/VBox/TooltipLabel");
        _btnFecharInventario = GetNode<Button>("RootControl/InventoryDrawer/Margin/VBox/Header/BtnFecharInv");

        _combatLogLabel = GetNode<Label>("RootControl/LogPanel/Margin/LogLabel");

        _cutsceneOverlay = GetNode<Control>("RootControl/CutsceneOverlay");
        _cutsceneBackdrop = GetNode<TextureRect>("RootControl/CutsceneOverlay/Backdrop");
        _cutsceneVideo = GetNode<VideoStreamPlayer>("RootControl/CutsceneOverlay/VideoPlayer");
        _cutsceneTitleLabel = GetNode<Label>("RootControl/CutsceneOverlay/DialogueBox/Margin/VBox/TitleLabel");
        _cutsceneDialogueLabel = GetNode<Label>("RootControl/CutsceneOverlay/DialogueBox/Margin/VBox/BodyLabel");
        _btnPularCutscene = GetNode<Button>("RootControl/CutsceneOverlay/DialogueBox/Margin/VBox/BtnPularCutscene");
    }

    private void ConectarBotoes()
    {
        _btnAtacar.Pressed += () => OnAtacarSolicitado?.Invoke();
        _btnMagia.Pressed += () => OnMagiaSolicitada?.Invoke();
        _btnInventario.Pressed += AlternarGavetaInventario;
        _btnDefender.Pressed += () => OnDefenderSolicitado?.Invoke();
        _btnFugir.Pressed += () => OnFugirSolicitado?.Invoke();
        _btnAlvo.Pressed += () => OnTrocarAlvoSolicitado?.Invoke();
        _btnFecharInventario.Pressed += () => _inventoryPanel.Visible = false;
        _btnPularCutscene.Pressed += FinalizarCutscene;
        _cutsceneVideo.Finished += FinalizarCutscene;
    }

    private void AplicarEstiloRetroNeon()
    {
        var panelCyan = CriarStyleBoxNeon(new Color(0.05f, 0.04f, 0.11f, 0.88f), new Color(0.18f, 0.86f, 0.92f, 0.95f));
        var panelPurple = CriarStyleBoxNeon(new Color(0.07f, 0.03f, 0.14f, 0.92f), new Color(0.70f, 0.28f, 0.95f, 0.95f));

        GetNode<PanelContainer>("RootControl/PartyPanel").AddThemeStyleboxOverride("panel", panelCyan);
        GetNode<PanelContainer>("RootControl/StatusBanner").AddThemeStyleboxOverride("panel", panelPurple);
        _actionPanel.AddThemeStyleboxOverride("panel", panelCyan);
        _dicePanel.AddThemeStyleboxOverride("panel", panelPurple);
        _inventoryPanel.AddThemeStyleboxOverride("panel", panelPurple);
        GetNode<PanelContainer>("RootControl/LogPanel").AddThemeStyleboxOverride("panel", panelCyan);
        GetNode<PanelContainer>("RootControl/CutsceneOverlay/DialogueBox").AddThemeStyleboxOverride("panel", panelCyan);

        var hpFill = new StyleBoxFlat { BgColor = new Color(0.18f, 0.85f, 0.45f) };
        var xpFill = new StyleBoxFlat { BgColor = new Color(0.55f, 0.35f, 0.98f) };
        var barBg = new StyleBoxFlat { BgColor = new Color(0.12f, 0.10f, 0.18f) };

        _hpBar.AddThemeStyleboxOverride("fill", hpFill);
        _hpBar.AddThemeStyleboxOverride("background", barBg);
        _xpBar.AddThemeStyleboxOverride("fill", xpFill);
        _xpBar.AddThemeStyleboxOverride("background", barBg);
    }

    private static StyleBoxFlat CriarStyleBoxNeon(Color bg, Color border)
    {
        return new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 2,
            CornerRadiusTopRight = 2,
            CornerRadiusBottomLeft = 2,
            CornerRadiusBottomRight = 2
        };
    }

    private static int CalcularXpProximoNivel(int nivel) => nivel switch
    {
        1 => 180,
        2 => 540,
        3 => 1620,
        4 => 3900,
        _ => 8400
    };
}
