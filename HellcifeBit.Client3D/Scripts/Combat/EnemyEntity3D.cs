using DungeonVTT.Core.Models;
using Godot;
using HellcifeBit.Client3D.Core;

namespace HellcifeBit.Client3D.Combat;

/// <summary>
/// Representação 2.5D de um Monstro do HellcifeBit.Core no cenário 3D.
/// Usa sprite_fx.gdshader (Y-Billboard, iluminação 3D, flash animado e outline 1px de alvo selecionado),
/// marcador de alvo, HP 3D e animações de lunge, hit flash e knockback de bloqueio.
/// </summary>
public partial class EnemyEntity3D : Node3D
{
    [Export]
    public string SpriteAssetPath { get; set; } = "res://Assets/Sprites/Monstros/PneuAmaldicoado.png";

    [Export]
    public float TargetWorldHeight { get; set; } = 1.32f;

    [Export]
    public Color FallbackTint { get; set; } = new(0.85f, 0.25f, 0.45f);

    public Monstro? Dados { get; private set; }
    public Sprite3D? Sprite { get; private set; }

    private ShaderMaterial? _spriteFxMaterial;
    private Label3D? _hpLabel;
    private Label3D? _targetArrow;
    private float _baseSpriteY;
    private float _idleTime;
    private bool _selecionado;
    private bool _derrotadoAnimado;

    public override void _Ready()
    {
        Sprite = GetNodeOrNull<Sprite3D>("Sprite3D");
        if (Sprite == null)
        {
            Sprite = new Sprite3D { Name = "Sprite3D", Position = new Vector3(0, TargetWorldHeight * 0.5f, 0) };
            AddChild(Sprite);
        }

        _spriteFxMaterial = PixelArtTextureFactory.ApplySpriteTexture(
            Sprite,
            SpriteAssetPath,
            TargetWorldHeight,
            FallbackTint,
            attachSpriteFxShader: true);

        Sprite.Position = new Vector3(0, TargetWorldHeight * 0.5f, 0);
        _baseSpriteY = Sprite.Position.Y;

        _hpLabel = GetNodeOrNull<Label3D>("HpLabel");
        if (_hpLabel == null)
        {
            _hpLabel = new Label3D
            {
                Name = "HpLabel",
                Position = new Vector3(0, TargetWorldHeight + 0.22f, 0),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 24,
                PixelSize = 0.007f,
                OutlineSize = 6,
                Modulate = new Color(1.0f, 0.88f, 0.45f),
                OutlineModulate = new Color(0.05f, 0.02f, 0.1f),
                NoDepthTest = true,
                Shaded = false
            };
            AddChild(_hpLabel);
        }

        _targetArrow = GetNodeOrNull<Label3D>("TargetArrow");
        if (_targetArrow == null)
        {
            _targetArrow = new Label3D
            {
                Name = "TargetArrow",
                Text = "▼ ALVO ▼",
                Position = new Vector3(0, TargetWorldHeight + 0.50f, 0),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 26,
                PixelSize = 0.0075f,
                OutlineSize = 6,
                Modulate = new Color(0.2f, 1.0f, 0.9f),
                OutlineModulate = new Color(0.04f, 0.02f, 0.08f),
                NoDepthTest = true,
                Shaded = false,
                Visible = false
            };
            AddChild(_targetArrow);
        }

        AtualizarVisualHp();
    }

    public void VincularMonstro(Monstro monstro)
    {
        Dados = monstro;
        _derrotadoAnimado = false;
        Visible = true;

        if (Sprite != null)
        {
            string file = System.IO.Path.GetFileName(monstro.ImagemArquivo ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(file))
            {
                string dynamicPath = $"res://Assets/Sprites/Monstros/{file}";
                if (ResourceLoader.Exists(dynamicPath) || System.IO.File.Exists(ProjectSettings.GlobalizePath(dynamicPath)))
                {
                    SpriteAssetPath = dynamicPath;
                    _spriteFxMaterial = PixelArtTextureFactory.ApplySpriteTexture(
                        Sprite,
                        SpriteAssetPath,
                        TargetWorldHeight,
                        FallbackTint,
                        attachSpriteFxShader: true);
                    Sprite.Position = new Vector3(0, TargetWorldHeight * 0.5f, 0);
                    _baseSpriteY = Sprite.Position.Y;
                }
            }

            Sprite.Modulate = Colors.White;
            Sprite.Scale = Vector3.One;
        }
        if (_spriteFxMaterial != null)
        {
            _spriteFxMaterial.SetShaderParameter("tint_color", Colors.White);
            _spriteFxMaterial.SetShaderParameter("flash_amount", 0.0f);
            _spriteFxMaterial.SetShaderParameter("outline_enabled", false);
        }
        AtualizarVisualHp();
    }

    public void DefinirAlvoSelecionado(bool selecionado)
    {
        _selecionado = selecionado && (Dados?.EstaVivo ?? true);
        if (_targetArrow != null)
        {
            _targetArrow.Visible = _selecionado;
        }

        if (_spriteFxMaterial != null)
        {
            _spriteFxMaterial.SetShaderParameter("outline_enabled", _selecionado);
            _spriteFxMaterial.SetShaderParameter("outline_color", new Color(0.0f, 0.9608f, 0.8314f, 1.0f));
        }
    }

