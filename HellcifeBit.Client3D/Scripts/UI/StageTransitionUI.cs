using DungeonVTT.Core.Models;
using Godot;
using HellcifeBit.Client3D.Audio;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Rendering;

namespace HellcifeBit.Client3D.UI;

/// <summary>
/// Tela dinâmica de Loading / Transição de Estágio e Cutscene (Autoload, Layer 40).
/// Sem nenhuma textura fixa: faz binding 100% dinâmico de Mapa + Estagio do HellcifeBit.Core:
/// - Arte de fundo exata via AssetResolver3D.ResolveMapTexture(estagio, mapa)
/// - Cabeçalho, Lore completo, Badge de tipo (Safe Hub / Labirinto RAC / Boss Fight)
/// - Lista com miniaturas reais de Ameaças (Monstros) e NPCs presentes
/// - Reprodução de VideoCutscene em tela cheia quando disponível + skip exclusivo do Host.
/// </summary>
public partial class StageTransitionUI : CanvasLayer
{
    public static StageTransitionUI? Instance { get; private set; }

    public event Action? CutscenePuladaLocal;

    private Control _root = null!;
    private TextureRect _backdrop = null!;
    private VideoStreamPlayer _videoPlayer = null!;
    private PanelContainer _mainPanel = null!;
    private Label _titleLabel = null!;
    private Label _badgeLabel = null!;
    private Label _loreLabel = null!;
    private VBoxContainer _threatsList = null!;
    private VBoxContainer _npcsList = null!;
    private Label _videoHintLabel = null!;
    private Button _btnContinue = null!;

    private TaskCompletionSource<bool>? _tcs;
    private bool _podePular = true;

    public bool EstaVisivel => _root != null && _root.Visible;

    public override void _EnterTree()
    {
        Instance = this;
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }

    public override void _Ready()
    {
        _root = GetNode<Control>("RootControl");
        _backdrop = GetNode<TextureRect>("RootControl/Backdrop");
        _videoPlayer = GetNode<VideoStreamPlayer>("RootControl/VideoPlayer");
        _mainPanel = GetNode<PanelContainer>("RootControl/MainPanel");
        _titleLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/HeaderRow/TitleLabel");
        _badgeLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/HeaderRow/BadgeLabel");
        _loreLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/LoreLabel");
        _threatsList = GetNode<VBoxContainer>("RootControl/MainPanel/Margin/VBox/InfoColumns/ThreatsBox/ThreatsList");
        _npcsList = GetNode<VBoxContainer>("RootControl/MainPanel/Margin/VBox/InfoColumns/NpcsBox/NpcsList");
        _videoHintLabel = GetNode<Label>("RootControl/MainPanel/Margin/VBox/FooterRow/VideoHintLabel");
        _btnContinue = GetNode<Button>("RootControl/MainPanel/Margin/VBox/FooterRow/BtnContinue");

        _backdrop.Texture = null; // Garantia explícita: zero textura hardcoded!
        _backdrop.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        _root.Visible = false;

        AplicarEstiloNeon();

        _btnContinue.Pressed += () =>
        {
            if (_podePular)
            {
                RetroSfxPlayer.Play(SfxId.UiConfirm);
                Fechar(dispararEventoLocal: true);
            }
        };

        _videoPlayer.Finished += () =>
        {
            _videoPlayer.Visible = false;
            _mainPanel.Modulate = Colors.White;
        };
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (EstaVisivel && _podePular && @event.IsActionPressed("ui_accept"))
        {
            RetroSfxPlayer.Play(SfxId.UiConfirm);
            Fechar(dispararEventoLocal: true);
            GetViewport().SetInputAsHandled();
        }
    }

    public Task ShowStageTransitionAsync(
        Mapa mapa,
        int mapaNumero,
        Estagio estagio,
        int estagioNumero,
        bool podePular = true)
    {
        _tcs?.TrySetResult(true);
        _tcs = new TaskCompletionSource<bool>();
        _podePular = podePular;

        // 1. Arte de fundo 100% dinâmica (nunca repete Oficina do Marquinhos!)
        _backdrop.Texture = AssetResolver3D.ResolveMapTexture(estagio, mapa);
        _backdrop.Scale = Vector2.One;
        var zoomTween = CreateTween();
        zoomTween.TweenProperty(_backdrop, "scale", new Vector2(1.06f, 1.06f), 5.0f)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.InOut);

        // 2. Cabeçalho, Lore e Badge de Condição Ambiental / Tipo
        _titleLabel.Text = $"Mapa {mapaNumero}: {mapa.Nome} — Área {estagioNumero}: {estagio.Nome}";
        _loreLabel.Text = string.IsNullOrWhiteSpace(estagio.Descricao) ? mapa.Descricao : estagio.Descricao;

        var tipo = CampaignStageDirector.ClassificarEstagio(estagio);
        bool ehBoss = estagio.Inimigos.Any(m => m.CR >= 3 || m.VidaMaxima >= 60)
                   || estagio.Nome.Contains("Chefe", StringComparison.OrdinalIgnoreCase)
                   || estagio.Nome.Contains("Santuário", StringComparison.OrdinalIgnoreCase)
                   || estagio.Nome.Contains("Comportas", StringComparison.OrdinalIgnoreCase)
                   || estagio.Nome.Contains("Concerto", StringComparison.OrdinalIgnoreCase);

