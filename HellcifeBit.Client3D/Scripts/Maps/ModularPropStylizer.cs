using Godot;
using HellcifeBit.Client3D.Core;

namespace HellcifeBit.Client3D.Maps;

/// <summary>
/// Aplica materiais procedurais pixel-art (com Normal Maps) e animações leves
/// (velas tremeluzentes, sirenes piscando, vórtice rotativo, cabos neon e Toca-Fitas Cósmico)
/// nos 4 kits de prefabs modulares 2.5D de Hellcife 3D.
/// </summary>
public partial class ModularPropStylizer : Node3D
{
    [Export]
    public string StylePreset { get; set; } = "Asfalto";

    [Export]
    public Color AccentColor { get; set; } = new(0.0f, 0.96f, 0.83f, 1.0f);

    [Export]
    public string CustomSignText { get; set; } = string.Empty;

    [Export]
    public bool AnimateEffect { get; set; }

    private OmniLight3D? _animatedLight;
    private Node3D? _spinTargetA;
    private Node3D? _spinTargetB;
    private float _animTime;
    private float _baseEnergy = 2.0f;

    public override void _Ready()
    {
        AplicarEstiloPreset();

        if (!string.IsNullOrWhiteSpace(CustomSignText))
        {
            var sign = GetNodeOrNull<Label3D>("SignLabel");
            if (sign != null) sign.Text = CustomSignText;
        }

        _animatedLight = GetNodeOrNull<OmniLight3D>("AnimatedLight");
        if (_animatedLight != null)
        {
            _baseEnergy = _animatedLight.LightEnergy;
        }

        _spinTargetA = GetNodeOrNull<Node3D>("SpinA");
        _spinTargetB = GetNodeOrNull<Node3D>("SpinB");
    }

    public override void _Process(double delta)
    {
        if (!AnimateEffect) return;

        float dt = (float)delta;
        _animTime += dt;

        switch (StylePreset)
        {
            case "Vela":
                if (_animatedLight != null)
                {
                    _animatedLight.LightEnergy = _baseEnergy + Mathf.Sin(_animTime * 11.0f) * 0.35f + Mathf.Sin(_animTime * 23.0f) * 0.15f;
                }
                break;

            case "Comporta":
                if (_animatedLight != null)
                {
                    bool flash = Mathf.Sin(_animTime * 7.5f) > 0.0f;
                    _animatedLight.LightEnergy = flash ? _baseEnergy : 0.25f;
                }
                break;

            case "Vortex":
                if (_spinTargetA != null)
                {
                    _spinTargetA.RotateZ(dt * 0.35f);
                }
                break;

            case "TocaFitas":
                _spinTargetA?.RotateZ(-dt * 2.4f);
                _spinTargetB?.RotateZ(-dt * 2.4f);
                if (_animatedLight != null)
                {
                    _animatedLight.LightEnergy = _baseEnergy + Mathf.Sin(_animTime * 4.0f) * 0.6f;
                }
                break;

            case "Poste":
                if (_animatedLight != null)
                {
                    float w = Mathf.Sin(_animTime * 19.0f) * Mathf.Sin(_animTime * 5.7f);
                    _animatedLight.LightEnergy = w > 0.88f ? _baseEnergy * 0.35f : _baseEnergy;
                }
                break;
        }
    }