    public void AtualizarVisualHp()
    {
        if (_hpLabel == null) return;

        if (Dados == null)
        {
            _hpLabel.Text = Name;
            return;
        }

        if (!Dados.EstaVivo)
        {
            _hpLabel.Text = $"{Dados.Nome} [DERROTADO]";
            _hpLabel.Modulate = new Color(0.6f, 0.6f, 0.65f);
            DefinirAlvoSelecionado(false);
            if (!_derrotadoAnimado)
            {
                _derrotadoAnimado = true;
                AnimarDerrota();
            }
            return;
        }

        _hpLabel.Text = $"{Dados.Nome}\nHP {Dados.VidaAtual}/{Dados.VidaMaxima}  CA {Dados.ClasseArmadura}";
        float ratio = Dados.VidaMaxima > 0 ? (float)Dados.VidaAtual / Dados.VidaMaxima : 0f;
        _hpLabel.Modulate = ratio > 0.5f
            ? new Color(0.55f, 1.0f, 0.65f)
            : ratio > 0.25f
                ? new Color(1.0f, 0.82f, 0.32f)
                : new Color(1.0f, 0.35f, 0.35f);
    }

    public override void _Process(double delta)
    {
        if (Sprite == null || (Dados != null && !Dados.EstaVivo)) return;

        _idleTime += (float)delta;
        float bob = Mathf.Sin(_idleTime * 3.4f) * 0.035f;
        Sprite.Position = new Vector3(Sprite.Position.X, _baseSpriteY + bob, Sprite.Position.Z);

        if (_targetArrow != null && _selecionado)
        {
            float arrowBob = Mathf.Sin(_idleTime * 7.0f) * 0.07f;
            _targetArrow.Position = new Vector3(0, TargetWorldHeight + 0.52f + arrowBob, 0);
        }
    }

    public async Task PlayLungeAsync(Vector3 targetWorldPos)
    {
        Vector3 origem = GlobalPosition;
        Vector3 dir = targetWorldPos - origem;
        dir.Y = 0;
        if (dir.LengthSquared() > 0.001f) dir = dir.Normalized();

        Vector3 avanco = origem + dir * 1.35f;

        var tween = CreateTween();
        tween.TweenProperty(this, "global_position", avanco, 0.14f)
             .SetTrans(Tween.TransitionType.Quad)
             .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "global_position", origem, 0.18f)
             .SetTrans(Tween.TransitionType.Quad)
             .SetEase(Tween.EaseType.In);

        await ToSignal(tween, Tween.SignalName.Finished);
    }

    /// <summary>Empurrão leve quando o herói executa um Bloqueio Cronometrado (Timed Block).</summary>
    public void PlayKnockback(Vector3 awayFromPos)
    {
        Vector3 origem = GlobalPosition;
        Vector3 dir = origem - awayFromPos;
        dir.Y = 0;
        if (dir.LengthSquared() > 0.001f) dir = dir.Normalized();

        Vector3 recuo = origem + dir * 0.55f;
        var tween = CreateTween();
        tween.TweenProperty(this, "global_position", recuo, 0.10f)
             .SetTrans(Tween.TransitionType.Cubic)
             .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "global_position", origem, 0.22f)
             .SetTrans(Tween.TransitionType.Quad)
             .SetEase(Tween.EaseType.InOut);
    }

    public void PlayHitFlash(Color flashColor)
    {
        if (Sprite == null) return;

        Vector3 basePos = Sprite.Position;
        var tween = CreateTween();

        if (_spriteFxMaterial != null)
        {
            _spriteFxMaterial.SetShaderParameter("flash_color", flashColor);
            _spriteFxMaterial.SetShaderParameter("flash_amount", 1.0f);
            tween.TweenMethod(
                Callable.From<float>(v => _spriteFxMaterial.SetShaderParameter("flash_amount", v)),
                1.0f,
                0.0f,
                0.24f);
            tween.Parallel().TweenProperty(Sprite, "position:x", basePos.X + 0.14f, 0.05f);
            tween.TweenProperty(Sprite, "position:x", basePos.X - 0.14f, 0.05f);
            tween.TweenProperty(Sprite, "position:x", basePos.X, 0.05f);
        }
        else
        {
            tween.TweenProperty(Sprite, "modulate", flashColor, 0.06f);
            tween.Parallel().TweenProperty(Sprite, "position:x", basePos.X + 0.12f, 0.05f);
            tween.TweenProperty(Sprite, "position:x", basePos.X - 0.12f, 0.05f);
            tween.TweenProperty(Sprite, "position:x", basePos.X, 0.05f);
            tween.Parallel().TweenProperty(Sprite, "modulate", Colors.White, 0.14f);
        }
    }

    private void AnimarDerrota()
    {
        if (Sprite == null) return;

        var tween = CreateTween();
        tween.SetParallel(true);
        if (_spriteFxMaterial != null)
        {
            tween.TweenMethod(
                Callable.From<Color>(c => _spriteFxMaterial.SetShaderParameter("tint_color", c)),
                Colors.White,
                new Color(0.4f, 0.1f, 0.25f, 0.0f),
                0.55f);
        }
        else
        {
            tween.TweenProperty(Sprite, "modulate", new Color(0.4f, 0.1f, 0.25f, 0.0f), 0.55f);
        }

        tween.TweenProperty(Sprite, "scale", new Vector3(1.25f, 0.1f, 1.0f), 0.55f);
        tween.Chain().TweenCallback(Callable.From(() => Visible = false));
    }
}