        if (tipo == TipoEstagioCampanha.SafeHub)
        {
            _badgeLabel.Text = "⛺ CHECKPOINT SEGURO (SAFE HUB)";
            _badgeLabel.Modulate = new Color(0.32f, 1.0f, 0.62f);
        }
        else if (tipo == TipoEstagioCampanha.LabirintoExploracao)
        {
            _badgeLabel.Text = "🌀 LABIRINTO (TESTE DE RAC)";
            _badgeLabel.Modulate = new Color(0.76f, 0.42f, 1.0f);
        }
        else if (ehBoss)
        {
            _badgeLabel.Text = "☠ BOSS FIGHT";
            _badgeLabel.Modulate = new Color(1.0f, 0.28f, 0.42f);
        }
        else
        {
            _badgeLabel.Text = "⚔ COMBATE / EXPLORAÇÃO";
            _badgeLabel.Modulate = new Color(1.0f, 0.86f, 0.30f);
        }

        // 3. Ficha da Área: Ameaças (Monstros com miniaturas) e NPCs presentes
        PopularAmeacas(estagio);
        PopularNpcs(estagio);

        // 4. Suporte a VideoCutscene
        bool videoTocando = false;
        string videoPath = AssetResolver3D.ResolveCutsceneVideoPath(estagio.VideoCutscene);
        if (!string.IsNullOrWhiteSpace(videoPath) && ResourceLoader.Exists(videoPath))
        {
            var stream = ResourceLoader.Load<VideoStream>(videoPath);
            if (stream != null)
            {
                _videoPlayer.Stream = stream;
                _videoPlayer.Visible = true;
                _videoPlayer.Play();
                videoTocando = true;
            }
        }

        if (!videoTocando)
        {
            _videoPlayer.Visible = false;
            _videoHintLabel.Text = !string.IsNullOrWhiteSpace(estagio.VideoCutscene)
                ? $"🎬 Cena: {System.IO.Path.GetFileName(estagio.VideoCutscene)}"
                : $"🗺 Arte: {System.IO.Path.GetFileName(estagio.ImagemFundo)}";
        }
        else
        {
            _videoHintLabel.Text = $"🎬 Reproduzindo cutscene: {System.IO.Path.GetFileName(videoPath)}";
        }

        _btnContinue.Disabled = !podePular;
        _btnContinue.Text = podePular
            ? (videoTocando ? "[PULAR CUTSCENE (HOST / ESPAÇO)]" : "[ENTRAR NA ÁREA (HOST / ESPAÇO)]")
            : "Aguardando Host iniciar área...";

        _root.Visible = true;
        return _tcs.Task;
    }

    public void ForceCloseRemote()
    {
        if (EstaVisivel)
        {
            Fechar(dispararEventoLocal: false);
        }
    }

    private void Fechar(bool dispararEventoLocal)
    {
        _videoPlayer.Stop();
        _videoPlayer.Visible = false;
        _root.Visible = false;
        _tcs?.TrySetResult(true);

        if (dispararEventoLocal)
        {
            CutscenePuladaLocal?.Invoke();
        }
    }

    private void PopularAmeacas(Estagio estagio)
    {
        LimparContainer(_threatsList);

        if (estagio.Inimigos.Count == 0)
        {
            _threatsList.AddChild(new Label
            {
                Text = "Nenhuma ameaça hostil — zona segura para descanso e mercador.",
                Modulate = new Color(0.55f, 0.95f, 0.72f),
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            });
            return;
        }

        // Agrupa monstros idênticos para exibir "x2" limpo com miniatura real
        var grupos = estagio.Inimigos
            .GroupBy(m => m.Nome)
            .Take(5);

        foreach (var grupo in grupos)
        {
            var m = grupo.First();
            int qtd = grupo.Count();
            string mult = qtd > 1 ? $" x{qtd}" : string.Empty;

            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);

            var icon = new TextureRect
            {
                Texture = AssetResolver3D.ResolveMonsterTexture(m),
                CustomMinimumSize = new Vector2(26, 26),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest
            };
            row.AddChild(icon);

            var info = new Label
            {
                Text = $"{m.Nome}{mult}  [HP {m.VidaMaxima} | CA {m.ClasseArmadura} | CR {m.CR}]",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            info.AddThemeFontSizeOverride("font_size", 8);
            info.Modulate = m.CR >= 3 ? new Color(1.0f, 0.55f, 0.42f) : new Color(0.96f, 0.88f, 0.88f);
            row.AddChild(info);

            _threatsList.AddChild(row);
        }
    }

    private void PopularNpcs(Estagio estagio)
    {
        LimparContainer(_npcsList);

        if (estagio.Npcs.Count == 0)
        {
            _npcsList.AddChild(new Label
            {
                Text = "Nenhum aliado avistado nesta área.",
                Modulate = new Color(0.72f, 0.74f, 0.84f)
            });
            return;
        }

        foreach (var npc in estagio.Npcs.Take(5))
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);

            var portrait = new TextureRect
            {
                Texture = AssetResolver3D.ResolveNpcTexture(npc),
                CustomMinimumSize = new Vector2(24, 24),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest
            };
            row.AddChild(portrait);

            string papel = !string.IsNullOrWhiteSpace(npc.TituloOcupacao)
                ? npc.TituloOcupacao
                : npc.Descricao;
            if (papel.Length > 48) papel = papel[..45] + "...";

            var lbl = new Label
            {
                Text = $"{npc.Nome} — {papel}",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            lbl.AddThemeFontSizeOverride("font_size", 8);
            lbl.Modulate = new Color(0.78f, 0.96f, 0.86f);
            row.AddChild(lbl);

            _npcsList.AddChild(row);
        }
    }

    private static void LimparContainer(Node container)
    {
        foreach (Node child in container.GetChildren())
            child.QueueFree();
    }

    private void AplicarEstiloNeon()
    {
        _mainPanel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.035f, 0.02f, 0.085f, 0.82f),
            BorderColor = new Color(0.0f, 0.9608f, 0.8314f),
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 2,
            CornerRadiusTopRight = 2,
            CornerRadiusBottomLeft = 2,
            CornerRadiusBottomRight = 2
        });
    }
}
