using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;
using Godot;
using HellcifeBit.Client3D.Combat;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Network;
using HellcifeBit.Client3D.Player;

namespace HellcifeBit.Client3D.Maps;

/// <summary>
/// Controlador visual e atmosférico do Diorama 2.5D "Oficina do Marquinhos (Ipsep)".
/// Aplica texturas procedurais pixel-art (Nearest) nos blocos 3D, carrega sprites reais do herói e NPCs,
/// anima a lâmpada fluorescente piscante da borracharia e a luz verde-ácida dos monstros.
/// Também permite alternar a classe de teste (F1: Guerreiro ↔ Feiticeiro com Tomo Arcano) fora de combate.
/// </summary>
public partial class OficinaMarquinhosController : Node3D
{
    private OmniLight3D? _luzBorracharia;
    private OmniLight3D? _luzAcidaMonstros;
    private HeroController25D? _hero;
    private SeamlessCombatManager? _combatManager;

    private float _tempoAtmosfera;
    private float _flickerSeed = 1.0f;
    private int _classeDebugIndex;

    public override void _Ready()
    {
        _luzBorracharia = GetNodeOrNull<OmniLight3D>("Iluminacao/LuzBorracharia");
        _luzAcidaMonstros = GetNodeOrNull<OmniLight3D>("Iluminacao/LuzAcidaMonstros");
        _hero = GetNodeOrNull<HeroController25D>("Heroi");
        _combatManager = GetNodeOrNull<SeamlessCombatManager>("SeamlessCombatManager");

        AplicarMateriaisPixelArtNoDiorama();
        AplicarSpritesHeroiENpcs();

        // Adiciona horizonte panorâmico e micro-props HD-2D também na cena standalone da Oficina
        if (GetNodeOrNull<Node3D>("HorizonteRecife") == null)
        {
            var horScene = ResourceLoader.Load<PackedScene>("res://Scenes/Prefabs/Modular/Kit_MangueCosmico/Mod_HorizonteRecife.tscn");
            if (horScene != null)
            {
                var hor = horScene.Instantiate<Node3D>();
                hor.Name = "HorizonteRecife";
                AddChild(hor);
            }
        }
    }

    public override void _Process(double delta)
    {
        _tempoAtmosfera += (float)delta;

        // Lâmpada fluorescente fria da Borracharia piscando de forma orgânica
        if (_luzBorracharia != null)
        {
            float wave = Mathf.Sin(_tempoAtmosfera * 23.0f) * Mathf.Sin(_tempoAtmosfera * 7.3f);
            bool microFalha = wave > 0.86f;
            float baseEnergy = microFalha ? 0.65f : 2.35f + Mathf.Sin(_tempoAtmosfera * 4.5f) * 0.15f;
            _luzBorracharia.LightEnergy = Mathf.Lerp(_luzBorracharia.LightEnergy, baseEnergy, (float)delta * 20.0f);
        }

        // Pulso sutil verde-ácido ao redor dos monstros amaldiçoados
        if (_luzAcidaMonstros != null)
        {
            _flickerSeed = 1.85f + Mathf.Sin(_tempoAtmosfera * 2.8f) * 0.45f;
            _luzAcidaMonstros.LightEnergy = _flickerSeed;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Atalho F1 fora de combate para ciclar Guerreiro → Feiticeiro (Tomo +2) → Necromante (Teste)
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.F1)
        {
            if (_combatManager != null && _combatManager.EmCombate) return;

            _classeDebugIndex = (_classeDebugIndex + 1) % 3;
            Personagem novoHeroi = _classeDebugIndex switch
            {
                1 => CriarFeiticeiroComTomo("Feiticeiro do Ipsep"),
                2 => FichaService.CriarNecromanteBasico("Necromancer do Mangue"),
                _ => FichaService.CriarGuerreiroBasico("Sobrevivente do Ipsep")
            };

            NetworkSessionState.Instance?.SubstituirHeroiLocal(novoHeroi);
            AtualizarSpriteHeroi(novoHeroi.Classe);
            _combatManager?.AtualizarHeroiLocal(novoHeroi);
            GetViewport().SetInputAsHandled();
        }
    }

    private static Personagem CriarFeiticeiroComTomo(string nome)
    {
        var p = FichaService.CriarFeiticeiroBasico(nome);
        // Garante que o Tomo Arcano Nível 1 esteja equipado com o ícone oficial TomoArcano-nivel-1.png
        if (p.ArmaEquipada != null && p.ArmaEquipada.Base.Nome.Contains("Tomo", StringComparison.OrdinalIgnoreCase))
        {
            p.ArmaEquipada.Base.ImagemArquivo = "TomoArcano-nivel-1.png";
        }
        return p;
    }

