using Godot;
using HellcifeBit.Client3D.Core;

namespace HellcifeBit.Client3D.Player;

/// <summary>
/// Controlador de exploração livre 2.5D (estilo Sea of Stars) para heróis em CharacterBody3D + Sprite3D.
/// Suporta movimentação fluida em 8 direções (WASD / Setas), pulo leve, flip horizontal sincronizado
/// com sprite_fx.gdshader, destaque de turno (outline 1px) e animações de combate.
/// </summary>
public partial class HeroController25D : CharacterBody3D
{
    [ExportGroup("Movimentação 2.5D")]
    [Export]
    public float MoveSpeed { get; set; } = 4.5f;

    [Export]
    public float Acceleration { get; set; } = 28.0f;

    [Export]
    public float Friction { get; set; } = 24.0f;

    [Export]
    public float JumpVelocity { get; set; } = 4.8f;

    [Export]
    public float Gravity { get; set; } = 16.0f;

    [ExportGroup("Visual HD-2D")]
    [Export]
    public NodePath SpritePath { get; set; } = new("Sprite3D");

    [Export]
    public float WalkBobAmplitude { get; set; } = 0.045f;

    [Export]
    public float WalkBobFrequency { get; set; } = 12.0f;

    [ExportGroup("Câmera 2.5D")]
    [Export]
    public NodePath CameraFollowPath { get; set; } = new("../Camera3D");

    [Export]
    public Vector3 CameraOffset { get; set; } = new(0.0f, 5.2f, 7.4f);

    [Export]
    public float CameraSmoothSpeed { get; set; } = 6.0f;

    /// <summary>Trava a movimentação durante cutscenes, diálogos de NPC ou combate seamless.</summary>
    public bool MovimentoBloqueado { get; set; }

    /// <summary>Desativa o acompanhamento automático da câmera (usado durante combate seamless/cutscenes).</summary>
    public bool CameraFollowAtivo { get; set; } = true;

    public Sprite3D? SpriteNode => _sprite;

    private Sprite3D? _sprite;
    private ShaderMaterial? _spriteFxMaterial;
    private Label3D? _statusBadgeLabel;
    private Camera3D? _camera;
    private bool _usandoCameraRig;
    private float _spriteBaseY;
    private float _walkBobTimer;

    public override void _Ready()
    {
        _sprite = GetNodeOrNull<Sprite3D>(SpritePath);
        if (_sprite != null)
        {
            _spriteBaseY = _sprite.Position.Y;
            _sprite.Billboard = BaseMaterial3D.BillboardModeEnum.FixedY;
            _sprite.Shaded = true;
            _sprite.TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
            _sprite.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
        }

        if (!CameraFollowPath.IsEmpty)
        {
            _camera = GetNodeOrNull<Camera3D>(CameraFollowPath);
            _usandoCameraRig = _camera is CameraRig25D;
        }
    }

    public void ConfigurarSpriteFx(ShaderMaterial? material)
    {
        _spriteFxMaterial = material;
        if (_spriteFxMaterial != null && _sprite != null)
        {
            _spriteFxMaterial.SetShaderParameter("flip_h", _sprite.FlipH);
        }
    }

    public void DefinirDestaqueTurno(bool ativo, Color? corContorno = null)
    {
        if (_spriteFxMaterial == null) return;

        _spriteFxMaterial.SetShaderParameter("outline_enabled", ativo);
        if (corContorno.HasValue)
        {
            _spriteFxMaterial.SetShaderParameter("outline_color", corContorno.Value);
        }
    }

    public void DefinirDirecaoHorizontal(bool olharEsquerda)
    {
        if (_sprite != null)
        {
            _sprite.FlipH = olharEsquerda;
        }
        _spriteFxMaterial?.SetShaderParameter("flip_h", olharEsquerda);
    }

    public void RecalibrarAlturaSprite()
    {
        if (_sprite != null)
        {
            _spriteBaseY = _sprite.Position.Y;
        }
    }

    /// <summary>Exibe status negativos (ALUCINAÇÃO, SANGRAMENTO, LENTIDÃO DE ARGILA) acima do sprite 3D.</summary>
    public void AtualizarBadgeStatus(string statusTexto)
    {
        if (_statusBadgeLabel == null)
        {
            _statusBadgeLabel = new Label3D
            {
                Name = "StatusBadge3D",
                Position = new Vector3(0, 1.72f, 0),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                Shaded = false,
                FontSize = 22,
                PixelSize = 0.0068f,
                OutlineSize = 6,
                Modulate = new Color(1.0f, 0.42f, 0.85f),
                OutlineModulate = new Color(0.06f, 0.02f, 0.12f)
            };
            AddChild(_statusBadgeLabel);
        }

        _statusBadgeLabel.Text = statusTexto;
        _statusBadgeLabel.Visible = !string.IsNullOrWhiteSpace(statusTexto);
    }

