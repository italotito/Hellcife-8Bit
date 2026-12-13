using Godot;

namespace HellcifeBit.Client3D.VFX;

/// <summary>
/// Projétil de magia flamejante 3D pixelado (VFX_FireSpell.tscn) com rastro de chamas,
/// OmniLight3D laranja iluminando o cenário em tempo real durante o trajeto e explosão no impacto.
/// </summary>
public partial class VfxFireProjectile3D : Node3D
{
    private GpuParticles3D? _trail;
    private GpuParticles3D? _burst;
    private OmniLight3D? _light;
    private MeshInstance3D? _coreQuad;

    public override void _Ready()
    {
        _trail = GetNodeOrNull<GpuParticles3D>("TrailParticles");
        _burst = GetNodeOrNull<GpuParticles3D>("BurstParticles");
        _light = GetNodeOrNull<OmniLight3D>("FireLight");
        _coreQuad = GetNodeOrNull<MeshInstance3D>("CoreSpark");
    }

    public async Task LaunchAsync(Vector3 from, Vector3 to, float flightDuration = 0.34f)
    {
        GlobalPosition = from;
        if (_trail != null) _trail.Emitting = true;
        if (_light != null) _light.LightEnergy = 3.2f;

        var moveTween = CreateTween();
        moveTween.TweenProperty(this, "global_position", to, flightDuration)
                 .SetTrans(Tween.TransitionType.Quad)
                 .SetEase(Tween.EaseType.In);

        await ToSignal(moveTween, Tween.SignalName.Finished);

        // Impacto: desliga núcleo/rastro, dispara explosão pixelada e pico de luz laranja
        if (_coreQuad != null) _coreQuad.Visible = false;
        if (_trail != null) _trail.Emitting = false;
        if (_burst != null)
        {
            _burst.Restart();
            _burst.Emitting = true;
        }

        if (_light != null)
        {
            _light.LightEnergy = 5.4f;
            var fade = CreateTween();
            fade.TweenProperty(_light, "light_energy", 0.0f, 0.42f)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
        }

        GetTree().CreateTimer(0.85f).Timeout += QueueFree;
    }
}
