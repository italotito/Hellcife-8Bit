using Godot;
using HellcifeBit.Client3D.Audio;

namespace HellcifeBit.Client3D.Combat;

public enum TimedHitMode
{
    OffensiveAttack,
    DefensiveBlock
}

/// <summary>
/// Sistema de Ações Cronometradas (Timed Hits — estilo Sea of Stars) acoplado ao combate D&amp;D 5e.
/// Abre uma janela diegética visual (anel pixelado fechando perto do alvo) de ~0.22s antes do impacto:
/// - Ofensivo: +2 de dano tático (+4 em Natural 20) sem punir caso o jogador erre o tempo.
/// - Defensivo: reduz o dano recebido em 2 pontos (mínimo 1, ou 0 se dano original &lt;= 2).
/// </summary>
public partial class TimedHitSystem : Node
{
    [Export]
    public bool TimedHitsEnabled { get; set; } = true;

    [Export]
    public float LeadInSeconds { get; set; } = 0.28f;

    [Export]
    public float HitWindowSeconds { get; set; } = 0.22f;

    private bool _janelaAtiva;
    private bool _emSweetSpot;
    private bool _travadoPorErroAntecipado;
    private bool _acertou;

    private ImageTexture? _ringTexture;
    private ImageTexture? _innerReticleTexture;

    public override void _Ready()
    {
        if (AudioDirector3D.Instance != null)
        {
            TimedHitsEnabled = AudioDirector3D.Instance.TimedHitsPreference;
        }
        _ringTexture = CriarTexturaAnelPixelado(32, raioExterno: 14, espessura: 2);
        _innerReticleTexture = CriarTexturaAnelPixelado(32, raioExterno: 9, espessura: 1);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!_janelaAtiva || _acertou || _travadoPorErroAntecipado) return;

        bool apertou = @event.IsActionPressed("ui_accept")
                    || @event.IsActionPressed("jump")
                    || (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left);

        if (!apertou) return;

