using Godot;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Rendering;

namespace HellcifeBit.Client3D.Maps;

/// <summary>
/// Aplica materiais PBR pixel-art (Albedo + Sobel NormalMap + RoughnessMap em cache),
/// shaders atmosféricos (cosmic_vortex_sky, wind_sway_foliage, water_reflection_pixel),
/// cabos catenários em curva 3D real e animações leves nos prefabs modulares 2.5D.
/// </summary>
public partial class ModularPropStylizer : Node3D
{
    [Export]
    public string StylePreset { get; set; } = "Asfalto";

    [Export]
    public Color AccentColor { get; set; } = new(0.0f, 0.96f, 0.83f, 1.0f);

    [Export]
    public Color SecondaryColor { get; set; } = new(0.62f, 0.24f, 0.94f, 1.0f);

    [Export]
    public string CustomSignText { get; set; } = string.Empty;

    [Export]
    public string HorizonPreset { get; set; } = "Urbano";

    [Export]
    public bool UseRebocoWall { get; set; }

    [Export]
    public bool EnableLightning { get; set; }

    [Export]
    public float WireSpanX { get; set; } = 7.6f;

    [Export]
    public float WireSag { get; set; } = 0.72f;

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
            case "PosteComFios":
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
            // ── Novos Prefabs Compostos HD-2D ─────────────────────────────────

