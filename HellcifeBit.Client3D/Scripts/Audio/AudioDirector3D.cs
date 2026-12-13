using Godot;

namespace HellcifeBit.Client3D.Audio;

/// <summary>
/// Autoload Singleton de Áudio Dinâmico do Hellcife 3D:
/// - Alterna suavemente (crossfade) entre temas por Bioma (Ipsep, Ibura, Lagoa, Afogados/Maracatu,
///   Cais/Manguebeat, Museu/Frevo Invertido) e Estado (Menu, Exploração, Combate, Boss, Safe Hub, Vitória).
/// - Prioriza arquivos reais (.ogg/.wav/.mp3) em Assets/Audio/{Music,SFX}/ com fallback procedural
///   100% funcional via RetroAudioSynthesizer (AudioStreamGenerator).
/// - Controla efeitos DSP em tempo real nos buses (LowPassFilter em Alucinação/Submerso e Reverb no Terreiro/Museu).
/// - Carrega e persiste configurações do jogador em user://hellcife_settings.cfg.
/// </summary>
public partial class AudioDirector3D : Node
{
    public static AudioDirector3D? Instance { get; private set; }

    public const string SettingsFilePath = "user://hellcife_settings.cfg";

    public float MasterVolumeLinear { get; private set; } = 0.85f;
    public float MusicVolumeLinear { get; private set; } = 0.72f;
    public float SfxVolumeLinear { get; private set; } = 0.85f;
    public bool IsMuted { get; private set; }
    public bool FullscreenEnabled { get; private set; }
    public bool TimedHitsPreference { get; set; } = true;

    private readonly RetroAudioSynthesizer _synth = new();
    private readonly Dictionary<SfxId, AudioStream> _sfxCache = new();
    private readonly List<AudioStreamPlayer> _sfxPool = new();

    private AudioStreamPlayer _musicProceduralPlayer = null!;
    private AudioStreamPlayer _musicFilePlayer = null!;
    private AudioStreamPlayer _ambiencePlayer = null!;

    private AudioStreamGeneratorPlayback? _musicPlayback;
    private AudioStreamGeneratorPlayback? _ambiencePlayback;

    private bool _usandoMusicaArquivo;
    private int _mapaAtualIndex;
    private MusicGameState _estadoAtual = MusicGameState.Menu;
    private int _sfxVoiceCursor;