    public async Task PlayLungeAsync(Vector3 targetWorldPos)
    {
        Vector3 origem = GlobalPosition;
        Vector3 dir = targetWorldPos - origem;
        dir.Y = 0;
        if (dir.LengthSquared() > 0.001f)
        {
            dir = dir.Normalized();
            DefinirDirecaoHorizontal(dir.X < 0);
        }

        Vector3 avanco = origem + dir * 1.45f;

        var tween = CreateTween();
        tween.TweenProperty(this, "global_position", avanco, 0.13f)
             .SetTrans(Tween.TransitionType.Quad)
             .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "global_position", origem, 0.17f)
             .SetTrans(Tween.TransitionType.Quad)
             .SetEase(Tween.EaseType.In);

        await ToSignal(tween, Tween.SignalName.Finished);
    }

    public void PlayHitFlash(Color flashColor)
    {
        if (_sprite == null) return;

        float baseX = _sprite.Position.X;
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
            tween.Parallel().TweenProperty(_sprite, "position:x", baseX - 0.12f, 0.05f);
            tween.TweenProperty(_sprite, "position:x", baseX + 0.12f, 0.05f);
            tween.TweenProperty(_sprite, "position:x", baseX, 0.05f);
        }
        else
        {
            tween.TweenProperty(_sprite, "modulate", flashColor, 0.06f);
            tween.Parallel().TweenProperty(_sprite, "position:x", baseX - 0.12f, 0.05f);
            tween.TweenProperty(_sprite, "position:x", baseX + 0.12f, 0.05f);
            tween.TweenProperty(_sprite, "position:x", baseX, 0.05f);
            tween.Parallel().TweenProperty(_sprite, "modulate", Colors.White, 0.15f);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector3 velocity = Velocity;

        // Gravidade
        if (!IsOnFloor())
        {
            velocity.Y -= Gravity * dt;
        }

        Vector2 inputDir = MovimentoBloqueado ? Vector2.Zero : LerInputMovimento();
        Vector3 moveDir = new Vector3(inputDir.X, 0.0f, inputDir.Y);

        if (moveDir.LengthSquared() > 0.0001f)
        {
            moveDir = moveDir.Normalized();
            velocity.X = Mathf.MoveToward(velocity.X, moveDir.X * MoveSpeed, Acceleration * dt);
            velocity.Z = Mathf.MoveToward(velocity.Z, moveDir.Z * MoveSpeed, Acceleration * dt);
        }
        else
        {
            velocity.X = Mathf.MoveToward(velocity.X, 0.0f, Friction * dt);
            velocity.Z = Mathf.MoveToward(velocity.Z, 0.0f, Friction * dt);
        }

        // Pulo leve (exploração em calçadas, rampas e obstáculos 2.5D)
        if (!MovimentoBloqueado && IsOnFloor() && InputPuloAcionado())
        {
            velocity.Y = JumpVelocity;
        }

        Velocity = velocity;
        MoveAndSlide();

        AtualizarSprite(moveDir, dt);
        AtualizarCamera(dt);
    }

    private static Vector2 LerInputMovimento()
    {
        if (InputMap.HasAction("move_left") && InputMap.HasAction("move_right") &&
            InputMap.HasAction("move_forward") && InputMap.HasAction("move_backward"))
        {
            return Input.GetVector("move_left", "move_right", "move_forward", "move_backward");
        }

        float x = (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right) ? 1.0f : 0.0f)
                - (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left) ? 1.0f : 0.0f);
        float z = (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down) ? 1.0f : 0.0f)
                - (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up) ? 1.0f : 0.0f);
        return new Vector2(x, z);
    }

    private static bool InputPuloAcionado()
    {
        if (InputMap.HasAction("jump"))
        {
            return Input.IsActionJustPressed("jump");
        }

        return Input.IsActionJustPressed("ui_accept");
    }

    private void AtualizarSprite(Vector3 moveDir, float dt)
    {
        if (_sprite == null) return;

        if (moveDir.X < -0.05f)
        {
            DefinirDirecaoHorizontal(true);
        }
        else if (moveDir.X > 0.05f)
        {
            DefinirDirecaoHorizontal(false);
        }

        bool andandoNoChao = IsOnFloor() && new Vector2(Velocity.X, Velocity.Z).Length() > 0.2f;
        if (andandoNoChao)
        {
            _walkBobTimer += dt * WalkBobFrequency;
            float bobOffset = Mathf.Abs(Mathf.Sin(_walkBobTimer)) * WalkBobAmplitude;
            _sprite.Position = new Vector3(_sprite.Position.X, _spriteBaseY + bobOffset, _sprite.Position.Z);
        }
        else
        {
            _walkBobTimer = 0.0f;
            float ySuave = Mathf.Lerp(_sprite.Position.Y, _spriteBaseY, Mathf.Clamp(dt * 14.0f, 0.0f, 1.0f));
            _sprite.Position = new Vector3(_sprite.Position.X, ySuave, _sprite.Position.Z);
        }
    }

    private void AtualizarCamera(float dt)
    {
        if (_camera == null || !CameraFollowAtivo || _usandoCameraRig) return;

        Vector3 destino = GlobalPosition + CameraOffset;
        _camera.GlobalPosition = _camera.GlobalPosition.Lerp(destino, Mathf.Clamp(dt * CameraSmoothSpeed, 0.0f, 1.0f));
    }
}
