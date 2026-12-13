using Godot;

namespace HellcifeBit.Client3D.VFX;

/// <summary>
/// Onda sonora cósmica roxo/ciano (VFX_SonicWave.tscn) usada pelo Caranguejo Cósmico Primordial
/// (Pulso de Microfonia Cósmica), Vampiro Valança e ataques sônicos de chefes.
/// </summary>
public partial class VfxSonicWave3D : Node3D
{
    private MeshInstance3D? _ringMesh;
    private GpuParticles3D? _particles;
    private OmniLight3D? _light;

    public override void _Ready()
    {
        _ringMesh = GetNodeOrNull<MeshInstance3D>("WaveRing");
        _particles = GetNodeOrNull<GpuParticles3D>("GPUParticles3D");
        _light = GetNodeOrNull<OmniLight3D>("OmniLight3D");

        if (_particles != null)
        {
            _particles.Restart();
            _particles.Emitting = true;
        }

        var tween = CreateTween();
        tween.SetParallel(true);

        if (_ringMesh != null)
        {
            _ringMesh.Scale = Vector3.One * 0.25f;
            tween.TweenProperty(_ringMesh, "scale", new Vector3(4.8f, 1.0f, 4.8f), 0.52f)
                 .SetTrans(Tween.TransitionType.Cubic)
                 .SetEase(Tween.EaseType.Out);
        }

        if (_light != null)
        {
            _light.LightEnergy = 5.5f;
            tween.TweenProperty(_light, "light_energy", 0.0f, 0.58f)
                 .SetTrans(Tween.TransitionType.Quad)
                 .SetEase(Tween.EaseType.Out);
        }

        GetTree().CreateTimer(0.9f).Timeout += QueueFree;
    }
}
