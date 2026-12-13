using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using Godot;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Rendering;

namespace HellcifeBit.Client3D.Combat;

/// <summary>
/// Representação 2.5D de um Monstro do HellcifeBit.Core no cenário 3D.
/// Usa sprite_fx.gdshader (Y-Billboard, iluminação 3D, flash animado e outline 1px de alvo selecionado),
/// marcador de alvo, HP 3D e animações de lunge, hit flash e knockback de bloqueio.
/// </summary>
public partial class EnemyEntity3D : Node3D
{
    [Export]
    public string SpriteAssetPath { get; set; } = "res://Assets/img/sprites/Monstros/PneuAmaldicoado.png";

    [Export]
    public float TargetWorldHeight { get; set; } = 1.55f;

    [Export]
    public Color FallbackTint { get; set; } = new(0.16f, 0.72f, 0.78f);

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
            Sprite = new Sprite3D { Name = "Sprite3D", Position = Vector3.Zero };
            AddChild(Sprite);
        }

        var initialTex = Dados != null
            ? AssetResolver3D.ResolveMonsterTexture(Dados)
            : AssetResolver3D.ResolveByPathOrName(SpriteAssetPath, "monstros")
              ?? AssetResolver3D.ResolveMonsterTexture(null);

        _spriteFxMaterial = PixelArtTextureFactory.ApplyTextureDirect(
            Sprite,
            initialTex,
            TargetWorldHeight,
            attachSpriteFxShader: true,
            anchorFeet: true);

        _baseSpriteY = 0.0f;

        _hpLabel = GetNodeOrNull<Label3D>("HpLabel");
        if (_hpLabel == null)
        {
            _hpLabel = new Label3D
            {
                Name = "HpLabel",
                Position = new Vector3(0, TargetWorldHeight + 0.35f, 0),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 22,
                PixelSize = 0.0068f,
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
                Position = new Vector3(0, TargetWorldHeight + 0.74f, 0),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 24,
                PixelSize = 0.0072f,
                OutlineSize = 6,
                Modulate = new Color(0.2f, 1.0f, 0.9f),
                OutlineModulate = new Color(0.04f, 0.02f, 0.08f),
                NoDepthTest = true,
                Shaded = false,
                Visible = false
            };
            AddChild(_targetArrow);
        }

        AtualizarPosicaoRotulos();
        AtualizarVisualHp();
    }

    public static float CalcularAlturaAlvo(Monstro monstro)
    {
        string n = monstro.Nome.ToLowerInvariant();
        if (monstro.CR >= 6 || monstro.VidaMaxima >= 130
            || n.Contains("primordial") || n.Contains("hidro-colosso") || n.Contains("colosso") || n.Contains("vampiro valança"))
            return 3.05f;

        if (monstro.CR >= 4 || monstro.VidaMaxima >= 75
            || n.Contains("tentaculoso") || n.Contains("leviatã") || n.Contains("quimera"))
            return 2.65f;

        if (monstro.CR >= 3 || monstro.VidaMaxima >= 48
            || n.Contains("pirinho") || n.Contains("supervisor") || n.Contains("sapo-boi") || n.Contains("golem"))
            return 2.35f;

        if (n.Contains("muriçoca") || n.Contains("voador") || n.Contains("alado") || n.Contains("espectr"))
            return 1.62f;

        return 1.52f;
    }

    public void VincularMonstro(Monstro monstro)
    {
        Dados = monstro;
        _derrotadoAnimado = false;
        Visible = true;
        TargetWorldHeight = CalcularAlturaAlvo(monstro);

        if (Sprite != null)
        {
            var resolvedTex = AssetResolver3D.ResolveMonsterTexture(monstro);
            _spriteFxMaterial = PixelArtTextureFactory.ApplyTextureDirect(
                Sprite,
                resolvedTex,
                TargetWorldHeight,
                attachSpriteFxShader: true,
                anchorFeet: true);
            _baseSpriteY = 0.0f;

            Sprite.Modulate = Colors.White;
            Sprite.Scale = Vector3.One;
        }
        if (_spriteFxMaterial != null)
        {
            _spriteFxMaterial.SetShaderParameter("tint_color", Colors.White);
            _spriteFxMaterial.SetShaderParameter("flash_amount", 0.0f);
            _spriteFxMaterial.SetShaderParameter("outline_enabled", false);
        }
        AtualizarPosicaoRotulos();
        AtualizarVisualHp();
    }

    private void AtualizarPosicaoRotulos()
    {
        if (_hpLabel != null)
            _hpLabel.Position = new Vector3(0, TargetWorldHeight + 0.35f, 0);
        if (_targetArrow != null)
            _targetArrow.Position = new Vector3(0, TargetWorldHeight + 0.74f, 0);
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

        string condTexto = string.Join(" ", Dados.Condicoes
            .Where(c => c != CondicaoStatus.Normal)
            .Select(c => $"[{c.ToString().ToUpperInvariant()}]"));
        string linhaCond = string.IsNullOrEmpty(condTexto) ? string.Empty : $"\n{condTexto}";

        _hpLabel.Text = $"{Dados.Nome}\nHP {Dados.VidaAtual}/{Dados.VidaMaxima}  CA {Dados.ClasseArmadura}{linhaCond}";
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
            _targetArrow.Position = new Vector3(0, TargetWorldHeight + 0.74f + arrowBob, 0);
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