    public override void _EnterTree()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always; // Continua tocando/processando mesmo se algum modal pausar
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }

    public override void _Ready()
    {
        ConfigurarPlayers();
        PreCarregarBancoSfx();
        CarregarConfiguracoesSalvas();
        SetBiomeAndState(0, MusicGameState.Menu);
    }

    public override void _Process(double delta)
    {
        if (!_usandoMusicaArquivo && _musicPlayback != null)
        {
            _synth.FillMusicBuffer(_musicPlayback);
        }

        if (_ambiencePlayback != null)
        {
            _synth.FillAmbienceBuffer(_ambiencePlayback, _mapaAtualIndex);
        }
    }

    // ── Controle de Trilha Adaptativa ─────────────────────────────────────────

    public void SetBiomeAndState(int mapaIndex, MusicGameState state, bool aplicarReverb = false, bool aplicarLowPass = false)
    {
        _mapaAtualIndex = mapaIndex;
        _estadoAtual = state;

        var estilo = ResolverEstiloBioma(mapaIndex, state);
        _synth.ConfigureTrack(estilo, state);

        SetReverbEnabled(aplicarReverb);
        SetHallucinationOrSubmergedFilter(aplicarLowPass);

        float fadeTime = state is MusicGameState.Combat or MusicGameState.Boss ? 0.4f : 0.85f;
        string? externalTrack = ProcurarMusicaExterna(mapaIndex, state);

        if (externalTrack != null)
        {
            var stream = ResourceLoader.Load<AudioStream>(externalTrack);
            if (stream != null)
            {
                _usandoMusicaArquivo = true;
                if (_musicFilePlayer.Stream != stream || !_musicFilePlayer.Playing)
                {
                    _musicFilePlayer.Stream = stream;
                    _musicFilePlayer.VolumeDb = -36.0f;
                    _musicFilePlayer.Play();
                }

                CrossfadePlayers(_musicFilePlayer, _musicProceduralPlayer, fadeTime);
                return;
            }
        }

        // Fallback procedural garantido via AudioStreamGenerator
        _usandoMusicaArquivo = false;
        if (!_musicProceduralPlayer.Playing)
        {
            _musicProceduralPlayer.Play();
            _musicPlayback = _musicProceduralPlayer.GetStreamPlayback() as AudioStreamGeneratorPlayback;
        }
        CrossfadePlayers(_musicProceduralPlayer, _musicFilePlayer, fadeTime);
    }

    public async void PlayVictoryFanfareAndResume(int mapaIndex, bool ehSafeHub)
    {
        SetBiomeAndState(mapaIndex, MusicGameState.Victory);
        await ToSignal(GetTree().CreateTimer(2.6f), SceneTreeTimer.SignalName.Timeout);
        SetBiomeAndState(mapaIndex, ehSafeHub ? MusicGameState.SafeHub : MusicGameState.Exploration, aplicarReverb: mapaIndex == 5 || (mapaIndex == 3 && ehSafeHub));
    }

    // ── Efeitos DSP Dinâmicos no Bus "Music" ──────────────────────────────────

    public void SetHallucinationOrSubmergedFilter(bool active)
    {
        int musicBus = AudioServer.GetBusIndex("Music");
        if (musicBus < 0 || AudioServer.GetBusEffectCount(musicBus) < 1) return;

        AudioServer.SetBusEffectEnabled(musicBus, 0, active);
        if (AudioServer.GetBusEffect(musicBus, 0) is AudioEffectLowPassFilter lpf)
        {
            lpf.CutoffHz = active ? 650.0f : 20000.0f;
        }
    }

    public void SetReverbEnabled(bool active)
    {
        int musicBus = AudioServer.GetBusIndex("Music");
        if (musicBus < 0 || AudioServer.GetBusEffectCount(musicBus) < 2) return;

        AudioServer.SetBusEffectEnabled(musicBus, 1, active);
    }

    // ── Reprodução de SFX 32-Bit ──────────────────────────────────────────────

    public void PlaySfx(SfxId id, float volumeDb = 0.0f)
    {
        if (!_sfxCache.TryGetValue(id, out var stream) || _sfxPool.Count == 0)
            return;

        var player = _sfxPool[_sfxVoiceCursor % _sfxPool.Count];
        _sfxVoiceCursor++;

        bool isUi = id is SfxId.UiMove or SfxId.UiConfirm or SfxId.UiCancel or SfxId.InventoryToggle;
        bool fixedPitch = id is SfxId.DiceNat20 or SfxId.DiceFumble or SfxId.TimedHitSuccess;

        player.Bus = isUi ? "UI" : "SFX";
        player.Stream = stream;
        player.VolumeDb = volumeDb;
        player.PitchScale = fixedPitch ? 1.0f : (float)GD.RandRange(0.95, 1.05);
        player.Play();
    }

    // ── Volumes, Mute, Fullscreen & Persistência (user://hellcife_settings.cfg) ──

    public void SetMasterVolume(float linear01)
    {
        MasterVolumeLinear = Mathf.Clamp(linear01, 0.0001f, 1.0f);
        AplicarVolumeBus("Master", MasterVolumeLinear);
    }

    public void SetMusicVolume(float linear01)
    {
        MusicVolumeLinear = Mathf.Clamp(linear01, 0.0001f, 1.0f);
        AplicarVolumeBus("Music", MusicVolumeLinear);
        AplicarVolumeBus("Ambience", MusicVolumeLinear * 0.75f);
    }

    public void SetSfxVolume(float linear01)
    {
        SfxVolumeLinear = Mathf.Clamp(linear01, 0.0001f, 1.0f);
        AplicarVolumeBus("SFX", SfxVolumeLinear);
        AplicarVolumeBus("UI", SfxVolumeLinear);
    }

    public void SetMute(bool muted)
    {
        IsMuted = muted;
        int master = AudioServer.GetBusIndex("Master");
        if (master >= 0) AudioServer.SetBusMute(master, muted);
    }

    public void SetFullscreen(bool fullscreen)
    {
        FullscreenEnabled = fullscreen;
        if (fullscreen)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        }
        else
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        }
    }

    public void SalvarConfiguracoes()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("audio", "master", MasterVolumeLinear);
        cfg.SetValue("audio", "music", MusicVolumeLinear);
        cfg.SetValue("audio", "sfx", SfxVolumeLinear);
        cfg.SetValue("audio", "mute", IsMuted);
        cfg.SetValue("video", "fullscreen", FullscreenEnabled);
        cfg.SetValue("gameplay", "timed_hits", TimedHitsPreference);
        cfg.Save(SettingsFilePath);
    }

    public void CarregarConfiguracoesSalvas()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(SettingsFilePath) == Error.Ok)
        {
            MasterVolumeLinear = (float)cfg.GetValue("audio", "master", 0.85f);
            MusicVolumeLinear = (float)cfg.GetValue("audio", "music", 0.72f);
            SfxVolumeLinear = (float)cfg.GetValue("audio", "sfx", 0.85f);
            IsMuted = (bool)cfg.GetValue("audio", "mute", false);
            FullscreenEnabled = (bool)cfg.GetValue("video", "fullscreen", false);
            TimedHitsPreference = (bool)cfg.GetValue("gameplay", "timed_hits", true);
        }

        SetMasterVolume(MasterVolumeLinear);
        SetMusicVolume(MusicVolumeLinear);
        SetSfxVolume(SfxVolumeLinear);
        SetMute(IsMuted);
        if (FullscreenEnabled) SetFullscreen(true);
    }

    // ── Setup Interno ─────────────────────────────────────────────────────────

    private void ConfigurarPlayers()
    {
        var musicGen = new AudioStreamGenerator
        {
            MixRate = RetroAudioSynthesizer.MixRate,
            BufferLength = 0.22f
        };

        _musicProceduralPlayer = new AudioStreamPlayer
        {
            Name = "MusicProceduralPlayer",
            Bus = "Music",
            Stream = musicGen,
            VolumeDb = -2.0f
        };
        AddChild(_musicProceduralPlayer);
        _musicProceduralPlayer.Play();
        _musicPlayback = _musicProceduralPlayer.GetStreamPlayback() as AudioStreamGeneratorPlayback;

        _musicFilePlayer = new AudioStreamPlayer
        {
            Name = "MusicFilePlayer",
            Bus = "Music",
            VolumeDb = -40.0f
        };
        AddChild(_musicFilePlayer);

        var ambGen = new AudioStreamGenerator
        {
            MixRate = RetroAudioSynthesizer.MixRate,
            BufferLength = 0.25f
        };

        _ambiencePlayer = new AudioStreamPlayer
        {
            Name = "AmbienceProceduralPlayer",
            Bus = "Ambience",
            Stream = ambGen,
            VolumeDb = -8.0f
        };
        AddChild(_ambiencePlayer);
        _ambiencePlayer.Play();
        _ambiencePlayback = _ambiencePlayer.GetStreamPlayback() as AudioStreamGeneratorPlayback;

        for (int i = 0; i < 8; i++)
        {
            var voice = new AudioStreamPlayer { Name = $"SfxVoice_{i}", Bus = "SFX" };
            AddChild(voice);
            _sfxPool.Add(voice);
        }
    }

    private void PreCarregarBancoSfx()
    {
        foreach (SfxId id in Enum.GetValues<SfxId>())
        {
            string? external = ProcurarSfxExterno(id);
            AudioStream? loaded = external != null ? ResourceLoader.Load<AudioStream>(external) : null;
            _sfxCache[id] = loaded ?? _synth.GenerateSfxWav(id);
        }
    }

    private void CrossfadePlayers(AudioStreamPlayer fadeIn, AudioStreamPlayer fadeOut, float duration)
    {
        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(fadeIn, "volume_db", -2.0f, duration);
        tween.TweenProperty(fadeOut, "volume_db", -42.0f, duration);
    }

    private static void AplicarVolumeBus(string busName, float linear01)
    {
        int idx = AudioServer.GetBusIndex(busName);
        if (idx < 0) return;

        float db = linear01 <= 0.001f ? -80.0f : Mathf.LinearToDb(linear01);
        AudioServer.SetBusVolumeDb(idx, db);
    }

    private static MusicBiomeStyle ResolverEstiloBioma(int mapaIndex, MusicGameState state)
    {
        if (state == MusicGameState.SafeHub) return MusicBiomeStyle.SafeHubCalm;

        return mapaIndex switch
        {
            0 or 1 => MusicBiomeStyle.UrbanChiptune,
            2      => MusicBiomeStyle.CosmicAmbient,
            3      => MusicBiomeStyle.MaracatuAfogados,
            4      => MusicBiomeStyle.ManguebeatCais,
            5      => MusicBiomeStyle.FrevoMuseu,
            _      => MusicBiomeStyle.UrbanChiptune
        };
    }

    private static string? ProcurarMusicaExterna(int mapaIndex, MusicGameState state)
    {
        string stateKey = state.ToString().ToLowerInvariant();
        string[] candidates =
        {
            $"res://Assets/Audio/Music/mapa{mapaIndex + 1}_{stateKey}.ogg",
            $"res://Assets/Audio/Music/mapa{mapaIndex + 1}_{stateKey}.wav",
            $"res://Assets/Audio/Music/mapa{mapaIndex + 1}_{stateKey}.mp3",
            $"res://Assets/Audio/Music/{stateKey}.ogg",
            $"res://Assets/Audio/Music/{stateKey}.wav"
        };

        foreach (var path in candidates)
        {
            if (ResourceLoader.Exists(path)) return path;
        }
        return null;
    }

    private static string? ProcurarSfxExterno(SfxId id)
    {
        string name = id.ToString();
        string[] exts = { "wav", "ogg", "mp3" };
        foreach (var ext in exts)
        {
            string path = $"res://Assets/Audio/SFX/{name}.{ext}";
            if (ResourceLoader.Exists(path)) return path;
        }
        return null;
    }
}
