using Godot;

namespace HellcifeBit.Client3D.Audio;

public enum SfxId
{
    UiMove,
    UiConfirm,
    UiCancel,
    InventoryToggle,
    PotionDrink,
    DiceRollTick,
    DiceNat20,
    DiceFumble,
    SwordSlash,
    HeavyImpact,
    FireSpellCast,
    HealChime,
    SonicPulse,
    TimedHitSuccess,
    TimedBlockSuccess,
    EnemyHit,
    EnemyDefeat
}

public enum MusicBiomeStyle
{
    UrbanChiptune,    // Ipsep & Ibura (125 BPM)
    CosmicAmbient,    // Lagoa do Araçá (85 BPM)
    MaracatuAfogados, // Afogados / Terreiro (110 BPM)
    ManguebeatCais,   // Cais José Estelita (132 BPM)
    FrevoMuseu,       // Museu do Nordeste / Frevo Invertido (156 BPM)
    SafeHubCalm       // Checkpoints Seguros (90 BPM)
}

public enum MusicGameState
{
    Menu,
    Exploration,
    Combat,
    Boss,
    SafeHub,
    Victory
}

/// <summary>
/// Sintetizador procedural 32-bit / Chiptune (ondas Quadrada, Triângulo, Dente de Serra e Ruído Branco):
/// - Alimenta AudioStreamGeneratorPlayback em tempo real para trilhas adaptativas (Ipsep, Ibura, Lagoa,
///   Maracatu de Afogados, Manguebeat do Cais, Frevo Invertido do Museu e Safe Hubs) + ambiência K7/chuva.
/// - Pré-gera os 17 efeitos sonoros 32-bit em AudioStreamWav (PCM16) para latência zero.
/// </summary>
public class RetroAudioSynthesizer
{
    public const int MixRate = 22050;

    private double _leadPhase;
    private double _bassPhase;
    private double _arpPhase;
    private double _sampleClock;
    private double _ambienceClock;
    private uint _noiseState = 0x5EED1234;

    private MusicBiomeStyle _style = MusicBiomeStyle.UrbanChiptune;
    private MusicGameState _state = MusicGameState.Menu;

    public void ConfigureTrack(MusicBiomeStyle style, MusicGameState state)
    {
        _style = style;
        _state = state;
    }

    // ── Streaming Procedural de Trilha Adaptativa (AudioStreamGenerator) ──────

    public void FillMusicBuffer(AudioStreamGeneratorPlayback playback)
    {
        int framesAvailable = playback.GetFramesAvailable();
        if (framesAvailable <= 0) return;

        float bpm = GetBpm(_style, _state);
        double stepDuration = 60.0 / bpm / 4.0; // Semicolcheia (16th note)
        bool intensityHigh = _state is MusicGameState.Combat or MusicGameState.Boss;
        bool isBoss = _state == MusicGameState.Boss;

        GetPatterns(_style, _state, out int[] leadNotes, out int[] bassNotes, out int[] arpNotes);

        for (int i = 0; i < framesAvailable; i++)
        {
            double t = _sampleClock / MixRate;
            _sampleClock += 1.0;

            int stepIdx = (int)(t / stepDuration);
            double stepLocal = (t % stepDuration) / stepDuration; // 0..1 dentro da nota

            int leadMidi = leadNotes[stepIdx % leadNotes.Length];
            int bassMidi = bassNotes[stepIdx % bassNotes.Length];
            int arpMidi = arpNotes[stepIdx % arpNotes.Length];

            float envLead = (float)Math.Exp(-stepLocal * (intensityHigh ? 4.2 : 2.6));
            float envBass = (float)Math.Exp(-stepLocal * 3.0);
            float envArp = (float)Math.Exp(-stepLocal * 6.0);

            float sample = 0.0f;

            // 1. Lead (Square / Sawtooth para Frevo e Boss)
            if (leadMidi > 0)
            {
                double freq = MidiToFreq(leadMidi);
                _leadPhase = (_leadPhase + freq / MixRate) % 1.0;
                float osc = (_style == MusicBiomeStyle.FrevoMuseu || isBoss)
                    ? Saw(_leadPhase)
                    : Square(_leadPhase, _style == MusicBiomeStyle.SafeHubCalm ? 0.5 : 0.25);
                sample += osc * envLead * 0.14f;
            }

            // 2. Bass (Triangle pulsante ou Sawtooth Manguebeat)
            if (bassMidi > 0)
            {
                double freq = MidiToFreq(bassMidi);
                _bassPhase = (_bassPhase + freq / MixRate) % 1.0;
                float osc = _style == MusicBiomeStyle.ManguebeatCais
                    ? Saw(_bassPhase) * 0.65f + Triangle(_bassPhase) * 0.35f
                    : Triangle(_bassPhase);
                sample += osc * envBass * 0.20f;
            }

            // 3. Arpejo / Acorde Cósmico
            if (arpMidi > 0)
            {
                double freq = MidiToFreq(arpMidi);
                _arpPhase = (_arpPhase + freq / MixRate) % 1.0;
                float osc = _style == MusicBiomeStyle.CosmicAmbient
                    ? Triangle(_arpPhase)
                    : Square(_arpPhase, 0.125);
                sample += osc * envArp * (_style == MusicBiomeStyle.CosmicAmbient ? 0.12f : 0.08f);
            }

            // 4. Percussão (Alfaia / Baque de Maracatu / Manguebeat / Marcha de Frevo)
            sample += SynthesizePercussion(stepIdx % 16, stepLocal, _style, intensityHigh);

            sample = Math.Clamp(sample, -0.85f, 0.85f);
            playback.PushFrame(new Vector2(sample, sample));
        }
    }

