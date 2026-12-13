using Godot;

namespace HellcifeBit.Client3D.Combat;

/// <summary>
/// Número de dano / cura / status flutuante em 3D (Label3D billboard) com animação via Tween.
/// </summary>
public partial class FloatingDamageText : Label3D
{
    public static void Spawn(
        Node parent,
        Vector3 worldPosition,
        string text,
        Color color,
        bool isCritical = false)
    {
        var label = new FloatingDamageText
        {
            Text = text,
            Modulate = color,
            OutlineModulate = new Color(0.05f, 0.02f, 0.10f, 1.0f),
            OutlineSize = 8,
            FontSize = isCritical ? 44 : 32,
            PixelSize = 0.0085f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Shaded = false
        };

        parent.AddChild(label);
        label.GlobalPosition = worldPosition + new Vector3(
            (float)GD.RandRange(-0.18, 0.18),
            0.0f,
            (float)GD.RandRange(-0.10, 0.10));

        label.Animar(isCritical);
    }

    private void Animar(bool isCritical)
    {
        Vector3 destino = GlobalPosition + new Vector3(0.0f, isCritical ? 1.45f : 1.15f, 0.0f);
        Scale = isCritical ? Vector3.One * 1.45f : Vector3.One * 0.85f;

        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(this, "global_position", destino, 0.95f)
             .SetTrans(Tween.TransitionType.Cubic)
             .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "scale", isCritical ? Vector3.One * 1.15f : Vector3.One, 0.22f)
             .SetTrans(Tween.TransitionType.Back)
             .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "modulate:a", 0.0f, 0.45f)
             .SetDelay(0.55f);
        tween.TweenProperty(this, "outline_modulate:a", 0.0f, 0.45f)
             .SetDelay(0.55f);

        tween.Chain().TweenCallback(Callable.From(QueueFree));
    }
}
