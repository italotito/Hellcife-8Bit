using Godot;
using HellcifeBit.Client3D.Audio;
using HellcifeBit.Client3D.Combat;

namespace HellcifeBit.Client3D.UI;

/// <summary>
/// Menu global de Configurações 32-bit (Autoload CanvasLayer, camada 50).
/// Acessível pelo botão [OPÇÕES] no Lobby ou pela tecla ESC (ui_cancel) durante exploração e combate.
/// Controla volumes (Master, Music, SFX), Mute, Fullscreen, Timed Hits e persiste em user://hellcife_settings.cfg.
/// </summary>
public partial class SettingsMenuUI : CanvasLayer
{
    public static SettingsMenuUI? Instance { get; private set; }

    private Control _root = null!;
    private HSlider _masterSlider = null!;
    private Label _masterValLabel = null!;
    private HSlider _musicSlider = null!;
    private Label _musicValLabel = null!;
    private HSlider _sfxSlider = null!;
    private Label _sfxValLabel = null!;
    private CheckBox _muteCheck = null!;
    private CheckBox _fullscreenCheck = null!;
    private CheckBox _timedHitsCheck = null!;
    private Button _btnVoltarLobby = null!;
    private Button _btnFechar = null!;

    private bool _carregandoUi;

    public bool EstaAberto => _root != null && _root.Visible;

    public override void _EnterTree()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }

    public override void _Ready()
    {
        _root = GetNode<Control>("RootControl");
        _masterSlider = GetNode<HSlider>("RootControl/Panel/Margin/VBox/MasterRow/Slider");
        _masterValLabel = GetNode<Label>("RootControl/Panel/Margin/VBox/MasterRow/Val");
        _musicSlider = GetNode<HSlider>("RootControl/Panel/Margin/VBox/MusicRow/Slider");
        _musicValLabel = GetNode<Label>("RootControl/Panel/Margin/VBox/MusicRow/Val");
        _sfxSlider = GetNode<HSlider>("RootControl/Panel/Margin/VBox/SfxRow/Slider");
        _sfxValLabel = GetNode<Label>("RootControl/Panel/Margin/VBox/SfxRow/Val");

        _muteCheck = GetNode<CheckBox>("RootControl/Panel/Margin/VBox/TogglesRow1/MuteCheck");
        _fullscreenCheck = GetNode<CheckBox>("RootControl/Panel/Margin/VBox/TogglesRow1/FullscreenCheck");
        _timedHitsCheck = GetNode<CheckBox>("RootControl/Panel/Margin/VBox/TimedHitsCheck");

        _btnVoltarLobby = GetNode<Button>("RootControl/Panel/Margin/VBox/Footer/BtnVoltarLobby");
        _btnFechar = GetNode<Button>("RootControl/Panel/Margin/VBox/Footer/BtnFechar");

        AplicarEstiloNeon();
        ConectarControles();
        _root.Visible = false;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            if (EstaAberto)
            {
                Fechar();
            }
            else
            {
                Abrir();
            }
            GetViewport().SetInputAsHandled();
        }
    }

    public void Abrir()
    {
        SincronizarValoresNaUi();
        bool noLobby = (GetTree().CurrentScene?.SceneFilePath ?? string.Empty).EndsWith("MainMenuLobby.tscn", StringComparison.OrdinalIgnoreCase);
        _btnVoltarLobby.Visible = !noLobby;
        _root.Visible = true;
        RetroSfxPlayer.Play(SfxId.UiConfirm);
    }

    public void Fechar()
    {
        if (!EstaAberto) return;
        AudioDirector3D.Instance?.SalvarConfiguracoes();
        _root.Visible = false;
        RetroSfxPlayer.Play(SfxId.UiCancel);
    }

    private void SincronizarValoresNaUi()
    {
        var audio = AudioDirector3D.Instance;
        if (audio == null) return;

        _carregandoUi = true;
        _masterSlider.Value = audio.MasterVolumeLinear * 100.0;
        _musicSlider.Value = audio.MusicVolumeLinear * 100.0;
        _sfxSlider.Value = audio.SfxVolumeLinear * 100.0;
        _muteCheck.ButtonPressed = audio.IsMuted;
        _fullscreenCheck.ButtonPressed = audio.FullscreenEnabled;
        _timedHitsCheck.ButtonPressed = audio.TimedHitsPreference;
        AtualizarLabelsPorcentagem();
        _carregandoUi = false;
    }

    private void ConectarControles()
    {
        _masterSlider.ValueChanged += val =>
        {
            if (_carregandoUi) return;
            AudioDirector3D.Instance?.SetMasterVolume((float)(val / 100.0));
            AtualizarLabelsPorcentagem();
        };

        _musicSlider.ValueChanged += val =>
        {
            if (_carregandoUi) return;
            AudioDirector3D.Instance?.SetMusicVolume((float)(val / 100.0));
            AtualizarLabelsPorcentagem();
        };

        _sfxSlider.ValueChanged += val =>
        {
            if (_carregandoUi) return;
            AudioDirector3D.Instance?.SetSfxVolume((float)(val / 100.0));
            AtualizarLabelsPorcentagem();
            RetroSfxPlayer.Play(SfxId.UiMove);
        };

        _muteCheck.Toggled += muted =>
        {
            if (_carregandoUi) return;
            AudioDirector3D.Instance?.SetMute(muted);
        };

        _fullscreenCheck.Toggled += full =>
        {
            if (_carregandoUi) return;
            AudioDirector3D.Instance?.SetFullscreen(full);
            RetroSfxPlayer.Play(SfxId.UiConfirm);
        };

        _timedHitsCheck.Toggled += enabled =>
        {
            if (_carregandoUi) return;
            if (AudioDirector3D.Instance != null)
            {
                AudioDirector3D.Instance.TimedHitsPreference = enabled;
            }

            // Atualiza qualquer TimedHitSystem ativo na cena atual
            var root = GetTree().CurrentScene;
            if (root != null)
            {
                PropagarTimedHits(root, enabled);
            }
            RetroSfxPlayer.Play(SfxId.UiConfirm);
        };

        _btnFechar.Pressed += Fechar;
        _btnVoltarLobby.Pressed += () =>
        {
            AudioDirector3D.Instance?.SalvarConfiguracoes();
            _root.Visible = false;
            RetroSfxPlayer.Play(SfxId.UiCancel);
            GetTree().ChangeSceneToFile("res://Scenes/UI/MainMenuLobby.tscn");
        };
    }

    private static void PropagarTimedHits(Node node, bool enabled)
    {
        if (node is TimedHitSystem th)
        {
            th.TimedHitsEnabled = enabled;
        }
        foreach (Node child in node.GetChildren())
        {
            PropagarTimedHits(child, enabled);
        }
    }

    private void AtualizarLabelsPorcentagem()
    {
        _masterValLabel.Text = $"{(int)_masterSlider.Value}%";
        _musicValLabel.Text = $"{(int)_musicSlider.Value}%";
        _sfxValLabel.Text = $"{(int)_sfxSlider.Value}%";
    }

    private void AplicarEstiloNeon()
    {
        GetNode<PanelContainer>("RootControl/Panel").AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.045f, 0.025f, 0.11f, 0.96f),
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