    public void FillAmbienceBuffer(AudioStreamGeneratorPlayback playback, int mapaIndex)
    {
        int frames = playback.GetFramesAvailable();
        if (frames <= 0) return;

        for (int i = 0; i < frames; i++)
        {
            double t = _ambienceClock / MixRate;
            _ambienceClock += 1.0;

            float n = NextNoise();
            float sample = mapaIndex switch
            {
                1 or 3 => n * 0.045f * (0.6f + 0.4f * (float)Math.Sin(t * 0.7)), // Chuva/água Afogados & Ibura
                2 => (float)Math.Sin(t * 2.0 * Math.PI * 58.0) * 0.03f + n * 0.025f, // Zumbido névoa Lagoa
                4 or 5 => n * 0.03f + (float)Math.Sin(t * 2.0 * Math.PI * 110.0) * 0.015f, // Estática K7 / porto
                _ => n * 0.022f // Noite urbana Ipsep
            };

            playback.PushFrame(new Vector2(sample, sample));
        }
    }

    private float SynthesizePercussion(int step16, double local, MusicBiomeStyle style, bool highIntensity)
    {
        if (style == MusicBiomeStyle.SafeHubCalm || style == MusicBiomeStyle.CosmicAmbient)
            return 0.0f;

        // Alfaia / Kick grave em baque sincopado (Maracatu e Manguebeat)
        bool kick = style switch
        {
            MusicBiomeStyle.MaracatuAfogados => step16 is 0 or 3 or 6 or 10 or 12,
            MusicBiomeStyle.ManguebeatCais   => step16 is 0 or 3 or 8 or 11 or 14,
            MusicBiomeStyle.FrevoMuseu       => step16 is 0 or 4 or 8 or 12 or 14,
            _                                => highIntensity ? step16 is 0 or 4 or 8 or 12 : step16 is 0 or 8
        };

        bool snare = style switch
        {
            MusicBiomeStyle.FrevoMuseu       => step16 is 2 or 6 or 10 or 15,
            MusicBiomeStyle.MaracatuAfogados => step16 is 4 or 14,
            _                                => highIntensity && (step16 is 4 or 12)
        };

        float p = 0.0f;
        if (kick && local < 0.45)
        {
            double pitchDrop = 115.0 * Math.Exp(-local * 14.0) + 42.0;
            float env = (float)Math.Exp(-local * 10.0);
            p += (float)Math.Sin(local * pitchDrop * 0.35) * env * 0.24f;
        }

        if (snare && local < 0.32)
        {
            float env = (float)Math.Exp(-local * 16.0);
            p += NextNoise() * env * 0.14f;
        }

        return p;
    }