            case "RuaComCalcada":
                SetMat("Asfalto", ProceduralPixelTextureFactory.AsfaltoRachado(new Vector3(3.5f, 3.0f, 1), faixaAmarela: true));
                SetMat("MeioFio", PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.42f, 0.42f, 0.48f), new Vector3(4, 1, 1)));
                SetMat("Calcada", ProceduralPixelTextureFactory.CalcadaPedraPortuguesa(new Vector3(4, 1.5f, 1)));
                SetMat("Bueiro", ProceduralPixelTextureFactory.BueiroMetalico());
                var pocaRua = PixelArtTextureFactory.CreatePuddleWaterMaterial();
                if (pocaRua != null) SetMat("PocaSarjeta", pocaRua);
                break;

            case "FachadaRecife":
                var paredeFachada = UseRebocoWall
                    ? ProceduralPixelTextureFactory.RebocoDescascado(AccentColor, new Vector3(3, 2, 1))
                    : ProceduralPixelTextureFactory.TijoloAparenteDesgastado(AccentColor, new Vector3(3.2f, 2, 1));
                var pedraRodape = PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.28f, 0.27f, 0.34f), new Vector3(4, 1, 1));
                var madeiraBatente = ProceduralPixelTextureFactory.TabuasDeckMadeira(new Vector3(1, 2, 1));
                var interiorEscuro = new StandardMaterial3D { AlbedoColor = new Color(0.03f, 0.03f, 0.06f), Roughness = 0.95f };

                SetMat("Parede", paredeFachada);
                SetMat("Rodape", pedraRodape);
                SetMat("PilastraEsq", pedraRodape);
                SetMat("PilastraDir", pedraRodape);
                SetMat("BatentePorta", madeiraBatente);
                SetMat("InteriorPorta", interiorEscuro);
                SetMat("PortaEnrolar", ProceduralPixelTextureFactory.PortaEnrolarMetalica(new Color(0.26f, 0.31f, 0.38f)));
                SetMat("BatenteJanela", madeiraBatente);
                SetMat("VidroJanela", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.80f, 0.36f), 1.8f));
                SetMat("Telhado", ProceduralPixelTextureFactory.ZincoEnferrujado(new Vector3(4, 2, 1)));
                SetMat("Caibro_1", madeiraBatente);
                SetMat("Caibro_2", madeiraBatente);
                SetMat("Caibro_3", madeiraBatente);
                SetMat("PlacaBase", new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.06f, 0.14f), Roughness = 0.65f });
                SetMat("NeonBar", PixelArtTextureFactory.CreateEmissiveNeonMaterial(SecondaryColor, 3.0f));
                break;

            case "CasaLadeiraComposta":
                var paredeCasa = UseRebocoWall
                    ? ProceduralPixelTextureFactory.RebocoDescascado(AccentColor, new Vector3(2.8f, 2, 1))
                    : ProceduralPixelTextureFactory.TijoloAparenteDesgastado(AccentColor, new Vector3(3, 2, 1));
                var baseConcreto = PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.30f, 0.30f, 0.36f), new Vector3(3, 1, 1));
                var madeira = ProceduralPixelTextureFactory.TabuasDeckMadeira(new Vector3(1, 2, 1));

                SetMat("Embasamento", baseConcreto);
                SetMat("Parede", paredeCasa);
                SetMat("PilastraEsq", baseConcreto);
                SetMat("PilastraDir", baseConcreto);
                SetMat("BatentePorta", madeira);
                SetMat("PortaMadeira", ProceduralPixelTextureFactory.PortaEnrolarMetalica(new Color(0.26f, 0.18f, 0.14f)));
                SetMat("BatenteJanela1", madeira);
                SetMat("Janela1", PixelArtTextureFactory.CreateEmissiveNeonMaterial(SecondaryColor, 2.0f));
                SetMat("Telhado", UseRebocoWall
                    ? ProceduralPixelTextureFactory.TelhaBarro(new Vector3(4, 2, 1))
                    : ProceduralPixelTextureFactory.ZincoEnferrujado(new Vector3(4, 2, 1)));
                SetMat("Caibro1", madeira);
                SetMat("Caibro2", madeira);
                SetMat("CaixaDAgua", PixelArtTextureFactory.CreateMetalBarrelMaterial(new Color(0.16f, 0.44f, 0.72f)));
                break;

            case "PosteComFios":
                var matConcreto = PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.44f, 0.45f, 0.50f));
                var matFerro = PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.26f, 0.28f, 0.33f));
                var matIsolador = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.68f, 0.88f, 0.96f), 0.35f);

                SetMat("PosteMesh", matConcreto);
                SetMat("Cruzeta", ProceduralPixelTextureFactory.TabuasDeckMadeira(new Vector3(1, 1, 1)));
                SetMat("Isolador1", matIsolador);
                SetMat("Isolador2", matIsolador);
                SetMat("Isolador3", matIsolador);
                SetMat("Transformador", matFerro);
                SetMat("BracoLamp", matFerro);
                SetMat("LampMesh", PixelArtTextureFactory.CreateEmissiveNeonMaterial(AccentColor, 3.2f));
                var light = GetNodeOrNull<OmniLight3D>("AnimatedLight");
                if (light != null) light.LightColor = AccentColor;

                ConstruirCabosCatenarios();
                break;

            case "ClusterMangue":
                var barkVeins = ProceduralPixelTextureFactory.CascaMangueComVeias(new Color(0.84f, 0.14f, 0.26f));
                SetMat("Tronco1", barkVeins);
                SetMat("Tronco2", barkVeins);
                SetMat("Tronco3", barkVeins);
                var stemMat = PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.62f, 0.58f, 0.68f));
                SetMat("Stem1", stemMat);
                SetMat("Stem2", stemMat);
                SetMat("Cogumelo1", PixelArtTextureFactory.CreateEmissiveNeonMaterial(AccentColor, 2.8f));
                SetMat("Cogumelo2", PixelArtTextureFactory.CreateEmissiveNeonMaterial(SecondaryColor, 2.6f));

                var foliageTex = ProceduralPixelTextureFactory.GetMangueFoliageTexture(
                    new Color(0.08f, 0.24f, 0.20f),
                    new Color(0.14f, 0.52f, 0.42f));
                var swayMat = PixelArtTextureFactory.CreateWindSwayFoliageMaterial(foliageTex, swayStrength: 0.16f);
                if (swayMat != null)
                {
                    SetMat("Folhagem_A", swayMat);
                    SetMat("Folhagem_B", swayMat);
                }

                var bioLight = GetNodeOrNull<OmniLight3D>("BioLight");
                if (bioLight != null) bioLight.LightColor = AccentColor;
                break;

            case "HorizonteRecife":
                var skyMat = PixelArtTextureFactory.CreateCosmicVortexSkyMaterial(
                    abyssColor: new Color(0.1412f, 0.0f, 0.2745f),
                    magentaColor: AccentColor,
                    cyanColor: SecondaryColor,
                    enableLightning: EnableLightning);
                if (skyMat != null) SetMat("SkyVortexPlane", skyMat);

                var mistMat = PixelArtTextureFactory.CreateMangueFogMaterial(0.46f);
                if (mistMat != null) SetMat("MistSeparatorPlane", mistMat);

                var skylineTex = ProceduralPixelTextureFactory.GetRecifeSkylineTexture(HorizonPreset);
                var skylineMat = new StandardMaterial3D
                {
                    AlbedoTexture = skylineTex,
                    TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor,
                    AlphaScissorThreshold = 0.45f,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled
                };
                SetMat("SkylineSilhouettePlane", skylineMat);
                break;

            // ── Presets Originais (Aprimorados com PBR Cacheado) ──────────────

            case "Asfalto":
                SetMat("Mesh", ProceduralPixelTextureFactory.AsfaltoRachado(new Vector3(4, 4, 1)));
                break;
            case "Calcada":
                SetMat("Mesh", ProceduralPixelTextureFactory.CalcadaPedraPortuguesa(new Vector3(4, 1.5f, 1)));
                break;
            case "Rampa":
                SetMat("Mesh", ProceduralPixelTextureFactory.ConcretoGrafitado(new Vector3(2.5f, 2, 1)));
                SetMat("Stripe", PixelArtTextureFactory.CreateEmissiveNeonMaterial(AccentColor, 2.0f));
                break;
            case "CasaLadeira":
                SetMat("Parede", ProceduralPixelTextureFactory.TijoloAparenteDesgastado(AccentColor, new Vector3(3, 2, 1)));
                SetMat("Telhado", ProceduralPixelTextureFactory.ZincoEnferrujado(new Vector3(4, 2, 1)));
                SetMat("Janela1", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.78f, 0.32f), 2.2f));
                SetMat("Janela2", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.78f, 0.32f), 2.2f));
                break;
            case "Poste":
                SetMat("PosteMesh", PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.45f, 0.46f, 0.50f)));
                SetMat("LampMesh", PixelArtTextureFactory.CreateEmissiveNeonMaterial(AccentColor, 3.0f));
                SetMat("CaboMesh", PixelArtTextureFactory.CreateTireRubberMaterial());
                break;
            case "Veiculo":
                SetMat("Chassi", ProceduralPixelTextureFactory.ChapaContainerMaritimo(AccentColor));
                SetMat("Vidro", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.12f, 0.35f, 0.45f), 0.7f));
                SetMat("Farol1", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.88f, 0.45f), 2.4f));
                SetMat("Farol2", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.88f, 0.45f), 2.4f));
                break;
            case "RaizMangue":
                SetMat("Tronco1", ProceduralPixelTextureFactory.CascaMangueComVeias());
                SetMat("Tronco2", ProceduralPixelTextureFactory.CascaMangueComVeias());
                SetMat("Cogumelo1", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.0f, 0.96f, 0.83f), 2.6f));
                SetMat("Cogumelo2", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.65f, 0.22f, 0.98f), 2.6f));
                break;
            case "DeckLagoa":
                SetMat("Tablado", ProceduralPixelTextureFactory.TabuasDeckMadeira(new Vector3(4, 3, 1)));
                SetMat("Corrimao1", PixelArtTextureFactory.CreateWoodCrateMaterial());
                SetMat("Corrimao2", PixelArtTextureFactory.CreateWoodCrateMaterial());
                SetMat("Lanterna", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.72f, 0.24f), 2.8f));
                break;
            case "LodoNeon":
                var waterMat = PixelArtTextureFactory.CreateWaterReflectionMaterial(
                    deepColor: new Color(0.025f, 0.045f, 0.10f),
                    shallowColor: AccentColor.Darkened(0.45f),
                    sheenColor: AccentColor,
                    emissionIntensity: 0.26f);
                if (waterMat != null)
                {
                    SetMat("Mesh", waterMat);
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
                var vortexSky = PixelArtTextureFactory.CreateCosmicVortexSkyMaterial(
                    magentaColor: AccentColor,
                    cyanColor: SecondaryColor,
                    enableLightning: EnableLightning);
                if (vortexSky != null) SetMat("SpinA/Mesh", vortexSky);
                SetMat("CoreRing", PixelArtTextureFactory.CreateEmissiveNeonMaterial(AccentColor, 2.8f));
                break;
            case "ArcoMercado":
                SetMat("PilarEsq", ProceduralPixelTextureFactory.TijoloAparenteDesgastado(new Color(0.55f, 0.25f, 0.19f), new Vector3(2, 2, 1)));
                SetMat("PilarDir", ProceduralPixelTextureFactory.TijoloAparenteDesgastado(new Color(0.55f, 0.25f, 0.19f), new Vector3(2, 2, 1)));
                SetMat("Topo", ProceduralPixelTextureFactory.TijoloAparenteDesgastado(new Color(0.58f, 0.27f, 0.20f), new Vector3(4, 1, 1)));
                SetMat("NeonBar", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.15f, 0.55f), 3.0f));
                break;
            case "BancaFlutuante":
                SetMat("Mesa", ProceduralPixelTextureFactory.TabuasDeckMadeira(new Vector3(2, 1, 1)));
                SetMat("Caixote", PixelArtTextureFactory.CreateWoodCrateMaterial());
                SetMat("Toldo", ProceduralPixelTextureFactory.ChapaContainerMaritimo(AccentColor));
                break;
            case "Container":
                SetMat("Mesh", ProceduralPixelTextureFactory.ChapaContainerMaritimo(AccentColor));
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
                SetMat("Corpo", ProceduralPixelTextureFactory.TabuasDeckMadeira(new Vector3(1, 1, 1)));
                SetMat("Couro", PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.85f, 0.78f, 0.65f)));
                break;
            case "Vela":
                SetMat("Cera", PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.95f, 0.92f, 0.85f)));
                SetMat("Chama", PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.72f, 0.18f), 3.5f));
                break;
            case "PisoFrevo":
                SetMat("Mesh", ProceduralPixelTextureFactory.ParquetEspinhadePeixe(new Vector3(10, 7, 1)));
                break;
            case "Escultura":
                SetMat("Pedestal", ProceduralPixelTextureFactory.PedraMuseuColuna(new Color(0.62f, 0.60f, 0.68f)));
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

    /// <summary>
    /// Gera 3 cabos catenários em curva parabólica 3D (mais 1 fio solto pendurado) saindo da cruzeta do poste.
    /// </summary>
    private void ConstruirCabosCatenarios()
    {
        var container = GetNodeOrNull<Node3D>("CatenaryWires");
        if (container == null || container.GetChildCount() > 0) return;

        var wireMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.05f, 0.05f, 0.08f),
            Roughness = 0.75f
        };

        float[] zOffsets = { -0.55f, 0.0f, 0.55f };
        for (int w = 0; w < zOffsets.Length; w++)
        {
            var start = new Vector3(zOffsets[w] * 0.8f, 4.58f, 0.0f);
            var end = new Vector3(WireSpanX + zOffsets[w] * 0.4f, 4.55f, zOffsets[w] * 0.35f);
            AddCatenaryCurve(container, start, end, WireSag + w * 0.14f, 0.028f, wireMat, 8);
        }

        // Fio solto/caído característico de rua recifense no Mangue Invertido
        AddCatenaryCurve(
            container,
            new Vector3(-0.62f, 4.46f, 0.04f),
            new Vector3(-0.18f, 1.35f, 0.32f),
            0.35f,
            0.022f,
            wireMat,
            6);
    }

    public static void AddCatenaryCurve(
        Node3D parent,
        Vector3 start,
        Vector3 end,
        float sag,
        float thickness,
        Material mat,
        int segments = 8)
    {
        Vector3 prev = start;
        for (int i = 1; i <= segments; i++)
        {
            float t = i / (float)segments;
            float parabola = 4.0f * t * (1.0f - t);
            Vector3 curr = start.Lerp(end, t) + new Vector3(0.0f, -sag * parabola, 0.0f);

            Vector3 diff = curr - prev;
            float len = diff.Length();
            if (len > 0.005f)
            {
                Vector3 up = Mathf.Abs(diff.Normalized().Dot(Vector3.Up)) > 0.98f ? Vector3.Right : Vector3.Up;
                var seg = new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(thickness, thickness, len) },
                    MaterialOverride = mat,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Transform = new Transform3D(Basis.LookingAt(diff.Normalized(), up), (prev + curr) * 0.5f)
                };
                parent.AddChild(seg);
            }

            prev = curr;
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
