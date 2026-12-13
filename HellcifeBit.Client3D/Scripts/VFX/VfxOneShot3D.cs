using Godot;

namespace HellcifeBit.Client3D.VFX;

/// <summary>
/// Controlador genérico para prefabs de partículas 3D pixeladas (GPUParticles3D + OmniLight3D reativa).
/// Dispara emissão one-shot, anima o pulso da luz dinâmica e faz QueueFree automaticamente.
/// </summary>
public partial class VfxOneShot3D : Node3D
{
    [Export]
    public float LifetimeSeconds { get; set; } = 1.1f;

    [Export]
    public float LightPeakEnergy { get; set; } = 3.2f;

    [Export]
    public float LightFadeDuration { get; set; } = 0.45f;

    private GpuParticles3D? _particles;
    private OmniLight3D? _light;

    public override void _Ready()
    {
        _particles = GetNodeOrNull<GpuParticles3D>("GPUParticles3D");
        _light = GetNodeOrNull<OmniLight3D>("OmniLight3D");

        if (_particles != null)
        {
            _particles.Restart();
            _particles.Emitting = true;
        }

        if (_light != null)
        {
            _light.LightEnergy = LightPeakEnergy;
            var lightTween = CreateTween();
            lightTween.TweenProperty(_light, "light_energy", 0.0f, LightFadeDuration)
                      .SetTrans(Tween.TransitionType.Quad)
                      .SetEase(Tween.EaseType.Out);
        }

        GetTree().CreateTimer(LifetimeSeconds).Timeout += QueueFree;
    }

    public void OverrideColor(Color tint)
    {
        _particles ??= GetNodeOrNull<GpuParticles3D>("GPUParticles3D");
        _light ??= GetNodeOrNull<OmniLight3D>("OmniLight3D");

        if (_particles?.DrawPass1 is PrimitiveMesh mesh && mesh.Material is StandardMaterial3D baseMat)
        {
            var dup = (StandardMaterial3D)baseMat.Duplicate();
            dup.AlbedoColor = tint;
            dup.Emission = tint;
            _particles.MaterialOverride = dup;
        }

        if (_light != null)
        {
            _light.LightColor = tint;
        }
    }
}