    private void AplicarEstiloPreset()
    {
        switch (StylePreset)
        {
            case "Asfalto":
                SetMat("Mesh", PixelArtTextureFactory.CreateAsphaltMaterial(new Vector3(4, 4, 1)));
                break;
            case "Calcada":
                SetMat("Mesh", PixelArtTextureFactory.CreateSidewalkMaterial(new Vector3(4, 1.5f, 1)));
                break;
            case "Rampa":
                SetMat("Mesh", PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.24f, 0.25f, 0.32f), new Vector3(3, 2, 1)));
                SetMat("Stripe", PixelArtTextureFactory.CreateEmissiveNeonMaterial(AccentColor, 1.8f));
                break;
            case "CasaLadeira":
                SetMat("Parede", PixelArtTextureFactory.CreateBrickWallMaterial(AccentColor, new Vector3(3, 2, 1)));
                SetMat("Telhado", PixelArtTextureFactory.CreateZincRoofMaterial());
                SetMat("Janela1", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.78f, 0.32f), 2.2f));
                SetMat("Janela2", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.78f, 0.32f), 2.2f));
                break;
            case "Poste":
                SetMat("PosteMesh", PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.45f, 0.46f, 0.50f)));
                SetMat("LampMesh", PixelArtTextureFactory.CreateEmissiveNeonMaterial(AccentColor, 3.0f));
                SetMat("CaboMesh", PixelArtTextureFactory.CreateTireRubberMaterial());
                break;
            case "Veiculo":
                SetMat("Chassi", PixelArtTextureFactory.CreateCorrugatedContainerMaterial(AccentColor));
                SetMat("Vidro", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.12f, 0.35f, 0.45f), 0.7f));
                SetMat("Farol1", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.88f, 0.45f), 2.4f));
                SetMat("Farol2", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.88f, 0.45f), 2.4f));
                break;
            case "RaizMangue":
                SetMat("Tronco1", PixelArtTextureFactory.CreateMangroveBarkMaterial());
                SetMat("Tronco2", PixelArtTextureFactory.CreateMangroveBarkMaterial());
                SetMat("Cogumelo1", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.0f, 0.96f, 0.83f), 2.6f));
                SetMat("Cogumelo2", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.65f, 0.22f, 0.98f), 2.6f));
                break;
            case "DeckLagoa":
                SetMat("Tablado", PixelArtTextureFactory.CreateLagoonDeckWoodMaterial(new Vector3(4, 3, 1)));
                SetMat("Corrimao1", PixelArtTextureFactory.CreateWoodCrateMaterial());
                SetMat("Corrimao2", PixelArtTextureFactory.CreateWoodCrateMaterial());
                SetMat("Lanterna", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.72f, 0.24f), 2.8f));
                break;
            case "LodoNeon":
                var puddleMat = PixelArtTextureFactory.CreatePuddleWaterMaterial();
                if (puddleMat != null)
                {
                    puddleMat.SetShaderParameter("sheen_cyan", AccentColor);
                    puddleMat.SetShaderParameter("puddle_opacity", 0.92f);
                    SetMat("Mesh", puddleMat);
                }
                else
                {
                    SetMat("Mesh", PixelArtTextureFactory.CreateToxicSludgeMaterial(AccentColor));
                }
                break;
            case "CaboNeon":
                SetMat("Mesh", PixelArtTextureFactory.CreateEmissiveNeonMaterial(AccentColor, 3.2f));
                break;
            case "Vortex":
                var fogMat = PixelArtTextureFactory.CreateMangueFogMaterial(0.75f);
                if (fogMat != null) SetMat("SpinA/Mesh", fogMat);
                SetMat("CoreRing", PixelArtTextureFactory.CreateEmissiveNeonMaterial(AccentColor, 2.8f));
                break;
            case "ArcoMercado":
                SetMat("PilarEsq", PixelArtTextureFactory.CreateBrickWallMaterial(new Color(0.55f, 0.25f, 0.19f), new Vector3(2, 2, 1)));
                SetMat("PilarDir", PixelArtTextureFactory.CreateBrickWallMaterial(new Color(0.55f, 0.25f, 0.19f), new Vector3(2, 2, 1)));
                SetMat("Topo", PixelArtTextureFactory.CreateBrickWallMaterial(new Color(0.58f, 0.27f, 0.20f), new Vector3(4, 1, 1)));
                SetMat("NeonBar", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.15f, 0.55f), 3.0f));
                break;
            case "BancaFlutuante":
                SetMat("Mesa", PixelArtTextureFactory.CreateWoodCrateMaterial());
                SetMat("Caixote", PixelArtTextureFactory.CreateWoodCrateMaterial());
                SetMat("Toldo", PixelArtTextureFactory.CreateCorrugatedContainerMaterial(AccentColor));
                break;
            case "Container":
                SetMat("Mesh", PixelArtTextureFactory.CreateCorrugatedContainerMaterial(AccentColor));
                break;
            case "TrilhoTrem":
                SetMat("Trilho1", PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.45f, 0.46f, 0.5f)));
                SetMat("Trilho2", PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.45f, 0.46f, 0.5f)));
                SetMat("Dormente1", PixelArtTextureFactory.CreateWoodCrateMaterial());
                SetMat("Dormente2", PixelArtTextureFactory.CreateWoodCrateMaterial());
                SetMat("Dormente3", PixelArtTextureFactory.CreateWoodCrateMaterial());
                break;
            case "Guindaste":
                SetMat("Torre", PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.72f, 0.54f, 0.14f)));
                SetMat("Braco", PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.78f, 0.58f, 0.16f)));
                SetMat("LuzTopo", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.22f, 0.18f), 3.2f));
                break;
            case "Comporta":
                SetMat("Porta", PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.28f, 0.30f, 0.34f)));
                SetMat("Sirene", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.18f, 0.12f), 3.4f));
                break;
            case "Atabaque":
                SetMat("Corpo", PixelArtTextureFactory.CreateWoodCrateMaterial());
                SetMat("Couro", PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.85f, 0.78f, 0.65f)));
                break;
            case "Vela":
                SetMat("Cera", PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.95f, 0.92f, 0.85f)));
                SetMat("Chama", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.72f, 0.18f), 3.5f));
                break;
            case "PisoFrevo":
                SetMat("Mesh", PixelArtTextureFactory.CreateWaxedFrevoFloorMaterial(new Vector3(10, 7, 1)));
                break;
            case "Escultura":
                SetMat("Pedestal", PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.55f, 0.54f, 0.58f)));
                SetMat("Estatua", PixelArtTextureFactory.CreateClayTerracottaMaterial());
                break;
            case "TocaFitas":
                SetMat("Corpo", PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.18f, 0.14f, 0.26f)));
                SetMat("Visor", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.0f, 0.96f, 0.83f), 2.4f));
                SetMat("SpinA/Carretel", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.18f, 0.65f), 2.6f));
                SetMat("SpinB/Carretel", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.18f, 0.65f), 2.6f));
                break;
        }
    }

    private void SetMat(string childPath, Material mat)
    {
        var mesh = GetNodeOrNull<MeshInstance3D>(childPath);
        if (mesh != null)
        {
            mesh.MaterialOverride = mat;
        }
    }
}