    private void AplicarMateriaisPixelArtNoDiorama()
    {
        AplicarMaterial("Geometria/Asfalto/MeshInstance3D", PixelArtTextureFactory.CreateAsphaltMaterial(new Vector3(10, 7, 1)));
        AplicarMaterial("Geometria/Calcada/MeshInstance3D", PixelArtTextureFactory.CreateSidewalkMaterial(new Vector3(12, 2, 1)));

        // Fachada Borracharia Pé de Bombo (125)
        AplicarMaterial("Geometria/FachadaBorracharia/Parede", PixelArtTextureFactory.CreateBrickWallMaterial(new Color(0.58f, 0.24f, 0.20f), new Vector3(4, 2, 1)));
        AplicarMaterial("Geometria/FachadaBorracharia/Telhado", PixelArtTextureFactory.CreateTileRoofMaterial(new Vector3(5, 2, 1)));
        AplicarMaterial("Geometria/FachadaBorracharia/NeonBar", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.55f, 0.90f, 1.0f), 2.8f));

        // Fachada Disque Águas
        AplicarMaterial("Geometria/FachadaDisqueAguas/Parede", PixelArtTextureFactory.CreateBrickWallMaterial(new Color(0.18f, 0.36f, 0.56f), new Vector3(4, 2, 1)));
        AplicarMaterial("Geometria/FachadaDisqueAguas/Telhado", PixelArtTextureFactory.CreateTileRoofMaterial(new Vector3(5, 2, 1)));
        AplicarMaterial("Geometria/FachadaDisqueAguas/NeonBar", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.18f, 0.96f, 0.92f), 2.8f));

        // Props 3D com colisão
        var matPneu = PixelArtTextureFactory.CreateTireRubberMaterial();
        var matCone = PixelArtTextureFactory.CreateConeMaterial();
        var matLataoAzul = PixelArtTextureFactory.CreateMetalBarrelMaterial(new Color(0.15f, 0.42f, 0.68f));
        var matLataoVerde = PixelArtTextureFactory.CreateMetalBarrelMaterial(new Color(0.22f, 0.52f, 0.32f));
        var matCaixa = PixelArtTextureFactory.CreateWoodCrateMaterial();

        AplicarMaterialEmGrupo("Props/PilhaPneus_Esq", matPneu);
        AplicarMaterialEmGrupo("Props/PilhaPneus_Dir", matPneu);
        AplicarMaterialEmGrupo("Props/PilhaPneus_Sul", matPneu);

        AplicarMaterial("Props/Cone_1/MeshInstance3D", matCone);
        AplicarMaterial("Props/Cone_2/MeshInstance3D", matCone);
        AplicarMaterial("Props/Latao_1/MeshInstance3D", matLataoAzul);
        AplicarMaterial("Props/Latao_2/MeshInstance3D", matLataoVerde);
        AplicarMaterial("Props/Caixa_1/MeshInstance3D", matCaixa);
        AplicarMaterial("Props/Caixa_2/MeshInstance3D", matCaixa);

        // Shaders customizados 32-bit: poças d'água/óleo reflexivo e névoa do Mangue Invertido
        var matPoca = PixelArtTextureFactory.CreatePuddleWaterMaterial();
        if (matPoca != null)
        {
            AplicarMaterial("Atmosfera/Poca_Borracharia", matPoca);
            AplicarMaterial("Atmosfera/Poca_Central", matPoca);
            AplicarMaterial("Atmosfera/Poca_DisqueAguas", matPoca);
        }

        var matNevoaFundo = PixelArtTextureFactory.CreateMangueFogMaterial(0.46f);
        var matNevoaBorda = PixelArtTextureFactory.CreateMangueFogMaterial(0.34f);
        if (matNevoaFundo != null)
        {
            AplicarMaterial("Atmosfera/NevoaMangue_Fundo", matNevoaFundo);
        }
        if (matNevoaBorda != null)
        {
            AplicarMaterial("Atmosfera/NevoaMangue_BordaLeste", matNevoaBorda);
            AplicarMaterial("Atmosfera/NevoaMangue_BordaSul", matNevoaBorda);
        }
    }

    private void AplicarSpritesHeroiENpcs()
    {
        var classeInicial = NetworkSessionState.Instance?.HeroiLocal.Classe
                         ?? GameBootstrap.Instance?.HeroiLocal?.Classe
                         ?? ClassePersonagem.Guerreiro;
        AtualizarSpriteHeroi(classeInicial);

        var marquinhosSprite = GetNodeOrNull<Sprite3D>("NPCs/Marquinhos/Sprite3D");
        if (marquinhosSprite != null)
        {
            PixelArtTextureFactory.ApplySpriteTexture(marquinhosSprite, "res://Assets/Sprites/NPC/MarquinhosMecanico.png", 1.38f, new Color(0.9f, 0.65f, 0.3f));
            marquinhosSprite.Position = new Vector3(0, 0.69f, 0);
        }

        var magaoSprite = GetNodeOrNull<Sprite3D>("NPCs/Magao/Sprite3D");
        if (magaoSprite != null)
        {
            PixelArtTextureFactory.ApplySpriteTexture(magaoSprite, "res://Assets/Sprites/NPC/Magao.png", 1.36f, new Color(0.7f, 0.55f, 0.9f));
            magaoSprite.Position = new Vector3(0, 0.68f, 0);
        }
    }

    private void AtualizarSpriteHeroi(ClassePersonagem classe)
    {
        var heroSprite = _hero?.GetNodeOrNull<Sprite3D>("Sprite3D");
        if (heroSprite == null) return;

        string path = PixelArtTextureFactory.GetHeroSpritePath(classe);
        var spriteFxMat = PixelArtTextureFactory.ApplySpriteTexture(
            heroSprite,
            path,
            1.40f,
            new Color(0.2f, 0.88f, 0.92f),
            attachSpriteFxShader: true);

        heroSprite.Position = new Vector3(0, 0.70f, 0);
        _hero?.ConfigurarSpriteFx(spriteFxMat);
        _hero?.RecalibrarAlturaSprite();
    }

    private void AplicarMaterial(string nodePath, Material mat)
    {
        var mesh = GetNodeOrNull<MeshInstance3D>(nodePath);
        if (mesh != null)
        {
            mesh.MaterialOverride = mat;
        }
    }

    private void AplicarMaterialEmGrupo(string groupNodePath, Material mat)
    {
        var root = GetNodeOrNull<Node>(groupNodePath);
        if (root == null) return;

        foreach (Node child in root.GetChildren())
        {
            if (child is MeshInstance3D mesh)
            {
                mesh.MaterialOverride = mat;
            }
        }
    }
}