    // ── Pré-geração dos 17 SFX 32-Bit em AudioStreamWav (PCM16) ───────────────

    public AudioStreamWav GenerateSfxWav(SfxId id)
    {
        float duration = id switch
        {
            SfxId.UiMove            => 0.06f,
            SfxId.UiConfirm         => 0.14f,
            SfxId.UiCancel          => 0.13f,
            SfxId.InventoryToggle   => 0.12f,
            SfxId.PotionDrink       => 0.36f,
            SfxId.DiceRollTick      => 0.045f,
            SfxId.DiceNat20         => 0.62f,
            SfxId.DiceFumble        => 0.55f,
            SfxId.SwordSlash        => 0.18f,
            SfxId.HeavyImpact       => 0.24f,
            SfxId.FireSpellCast     => 0.44f,
            SfxId.HealChime         => 0.48f,
            SfxId.SonicPulse        => 0.52f,
            SfxId.TimedHitSuccess   => 0.28f,
            SfxId.TimedBlockSuccess => 0.24f,
            SfxId.EnemyHit          => 0.16f,
            SfxId.EnemyDefeat       => 0.58f,
            _                       => 0.15f
        };

        int sampleCount = (int)(MixRate * duration);
        byte[] pcm = new byte[sampleCount * 2];
        double phase = 0.0;
        double phase2 = 0.0;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / MixRate;
            float norm = (float)i / Math.Max(1, sampleCount);
            float env = MathF.Pow(1.0f - norm, 1.35f);
            float s = 0.0f;

            switch (id)
            {
                case SfxId.UiMove:
                    phase += 680.0 / MixRate;
                    s = Square(phase % 1.0, 0.5) * env * 0.35f;
                    break;

                case SfxId.UiConfirm:
                    double fConf = norm < 0.45f ? 523.25 : 783.99;
                    phase += fConf / MixRate;
                    s = Square(phase % 1.0, 0.5) * env * 0.4f;
                    break;

                case SfxId.UiCancel:
                    double fCanc = norm < 0.45f ? 420.0 : 280.0;
                    phase += fCanc / MixRate;
                    s = Triangle(phase % 1.0) * env * 0.45f;
                    break;

                case SfxId.InventoryToggle:
                    double fInv = 360.0 + norm * 420.0;
                    phase += fInv / MixRate;
                    s = Square(phase % 1.0, 0.25) * env * 0.35f;
                    break;

                case SfxId.PotionDrink:
                    double fPot = 300.0 + Math.Sin(norm * 26.0) * 140.0 + norm * 320.0;
                    phase += fPot / MixRate;
                    s = Triangle(phase % 1.0) * env * 0.5f;
                    break;

                case SfxId.DiceRollTick:
                    phase += (900.0 + norm * 400.0) / MixRate;
                    s = (Square(phase % 1.0, 0.5) * 0.4f + NextNoise() * 0.3f) * env * 0.4f;
                    break;

                case SfxId.DiceNat20:
                {
                    // Fanfarra ascendente brilhante (C5 -> E5 -> G5 -> C6)
                    double[] notes = { 523.25, 659.25, 783.99, 1046.50 };
                    int idx = Math.Clamp((int)(norm * notes.Length), 0, notes.Length - 1);
                    phase += notes[idx] / MixRate;
                    phase2 += (notes[idx] * 0.5) / MixRate;
                    s = (Square(phase % 1.0, 0.25) * 0.55f + Triangle(phase2 % 1.0) * 0.35f) * env * 0.55f;
                    break;
                }

                case SfxId.DiceFumble:
                {
                    // Descida dissonante grave (trítono)
                    double[] notes = { 311.13, 277.18, 220.0, 155.56 };
                    int idx = Math.Clamp((int)(norm * notes.Length), 0, notes.Length - 1);
                    phase += notes[idx] / MixRate;
                    s = Saw(phase % 1.0) * env * 0.5f;
                    break;
                }

                case SfxId.SwordSlash:
                    phase += (750.0 - norm * 520.0) / MixRate;
                    s = (NextNoise() * 0.6f + Saw(phase % 1.0) * 0.35f) * env * 0.52f;
                    break;

                case SfxId.HeavyImpact:
                    phase += (170.0 * Math.Exp(-norm * 6.0) + 42.0) / MixRate;
                    s = (Triangle(phase % 1.0) * 0.65f + NextNoise() * 0.45f) * env * 0.7f;
                    break;

                case SfxId.FireSpellCast:
                    phase += (160.0 + Math.Sin(t * 45.0) * 60.0 + norm * 240.0) / MixRate;
                    s = (NextNoise() * 0.55f + Saw(phase % 1.0) * 0.45f) * env * 0.55f;
                    break;

                case SfxId.HealChime:
                {
                    double[] notes = { 587.33, 739.99, 880.0, 1174.66 };
                    int idx = Math.Clamp((int)(norm * notes.Length), 0, notes.Length - 1);
                    phase += notes[idx] / MixRate;
                    s = Triangle(phase % 1.0) * env * 0.55f;
                    break;
                }

                case SfxId.SonicPulse:
                    phase += (440.0 + Math.Sin(t * 36.0) * 240.0 - norm * 220.0) / MixRate;
                    phase2 += (110.0 + Math.Cos(t * 18.0) * 35.0) / MixRate;
                    s = (Saw(phase % 1.0) * 0.5f + Square(phase2 % 1.0, 0.25) * 0.35f + NextNoise() * 0.2f) * env * 0.58f;
                    break;

                case SfxId.TimedHitSuccess:
                {
                    // Cristalino agudo de acerto perfeito!
                    double f = norm < 0.38f ? 1046.50 : 1567.98;
                    phase += f / MixRate;
                    phase2 += (f * 1.5) / MixRate;
                    s = (Square(phase % 1.0, 0.25) * 0.55f + Triangle(phase2 % 1.0) * 0.45f) * env * 0.6f;
                    break;
                }

                case SfxId.TimedBlockSuccess:
                    phase += (1220.0 - norm * 320.0) / MixRate;
                    phase2 += (1840.0 - norm * 420.0) / MixRate;
                    s = (Square(phase % 1.0, 0.5) * 0.5f + Square(phase2 % 1.0, 0.25) * 0.35f + NextNoise() * 0.25f) * env * 0.58f;
                    break;

                case SfxId.EnemyHit:
                    phase += (260.0 - norm * 160.0) / MixRate;
                    s = (Square(phase % 1.0, 0.5) * 0.55f + NextNoise() * 0.45f) * env * 0.55f;
                    break;

                case SfxId.EnemyDefeat:
                    phase += (480.0 * Math.Exp(-norm * 3.8) + 55.0) / MixRate;
                    s = (Saw(phase % 1.0) * 0.55f + NextNoise() * 0.35f) * env * 0.55f;
                    break;
            }

            short pcmVal = (short)(Math.Clamp(s, -1.0f, 1.0f) * 32767.0f);
            pcm[i * 2] = (byte)(pcmVal & 0xFF);
            pcm[i * 2 + 1] = (byte)((pcmVal >> 8) & 0xFF);
        }

