using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using Godot;
using HellcifeBit.Client3D.Core;

namespace HellcifeBit.Client3D.Network;

/// <summary>
/// Representação 2.5D de um aliado conectado via SignalR no cenário 3D.
/// Interpola suavemente a posição recebida em rede, exibe Apelido + Classe acima da cabeça
/// e suporta animações de lunge, flash de impacto e contorno 1px de turno ativo.
/// </summary>
public partial class RemoteHero3D : Node3D
{
    public string JogadorId { get; private set; } = string.Empty;
    public string Apelido { get; private set; } = string.Empty;
    public ClassePersonagem Classe { get; private set; } = ClassePersonagem.Guerreiro;
    public int Slot { get; private set; }
    public Personagem? PersonagemDados { get; private set; }

    private Sprite3D _sprite = null!;
    private ShaderMaterial? _spriteFxMaterial;
    private Label3D _nameLabel = null!;

    private Vector3 _targetPosition;
    private bool _andando;
    private bool _emCombatePosicionado;
    private float _spriteBaseY = 0.70f;
    private float _bobTimer;

    public void Configurar(JogadorOnline jogador, Vector3 posicaoInicial)
    {
        JogadorId = !string.IsNullOrEmpty(jogador.Apelido) ? jogador.Apelido : jogador.ConnectionId;
        Apelido = jogador.Apelido;
        Classe = jogador.ClasseSelecionada ?? jogador.Personagem?.Classe ?? ClassePersonagem.Guerreiro;
        Slot = jogador.Slot;
        PersonagemDados = jogador.Personagem;

        Name = $"RemoteHero_{Slot}_{Apelido}";
        GlobalPosition = posicaoInicial;
        _targetPosition = posicaoInicial;

        _sprite = new Sprite3D
        {
            Name = "Sprite3D",
            Position = new Vector3(0, 0.70f, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.On
        };
        AddChild(_sprite);

        string spritePath = PixelArtTextureFactory.GetHeroSpritePath(Classe);
        _spriteFxMaterial = PixelArtTextureFactory.ApplySpriteTexture(
            _sprite,
            spritePath,
            1.38f,
            new Color(0.35f, 0.85f, 1.0f),
            attachSpriteFxShader: true);
        _sprite.Position = new Vector3(0, 0.69f, 0);
        _spriteBaseY = _sprite.Position.Y;

        string hostBadge = jogador.IsHost ? " [HOST]" : "";
        _nameLabel = new Label3D
        {
            Name = "NameLabel",
            Text = $"{Apelido}{hostBadge}\n[{Classe}]",
            Position = new Vector3(0, 1.66f, 0),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Shaded = false,
            FontSize = 22,
            PixelSize = 0.0068f,
            OutlineSize = 6,
            Modulate = new Color(0.55f, 0.96f, 1.0f),
            OutlineModulate = new Color(0.05f, 0.02f, 0.1f)
        };
        AddChild(_nameLabel);
    }

    public void AtualizarAlvoRede(Vector3 novaPosicao, bool flipH, bool andando)
    {
        if (_emCombatePosicionado) return;
        _targetPosition = novaPosicao;
        _andando = andando;
        DefinirDirecaoHorizontal(flipH);
    }

    public void DefinirModoCombate(bool emCombate)
    {
        _emCombatePosicionado = emCombate;
        if (emCombate)
        {
            _andando = false;
            DefinirDirecaoHorizontal(false);
        }
    }

    public void DefinirDirecaoHorizontal(bool esquerda)
    {
        _sprite.FlipH = esquerda;
        _spriteFxMaterial?.SetShaderParameter("flip_h", esquerda);
    }

    public void DefinirDestaqueTurno(bool ativo)
    {
        if (_spriteFxMaterial == null) return;
        _spriteFxMaterial.SetShaderParameter("outline_enabled", ativo);
        _spriteFxMaterial.SetShaderParameter("outline_color", new Color(0.95f, 0.85f, 0.25f, 1.0f));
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

        Vector3 avanco = origem + dir * 1.35f;
        var tween = CreateTween();
        tween.TweenProperty(this, "global_position", avanco, 0.13f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "global_position", origem, 0.17f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    public void PlayHitFlash(Color flashColor)
    {
        if (_spriteFxMaterial == null) return;

        var tween = CreateTween();
        _spriteFxMaterial.SetShaderParameter("flash_color", flashColor);
        _spriteFxMaterial.SetShaderParameter("flash_amount", 1.0f);
        tween.TweenMethod(
            Callable.From<float>(v => _spriteFxMaterial.SetShaderParameter("flash_amount", v)),
            1.0f,
            0.0f,
            0.24f);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        if (!_emCombatePosicionado)
        {
            GlobalPosition = GlobalPosition.Lerp(_targetPosition, Mathf.Clamp(dt * 12.0f, 0.0f, 1.0f));
        }

        if (_andando && !_emCombatePosicionado)
        {
            _bobTimer += dt * 12.0f;
            float bob = Mathf.Abs(Mathf.Sin(_bobTimer)) * 0.045f;
            _sprite.Position = new Vector3(_sprite.Position.X, _spriteBaseY + bob, _sprite.Position.Z);
        }
        else
        {
            _bobTimer = 0.0f;
            float ySuave = Mathf.Lerp(_sprite.Position.Y, _spriteBaseY, Mathf.Clamp(dt * 12.0f, 0.0f, 1.0f));
            _sprite.Position = new Vector3(_sprite.Position.X, ySuave, _sprite.Position.Z);
        }
    }
}