        if (_emSweetSpot)
        {
            _acertou = true;
            GetViewport().SetInputAsHandled();
        }
        else
        {
            // Proteção anti-spam: apertar muito cedo trava a tentativa da janela atual
            _travadoPorErroAntecipado = true;
        }
    }

    /// <summary>
    /// Executa a janela diegética de Timed Hit perto do alvo 3D e retorna true se o jogador acertou o tempo.
    /// </summary>
    public async Task<bool> RunWindowAsync(Node parentForIndicator, Vector3 targetWorldPos, TimedHitMode mode)
    {
        if (!TimedHitsEnabled)
            return false;

        _janelaAtiva = true;
        _emSweetSpot = false;
        _travadoPorErroAntecipado = false;
        _acertou = false;

        Color corSweetSpot = mode == TimedHitMode.OffensiveAttack
            ? new Color(1.0f, 0.90f, 0.22f, 1.0f)   // Dourado/Ciano ofensivo
            : new Color(0.22f, 0.88f, 1.0f, 1.0f);  // Azul defensivo

        string rotulo = mode == TimedHitMode.OffensiveAttack
            ? "[ESPAÇO] TIMED HIT!"
            : "[ESPAÇO] BLOQUEAR!";

        var anchor = new Node3D { Name = "TimedHitIndicator" };
        parentForIndicator.AddChild(anchor);
        anchor.GlobalPosition = targetWorldPos + new Vector3(0.0f, 0.92f, 0.0f);

        var innerRing = new Sprite3D
        {
            Texture = _innerReticleTexture,
            PixelSize = 0.028f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Shaded = false,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Modulate = new Color(1f, 1f, 1f, 0.55f)
        };
        anchor.AddChild(innerRing);

        var outerRing = new Sprite3D
        {
            Texture = _ringTexture,
            PixelSize = 0.028f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Shaded = false,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Modulate = new Color(0.95f, 0.95f, 1.0f, 0.9f),
            Scale = Vector3.One * 2.25f
        };
        anchor.AddChild(outerRing);

        var prompt = new Label3D
        {
            Text = rotulo,
            Position = new Vector3(0.0f, 0.58f, 0.0f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Shaded = false,
            FontSize = 24,
            PixelSize = 0.0072f,
            OutlineSize = 6,
            Modulate = corSweetSpot,
            OutlineModulate = new Color(0.04f, 0.02f, 0.1f, 1.0f)
        };
        anchor.AddChild(prompt);

        float duracaoTotal = LeadInSeconds + HitWindowSeconds;
        var shrinkTween = anchor.CreateTween();
        shrinkTween.TweenProperty(outerRing, "scale", Vector3.One * 0.72f, duracaoTotal)
                   .SetTrans(Tween.TransitionType.Linear);

        try
        {
            // Fase 1: Lead-in (anel se aproximando)
            float elapsed = 0.0f;
            while (elapsed < LeadInSeconds)
            {
                if (_travadoPorErroAntecipado)
                {
                    outerRing.Modulate = new Color(0.45f, 0.45f, 0.52f, 0.5f);
                    prompt.Modulate = new Color(0.55f, 0.55f, 0.62f, 0.7f);
                }

                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                elapsed += (float)GetProcessDeltaTime();
            }

            // Fase 2: Sweet Spot (0.22s antes do impacto)
            _emSweetSpot = true;
            if (!_travadoPorErroAntecipado)
            {
                outerRing.Modulate = corSweetSpot;
                innerRing.Modulate = corSweetSpot;
            }

            float windowElapsed = 0.0f;
            while (windowElapsed < HitWindowSeconds && !_acertou)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                windowElapsed += (float)GetProcessDeltaTime();
            }

            if (_acertou)
            {
                // Brilho instantâneo + SFX cristalino/metálico confirmando o acerto cronometrado
                RetroSfxPlayer.Play(mode == TimedHitMode.OffensiveAttack ? SfxId.TimedHitSuccess : SfxId.TimedBlockSuccess);
                outerRing.Modulate = Colors.White;
                outerRing.Scale = Vector3.One * 1.45f;
                prompt.Text = mode == TimedHitMode.OffensiveAttack ? "★ PERFEITO! ★" : "★ BLOQUEADO! ★";
                await ToSignal(GetTree().CreateTimer(0.08f), SceneTreeTimer.SignalName.Timeout);
            }

            return _acertou;
        }
        finally
        {
            _janelaAtiva = false;
            _emSweetSpot = false;
            if (IsInstanceValid(anchor))
            {
                anchor.QueueFree();
            }
        }
    }

    /// <summary>Calcula o bônus tático ofensivo (+2 normal, +4 em Crítico Natural 20).</summary>
    public static int CalcularBonusDanoOfensivo(bool acertouTiming, bool ehCriticoNatural20)
    {
        if (!acertouTiming) return 0;
        return ehCriticoNatural20 ? 4 : 2;
    }

    /// <summary>
    /// Reduz dano recebido em 2 pontos no bloqueio cronometrado
    /// (mínimo 1 de dano, ou 0 se o dano original for &lt;= 2).
    /// </summary>
    public static int CalcularDanoAposBloqueio(int danoOriginal, bool bloqueou)
    {
        if (!bloqueou || danoOriginal <= 0) return danoOriginal;
        if (danoOriginal <= 2) return 0;
        return Math.Max(1, danoOriginal - 2);
    }

    private static ImageTexture CriarTexturaAnelPixelado(int size, int raioExterno, int espessura)
    {
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float centro = (size - 1) * 0.5f;
        float rMin = raioExterno - espessura;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - centro;
                float dy = y - centro;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                bool noAnel = dist <= raioExterno && dist >= rMin;
                img.SetPixel(x, y, noAnel ? Colors.White : new Color(0, 0, 0, 0));
            }
        }

        return ImageTexture.CreateFromImage(img);
    }
}