        return new AudioStreamWav
        {
            Data = pcm,
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = MixRate,
            Stereo = false
        };
    }

    // ── Padrões Musicais por Bioma (Recife HD-2D) ─────────────────────────────

    private static float GetBpm(MusicBiomeStyle style, MusicGameState state)
    {
        float baseBpm = style switch
        {
            MusicBiomeStyle.UrbanChiptune    => 125f,
            MusicBiomeStyle.CosmicAmbient    => 85f,
            MusicBiomeStyle.MaracatuAfogados => 110f,
            MusicBiomeStyle.ManguebeatCais   => 132f,
            MusicBiomeStyle.FrevoMuseu       => 156f,
            MusicBiomeStyle.SafeHubCalm      => 90f,
            _                                => 120f
        };

        return state switch
        {
            MusicGameState.Boss    => MathF.Min(172f, baseBpm + 16f),
            MusicGameState.Combat  => MathF.Min(164f, baseBpm + 10f),
            MusicGameState.SafeHub => 90f,
            MusicGameState.Victory => 136f,
            _                      => baseBpm
        };
    }

    private static void GetPatterns(MusicBiomeStyle style, MusicGameState state, out int[] lead, out int[] bass, out int[] arp)
    {
        if (state == MusicGameState.Victory)
        {
            lead = new[] { 72, 0, 76, 0, 79, 0, 84, 84, 79, 84, 88, 0, 84, 0, 0, 0 };
            bass = new[] { 48, 48, 52, 52, 55, 55, 60, 60 };
            arp  = new[] { 60, 64, 67, 72, 60, 64, 67, 72 };
            return;
        }

        if (state == MusicGameState.SafeHub || style == MusicBiomeStyle.SafeHubCalm)
        {
            lead = new[] { 72, 0, 74, 0, 76, 0, 79, 0, 76, 0, 74, 0, 72, 0, 67, 0 };
            bass = new[] { 48, 0, 0, 0, 53, 0, 0, 0, 55, 0, 0, 0, 48, 0, 0, 0 };
            arp  = new[] { 60, 64, 67, 71, 65, 69, 72, 76 };
            return;
        }

        switch (style)
        {
            case MusicBiomeStyle.CosmicAmbient: // Lagoa do Araçá (dissonante hipnótico)
                lead = new[] { 66, 0, 0, 0, 72, 0, 0, 65, 0, 0, 71, 0, 63, 0, 0, 0 };
                bass = new[] { 42, 0, 0, 0, 42, 0, 48, 0, 41, 0, 0, 0, 47, 0, 0, 0 };
                arp  = new[] { 54, 60, 65, 70, 54, 59, 64, 69 };
                break;

            case MusicBiomeStyle.MaracatuAfogados: // Afogados / Terreiro (baque grave)
                lead = new[] { 69, 0, 72, 69, 0, 74, 72, 0, 69, 67, 64, 0, 69, 0, 72, 0 };
                bass = new[] { 45, 0, 0, 45, 0, 0, 48, 0, 45, 0, 43, 0, 45, 0, 40, 0 };
                arp  = new[] { 57, 60, 64, 69, 57, 62, 64, 67 };
                break;

            case MusicBiomeStyle.ManguebeatCais: // Cais Estelita (groove sincopado)
                lead = new[] { 64, 67, 0, 70, 71, 0, 67, 64, 64, 0, 76, 74, 71, 0, 67, 0 };
                bass = new[] { 40, 40, 0, 43, 45, 0, 47, 45, 40, 0, 43, 45, 47, 0, 50, 47 };
                arp  = new[] { 52, 55, 59, 64, 52, 58, 59, 64 };
                break;

            case MusicBiomeStyle.FrevoMuseu: // Museu do Nordeste — Frevo Invertido 156 BPM!
                lead = new[] { 74, 77, 81, 80, 77, 74, 73, 74, 77, 81, 86, 85, 81, 79, 77, 76 };
                bass = new[] { 50, 0, 57, 0, 50, 53, 57, 55, 50, 0, 57, 0, 56, 55, 53, 52 };
                arp  = new[] { 62, 65, 69, 73, 62, 68, 70, 74 };
                break;

            default: // Ipsep & Ibura — Chiptune Urbano Tenso (A menor)
                lead = new[] { 69, 0, 72, 71, 69, 0, 64, 67, 69, 0, 76, 74, 72, 71, 69, 0 };
                bass = new[] { 45, 45, 52, 45, 48, 48, 55, 48, 41, 41, 48, 41, 40, 40, 47, 40 };
                arp  = new[] { 57, 60, 64, 69, 53, 57, 60, 65 };
                break;
        }
    }

    private static double MidiToFreq(int midi) => 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);
    private static float Square(double phase, double duty) => phase < duty ? 1.0f : -1.0f;
    private static float Saw(double phase) => (float)(2.0 * phase - 1.0);
    private static float Triangle(double phase) => (float)(1.0 - 4.0 * Math.Abs(Math.Round(phase - 0.25) - (phase - 0.25)));

    private float NextNoise()
    {
        _noiseState ^= _noiseState << 13;
        _noiseState ^= _noiseState >> 17;
        _noiseState ^= _noiseState << 5;
        return ((_noiseState & 0xFFFF) / 32768.0f) - 1.0f;
    }
}
