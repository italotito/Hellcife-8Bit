using Godot;

namespace HellcifeBit.Client3D.Core;

/// <summary>
/// Controlador central de câmera HD-2D (estilo Sea of Stars):
/// - Seguimento suave do herói na exploração com deadzone para estabilidade pixel-perfect.
/// - Transição cinematográfica (Tween) para o enquadramento de combate seamless e retorno.
/// - Camera Shake via HOffset/VOffset (compatível com Tweens ativos).
/// - Hitstop momentâneo (Engine.TimeScale) seguro via try/finally.
/// </summary>
public partial class CameraRig25D : Camera3D
{
    public static CameraRig25D? Active { get; private set; }

    [ExportGroup("Seguimento na Exploração")]
    [Export]
    public NodePath FollowTargetPath { get; set; } = new("../Heroi");

    [Export]
    public Vector3 ExplorationOffset { get; set; } = new(0.0f, 5.2f, 7.4f);

    [Export]
    public float FollowSmoothSpeed { get; set; } = 6.2f;

    [Export]
    public float DeadzoneRadius { get; set; } = 0.65f;

    [Export]
    public Vector2 ClampX { get; set; } = new(-7.5f, 7.5f);

    [Export]
    public Vector2 ClampZ { get; set; } = new(-3.5f, 4.5f);

    private Node3D? _followTarget;
    private Vector3 _anchorFocus;
    private Vector3 _explorationRotationDeg;
    private float _explorationFov;
    private bool _followEnabled = true;

    private float _shakeIntensity;
    private float _shakeDuration;
    private float _shakeTimer;
    private bool _hitstopAtivo;

    public bool FollowEnabled
    {
        get => _followEnabled;
        set => _followEnabled = value;
    }

    public override void _EnterTree()
    {
        Active = this;
    }

    public override void _ExitTree()
    {
        if (Active == this) Active = null;
        if (Engine.TimeScale < 0.99) Engine.TimeScale = 1.0;
    }

    public override void _Ready()
    {
        _explorationRotationDeg = RotationDegrees;
        _explorationFov = Fov;

        if (!FollowTargetPath.IsEmpty)
        {
            _followTarget = GetNodeOrNull<Node3D>(FollowTargetPath);
        }

        if (_followTarget != null)
        {
            _anchorFocus = _followTarget.Position;
            Position = AplicarLimitesFoco(_anchorFocus) + ExplorationOffset;
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        // Seguimento com deadzone na exploração (espaço local do mapa — imune a offset do nó pai)
        if (_followEnabled && _followTarget != null)
        {
            Vector3 targetPos = _followTarget.Position;
            Vector2 deltaXZ = new(targetPos.X - _anchorFocus.X, targetPos.Z - _anchorFocus.Z);

            if (deltaXZ.Length() > DeadzoneRadius)
            {
                Vector2 excess = deltaXZ.Normalized() * (deltaXZ.Length() - DeadzoneRadius);
                _anchorFocus.X += excess.X;
                _anchorFocus.Z += excess.Y;
            }
            _anchorFocus.Y = targetPos.Y;

            Vector3 clampedFocus = AplicarLimitesFoco(_anchorFocus);
            Vector3 desiredPos = clampedFocus + ExplorationOffset;
            Position = Position.Lerp(desiredPos, Mathf.Clamp(dt * FollowSmoothSpeed, 0.0f, 1.0f));
        }

        // Camera Shake via HOffset / VOffset (não conflita com GlobalPosition/Tweens)
        if (_shakeTimer > 0.0f)
        {
            _shakeTimer -= dt;
            float t = Mathf.Clamp(_shakeTimer / MathF.Max(0.001f, _shakeDuration), 0.0f, 1.0f);
            float currentMag = _shakeIntensity * t;
            HOffset = (float)GD.RandRange(-currentMag, currentMag);
            VOffset = (float)GD.RandRange(-currentMag, currentMag);
        }
        else if (MathF.Abs(HOffset) > 0.0001f || MathF.Abs(VOffset) > 0.0001f)
        {
            HOffset = 0.0f;
            VOffset = 0.0f;
        }
    }

    /// <summary>Move suavemente a câmera para o enquadramento cinematográfico de combate.</summary>
    public async Task TransitionToCombatAsync(Vector3 combatPos, Vector3 combatRotDeg, float combatFov, float duration = 0.75f)
    {
        _followEnabled = false;

        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(this, "global_position", combatPos, duration)
             .SetTrans(Tween.TransitionType.Cubic)
             .SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(this, "rotation_degrees", combatRotDeg, duration)
             .SetTrans(Tween.TransitionType.Cubic)
             .SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(this, "fov", combatFov, duration)
             .SetTrans(Tween.TransitionType.Cubic)
             .SetEase(Tween.EaseType.InOut);

        await ToSignal(tween, Tween.SignalName.Finished);
    }

    /// <summary>Retorna suavemente a câmera ao acompanhamento de exploração do herói.</summary>
    public async Task TransitionToExplorationAsync(float duration = 0.7f)
    {
        Vector3 targetLocalPos = Position;
        if (_followTarget != null)
        {
            _anchorFocus = _followTarget.Position;
            targetLocalPos = AplicarLimitesFoco(_anchorFocus) + ExplorationOffset;
        }

        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(this, "position", targetLocalPos, duration)
             .SetTrans(Tween.TransitionType.Cubic)
             .SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(this, "rotation_degrees", _explorationRotationDeg, duration)
             .SetTrans(Tween.TransitionType.Cubic)
             .SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(this, "fov", _explorationFov, duration)
             .SetTrans(Tween.TransitionType.Cubic)
             .SetEase(Tween.EaseType.InOut);

        await ToSignal(tween, Tween.SignalName.Finished);
        _followEnabled = true;
    }

    /// <summary>Aciona Camera Shake curto (críticos, Timed Hits e dano sofrido).</summary>
    public void Shake(float intensity = 0.14f, float duration = 0.18f)
    {
        _shakeIntensity = MathF.Max(_shakeIntensity, intensity);
        _shakeDuration = MathF.Max(0.05f, duration);
        _shakeTimer = MathF.Max(_shakeTimer, duration);
    }

    /// <summary>Hitstop de impacto (~0.05s) usando timer real ignorando TimeScale.</summary>
    public async Task TriggerHitstopAsync(float durationSeconds = 0.05f)
    {
        if (_hitstopAtivo || durationSeconds <= 0.0f) return;

        _hitstopAtivo = true;
        try
        {
            Engine.TimeScale = 0.05;
            var timer = GetTree().CreateTimer(durationSeconds, processAlways: true, processInPhysics: false, ignoreTimeScale: true);
            await ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
        }
        finally
        {
            Engine.TimeScale = 1.0;
            _hitstopAtivo = false;
        }
    }

    private Vector3 AplicarLimitesFoco(Vector3 focus)
    {
        return new Vector3(
            Mathf.Clamp(focus.X, ClampX.X, ClampX.Y),
            focus.Y,
            Mathf.Clamp(focus.Z, ClampZ.X, ClampZ.Y));
    }
}
