using DungeonVTT.Core.Models;
using Godot;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Player;
using HellcifeBit.Client3D.Rendering;

namespace HellcifeBit.Client3D.Entities;

/// <summary>
/// Prefab reutilizável de NPC interativo em 2.5D (Area3D + Sprite3D + indicador "[E] Falar").
/// Alimentado diretamente pelos modelos Npc do DungeonVTT.Core.Models.
/// </summary>
public partial class NpcInteractable3D : Area3D
{
    public event Action<NpcInteractable3D>? InteracaoSolicitada;

    [Export]
    public string SpriteAssetPath { get; set; } = "res://Assets/Sprites/NPC/MarquinhosMecanico.png";

    [Export]
    public float TargetWorldHeight { get; set; } = 1.38f;

    [Export]
    public string NomePadrao { get; set; } = "Marquinhos Mecânico";

    public Npc? NpcDados { get; private set; }
    public bool EhSafeHub { get; set; }
    public string ResPathAtual { get; private set; } = string.Empty;

    private Sprite3D? _sprite;
    private Label3D? _nomeLabel;
    private Label3D? _promptLabel;
    private bool _jogadorProximo;
    private float _pulseTimer;

    public override void _Ready()
    {
        _sprite = GetNodeOrNull<Sprite3D>("Sprite3D");
        _nomeLabel = GetNodeOrNull<Label3D>("NomeLabel");
        _promptLabel = GetNodeOrNull<Label3D>("PromptLabel");

        if (_promptLabel != null)
        {
            _promptLabel.Visible = false;
        }

        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;

        AplicarVisual(SpriteAssetPath, NpcDados?.Nome ?? NomePadrao);
    }

    public void VincularNpc(Npc npc, bool ehSafeHub)
    {
        NpcDados = npc;
        EhSafeHub = ehSafeHub;

        string spriteRes = ResolverCaminhoSpriteNpc(npc.ImagemArquivo);
        SpriteAssetPath = spriteRes;
        AplicarVisual(spriteRes, npc.Nome);
    }

    public override void _Process(double delta)
    {
        if (_promptLabel != null && _jogadorProximo)
        {
            _pulseTimer += (float)delta * 5.0f;
            _promptLabel.Position = new Vector3(0, TargetWorldHeight + 0.56f + Mathf.Sin(_pulseTimer) * 0.05f, 0);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!_jogadorProximo) return;

        if (@event.IsActionPressed("interact"))
        {
            InteracaoSolicitada?.Invoke(this);
            GetViewport().SetInputAsHandled();
        }
    }

    private void OnBodyEntered(Node3D body)
    {
        if (body is not HeroController25D hero || hero.MovimentoBloqueado) return;
        _jogadorProximo = true;
        if (_promptLabel != null)
        {
            _promptLabel.Text = EhSafeHub ? "[E] Falar / Descansar / Loja" : "[E] Falar";
            _promptLabel.Visible = true;
        }
    }

    private void OnBodyExited(Node3D body)
    {
        if (body is not HeroController25D) return;
        _jogadorProximo = false;
        if (_promptLabel != null)
        {
            _promptLabel.Visible = false;
        }
    }

    private void AplicarVisual(string resPath, string nome)
    {
        ResPathAtual = resPath;
        if (_sprite != null)
        {
            var tex = NpcDados != null
                ? AssetResolver3D.ResolveNpcTexture(NpcDados)
                : AssetResolver3D.ResolveByPathOrName(resPath, "npc") ?? AssetResolver3D.ResolveNpcTexture(null);

            PixelArtTextureFactory.ApplyTextureDirect(_sprite, tex, TargetWorldHeight, attachSpriteFxShader: false, anchorFeet: true);
        }

        if (_nomeLabel != null)
        {
            _nomeLabel.Text = nome;
            _nomeLabel.Position = new Vector3(0, TargetWorldHeight + 0.32f, 0);
        }
    }

    public static string ResolverCaminhoSpriteNpc(string? imagemArquivo)
    {
        string file = System.IO.Path.GetFileName(imagemArquivo ?? string.Empty);
        if (!string.IsNullOrWhiteSpace(file))
        {
            string[] candidates =
            {
                $"res://Assets/img/sprites/NPC/{file}",
                $"res://Assets/Sprites/NPC/{file}"
            };
            foreach (var candidate in candidates)
            {
                if (ResourceLoader.Exists(candidate) || System.IO.File.Exists(ProjectSettings.GlobalizePath(candidate)))
                {
                    return candidate;
                }
            }
        }
        return "res://Assets/img/sprites/NPC/MarquinhosMecanico.png";
    }
}
