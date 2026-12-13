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
/// Controlador compartilhado pelos 6 mapas 2.5D da campanha (Ipsep, Ibura, Lagoa do Araçá,
/// Afogados, Cais José Estelita e Museu de Arte do Nordeste).
/// Configura sprite do herói (com sprite_fx.gdshader), aplica shader da névoa do mangue quando presente,
/// alterna landmarks visuais por estágio e permite atalho [F1] (Guerreiro -> Feiticeiro -> Necromante).
/// </summary>
public partial class CampaignMapBaseController : Node3D
{
    [Export]
    public int MapaIndexPadrao { get; set; } = 0;

    [Export]
    public int EstagioFixoIndex { get; set; } = -1;

    [Export]
    public bool UsarDresserGenerico { get; set; } = true;

    [Export]
    public float FogPlaneOpacity { get; set; } = 0.42f;

    private HeroController25D? _hero;
    private SeamlessCombatManager? _combatManager;
    private MapEnvironmentDresser? _dresser;
    private int _classeDebugIndex;

    public override void _Ready()
    {
        _hero = GetNodeOrNull<HeroController25D>("Heroi");
        _combatManager = GetNodeOrNull<SeamlessCombatManager>("SeamlessCombatManager");

        AplicarSpriteHeroiAtual();
        AplicarShadersAtmosfera();
        InicializarLevelDressing();
    }

    private void InicializarLevelDressing()
    {
        if (!UsarDresserGenerico || GetNodeOrNull<IpsepAreaBuilder>("IpsepArena") != null)
            return;

        _dresser = GetNodeOrNull<MapEnvironmentDresser>("EnvironmentDresser");
        if (_dresser == null)
        {
            _dresser = new MapEnvironmentDresser { Name = "EnvironmentDresser" };
            AddChild(_dresser);
        }
        _dresser.BuildForMap(MapaIndexPadrao);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.F1)
        {
            if (_combatManager != null && _combatManager.EmCombate) return;

            _classeDebugIndex = (_classeDebugIndex + 1) % 3;
            Personagem novoHeroi = _classeDebugIndex switch
            {
                1 => NetworkSessionState.CriarHeroiPorClasse(ClassePersonagem.Feiticeiro, "Feiticeiro do Recife"),
                2 => FichaService.CriarNecromanteBasico("Necromancer do Mangue"),
                _ => FichaService.CriarGuerreiroBasico("Sobrevivente do Ipsep")
            };

            NetworkSessionState.Instance?.SubstituirHeroiLocal(novoHeroi);
            AtualizarSpriteHeroi(novoHeroi.Classe);
            _combatManager?.AtualizarHeroiLocal(novoHeroi);
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Ativa/destaca landmarks temáticos específicos do estágio atual dentro do mapa.</summary>
    public void AtualizarLandmarksEstagio(int estagioIndex, bool ehSafeHub)
    {
        _dresser?.OnStageChanged(MapaIndexPadrao, estagioIndex, ehSafeHub);

        var landmarksRoot = GetNodeOrNull<Node3D>("StageLandmarks");
        if (landmarksRoot == null) return;

        foreach (Node child in landmarksRoot.GetChildren())
        {
            if (child is not Node3D group) continue;

            // Convenção: "SafeHubOnly" só aparece em Safe Hubs; "Stage_X" aparece no estágio X; "BossOnly" no último estágio
            if (group.Name == "SafeHubOnly")
            {
                group.Visible = ehSafeHub;
            }
            else if (group.Name.ToString().StartsWith("Stage_", StringComparison.OrdinalIgnoreCase))
            {
                string sufixo = group.Name.ToString()["Stage_".Length..];
                if (int.TryParse(sufixo, out int targetIdx))
                {
                    group.Visible = targetIdx == estagioIndex;
                }
            }
        }
    }

    public void AplicarSpriteHeroiAtual()
    {
        var classe = NetworkSessionState.Instance?.HeroiLocal.Classe
                  ?? GameBootstrap.Instance?.HeroiLocal?.Classe
                  ?? ClassePersonagem.Guerreiro;
        AtualizarSpriteHeroi(classe);
    }

    private void AtualizarSpriteHeroi(ClassePersonagem classe)
    {
        var heroSprite = _hero?.GetNodeOrNull<Sprite3D>("Sprite3D");
        if (heroSprite == null) return;

        string path = PixelArtTextureFactory.GetHeroSpritePath(classe);
        var fxMat = PixelArtTextureFactory.ApplySpriteTexture(
            heroSprite,
            path,
            1.40f,
            new Color(0.2f, 0.88f, 0.92f),
            attachSpriteFxShader: true);

        heroSprite.Position = new Vector3(0, 0.70f, 0);
        _hero?.ConfigurarSpriteFx(fxMat);
        _hero?.RecalibrarAlturaSprite();
    }

    private void AplicarShadersAtmosfera()
    {
        var atmosfera = GetNodeOrNull<Node3D>("Atmosfera");
        if (atmosfera == null) return;

        var fogMat = PixelArtTextureFactory.CreateMangueFogMaterial(FogPlaneOpacity);
        var puddleMat = PixelArtTextureFactory.CreatePuddleWaterMaterial();

        foreach (Node child in atmosfera.GetChildren())
        {
            if (child is not MeshInstance3D mesh) continue;
            string nome = mesh.Name.ToString();

            if (nome.Contains("Nevoa", StringComparison.OrdinalIgnoreCase) && fogMat != null)
            {
                mesh.MaterialOverride = fogMat;
            }
            else if (nome.Contains("Poca", StringComparison.OrdinalIgnoreCase) && puddleMat != null)
            {
                mesh.MaterialOverride = puddleMat;
            }
        }
    }
}
