using Godot;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Rendering;

namespace HellcifeBit.Client3D.Maps;

/// <summary>
/// Reconstrói em 3D/2.5D (HD-2D pixel-perfect) as 4 sub-áreas fiéis do Mapa 1: Caos do Ipsep,
/// baseadas diretamente nas sprite arts oficiais em Assets/Mapas/:
///  0 = Oficina do Marquinhos (Disque Águas + Borracharia Pé de Bombo 125)
///  1 = Praça do Boqueirão (Half-pipe em U grafitado "O BRASIL É TERRA INDÍGENA" + árvores de frutos vermelhos)
///  2 = Praça da Sudene (Caixa d'Água de 6 pilares com gosma roxa + Cratera Abissal Ciano central + quarter-pipes + balanço)
///  3 = Avenida Recife (Pista com canteiro central alagada em lodo verde-ácido + ônibus RECIFE + carros + SESI Esperança)
/// </summary>
public partial class IpsepAreaBuilder : Node3D
{
    [Export]
    public int IpsepAreaIndex { get; set; }

    private readonly List<(Node3D Node, float BaseY, float Speed, float Phase)> _animatedNodes = new();
    private OmniLight3D? _flickerLight;
    private float _baseFlickerEnergy = 2.4f;
    private float _time;

    public override void _Ready()
    {
        if (GetChildCount() > 0) return;

        switch (IpsepAreaIndex)
        {
            case 0: BuildArea01_OficinaMarquinhos(); break;
            case 1: BuildArea02_PracaBoqueirao(); break;
            case 2: BuildArea03_PracaSudene(); break;
            case 3: BuildArea04_AvRecife(); break;
        }
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;

        if (_flickerLight != null && IsInstanceValid(_flickerLight))
        {
            float w = Mathf.Sin(_time * 22.0f) * Mathf.Sin(_time * 6.7f);
            _flickerLight.LightEnergy = w > 0.86f
                ? _baseFlickerEnergy * 0.35f
                : _baseFlickerEnergy + Mathf.Sin(_time * 4.2f) * 0.18f;
        }

        foreach (var item in _animatedNodes)
        {
            if (!IsInstanceValid(item.Node)) continue;
            var pos = item.Node.Position;
            pos.Y = item.BaseY + Mathf.Sin(_time * item.Speed + item.Phase) * 0.12f;
            item.Node.Position = pos;
        }
    }

    // ══════════════════════════════════════════════════════════════════════════
    // ÁREA 1: OFICINA DO MARQUINHOS (Disque Águas + Borracharia Pé de Bombo 125)
    // ══════════════════════════════════════════════════════════════════════════

    private void BuildArea01_OficinaMarquinhos()
    {
        var matAsfalto = ProceduralPixelTextureFactory.AsfaltoRachado(new Vector3(7, 5, 1));
        var matCalcada = ProceduralPixelTextureFactory.CalcadaPedraPortuguesa(new Vector3(9, 1.5f, 1));
        var matConcretoCinza = ProceduralPixelTextureFactory.RebocoDescascado(new Color(0.50f, 0.50f, 0.56f), new Vector3(3, 2, 1));
        var matTijolo = ProceduralPixelTextureFactory.TijoloAparenteDesgastado(new Color(0.56f, 0.25f, 0.19f), new Vector3(3, 2, 1));
        var matZinco = ProceduralPixelTextureFactory.ZincoEnferrujado(new Vector3(4, 2, 1));
        var matFerro = PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.16f, 0.17f, 0.22f));
        var matPneu = PixelArtTextureFactory.CreateTireRubberMaterial();
        var matGosmaVerde = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.22f, 1.0f, 0.16f), 2.8f);
        var matGalaoAzul = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.10f, 0.45f, 0.92f),
            Roughness = 0.18f,
            Metallic = 0.12f,
            EmissionEnabled = true,
            Emission = new Color(0.06f, 0.28f, 0.65f),
            EmissionEnergyMultiplier = 0.35f
        };
        var matEscuro = new StandardMaterial3D { AlbedoColor = new Color(0.03f, 0.03f, 0.06f), Roughness = 0.95f };

        // Piso caminhável de terra/asfalto rachado + calçada elevada na frente das lojas
        AddWalkableFloor("PisoOficina", new Vector3(24.4f, 0.4f, 16.4f), new Vector3(0, -0.2f, 0), matAsfalto);
        AddMesh("CalcadaLojas", new BoxMesh { Size = new Vector3(24.0f, 0.18f, 3.2f) }, matCalcada, new Vector3(0, 0.09f, -5.2f));

        // ── FACHADA ESQUERDA: DISQUE ÁGUAS ────────────────────────────────────
        var disque = CreateGroup("FachadaDisqueAguas", new Vector3(-6.0f, 0.18f, -6.9f));
        AddMesh(disque, "Corpo", new BoxMesh { Size = new Vector3(6.8f, 4.0f, 2.8f) }, matConcretoCinza, new Vector3(0, 2.0f, 0));
        AddMesh(disque, "InteriorEscuro", new BoxMesh { Size = new Vector3(5.8f, 2.6f, 0.35f) }, matEscuro, new Vector3(-0.2f, 1.35f, 1.30f));
        AddMesh(disque, "TelhadoZinco", new BoxMesh { Size = new Vector3(7.3f, 0.22f, 3.4f) }, matZinco, new Vector3(0, 4.12f, 0.2f), new Vector3(0.14f, 0, 0));

        // Grade metálica vertical na entrada do Disque Águas
        for (int b = 0; b < 9; b++)
        {
            float bx = -2.8f + b * 0.44f;
            AddMesh(disque, $"GradeVert_{b}", new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 2.55f, RadialSegments = 6 }, matFerro, new Vector3(bx, 1.32f, 1.48f));
        }
        AddMesh(disque, "GradeHorizTop", new BoxMesh { Size = new Vector3(3.8f, 0.07f, 0.08f) }, matFerro, new Vector3(-1.0f, 2.52f, 1.48f));
        AddMesh(disque, "GradeHorizMid", new BoxMesh { Size = new Vector3(3.8f, 0.07f, 0.08f) }, matFerro, new Vector3(-1.0f, 1.35f, 1.48f));

        // Galões de água azuis 20L empilhados no interior do Disque Águas
        for (int row = 0; row < 2; row++)
        {
            for (int col = 0; col < 5; col++)
            {
                AddMesh(disque, $"GalaoAzul_{row}_{col}",
                    new CylinderMesh { TopRadius = 0.20f, BottomRadius = 0.24f, Height = 0.54f, RadialSegments = 8 },
                    matGalaoAzul,
                    new Vector3(-1.8f + col * 0.56f, 0.30f + row * 0.56f, 1.12f));
            }
        }

        // Placa DISQUE ÁGUAS com gosma verde-ácida escorrendo
        AddMesh(disque, "PlacaDisqueBg", new BoxMesh { Size = new Vector3(5.6f, 0.78f, 0.20f) },
            new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.24f, 0.42f), Roughness = 0.6f },
            new Vector3(0, 3.15f, 1.46f));
        AddLabel(disque, "DISQUE ÁGUAS", new Vector3(0, 3.15f, 1.60f), new Color(0.45f, 0.94f, 1.0f), new Color(0.04f, 0.08f, 0.18f), 42);

        // Gotas/fios de gosma verde-ácida escorrendo da placa
        float[] dripXs = { -2.1f, -0.9f, 0.4f, 1.5f, 2.3f };
        float[] dripLens = { 0.65f, 0.95f, 0.52f, 1.05f, 0.72f };
        for (int i = 0; i < dripXs.Length; i++)
        {
            AddMesh(disque, $"GosmaDrip_{i}",
                new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.03f, Height = dripLens[i], RadialSegments = 6 },
                matGosmaVerde,
                new Vector3(dripXs[i], 2.74f - dripLens[i] * 0.5f, 1.54f), castShadow: false);
        }
        AddLight(disque, "LuzGosmaDisque", new Vector3(0, 2.5f, 2.1f), new Color(0.28f, 1.0f, 0.24f), 1.6f, 6.0f);

        // Mureta frontal com o letreiro "DISQUE ÁGUAS" (exatamente como na sprite art!)
        var mureta = CreateGroup("MuretaDisqueAguas", new Vector3(-2.1f, 0.18f, -5.0f));
        AddMesh(mureta, "BlocoMureta", new BoxMesh { Size = new Vector3(2.5f, 1.95f, 0.42f) }, matConcretoCinza, new Vector3(0, 0.98f, 0));
        AddLabel(mureta, "DISQUE\nÁGUAS", new Vector3(0, 1.05f, 0.25f), new Color(0.14f, 0.12f, 0.28f), new Color(0.84f, 0.84f, 0.90f), 34);

        // ── FACHADA DIREITA: BORRACHARIA PÉ DE BOMBO (125) ────────────────────
        var borracharia = CreateGroup("FachadaBorracharia", new Vector3(5.2f, 0.18f, -6.9f));
        AddMesh(borracharia, "Corpo", new BoxMesh { Size = new Vector3(7.6f, 4.3f, 2.9f) }, matTijolo, new Vector3(0, 2.15f, 0));
        AddMesh(borracharia, "AberturaEscura", new BoxMesh { Size = new Vector3(5.4f, 2.65f, 0.35f) }, matEscuro, new Vector3(0.6f, 1.35f, 1.36f));

        // Coluna branca icônica com o número "125"
        AddMesh(borracharia, "Coluna125", new BoxMesh { Size = new Vector3(1.55f, 3.6f, 0.55f) },
            ProceduralPixelTextureFactory.RebocoDescascado(new Color(0.76f, 0.74f, 0.78f), new Vector3(1, 2, 1)),
            new Vector3(-3.0f, 1.80f, 1.38f));
        AddLabel(borracharia, "125", new Vector3(-3.0f, 2.25f, 1.70f), new Color(0.16f, 0.14f, 0.26f), new Color(0.85f, 0.85f, 0.90f), 46);

        // Toldo de zinco ondulado projetado para frente
        AddMesh(borracharia, "ToldoZinco", new BoxMesh { Size = new Vector3(6.6f, 0.18f, 2.2f) }, matZinco, new Vector3(0.5f, 3.05f, 2.0f), new Vector3(0.24f, 0, 0));
        AddMesh(borracharia, "PlacaBorrachariaBg", new BoxMesh { Size = new Vector3(6.6f, 1.05f, 0.22f) },
            ProceduralPixelTextureFactory.RebocoDescascado(new Color(0.78f, 0.75f, 0.72f), new Vector3(2, 1, 1)),
            new Vector3(0.2f, 3.85f, 1.52f));
        AddLabel(borracharia, "BORRACHARIA\nPÉ DE BOMBO", new Vector3(0.2f, 3.85f, 1.68f), new Color(0.32f, 0.12f, 0.18f), new Color(0.92f, 0.88f, 0.82f), 36);

        _flickerLight = AddLight(borracharia, "LuzFluorescente", new Vector3(0.2f, 2.8f, 2.6f), new Color(0.68f, 0.92f, 1.0f), 2.5f, 9.5f);
        _baseFlickerEnergy = 2.5f;

        // ── MONTE DENSO DE PNEUS DENTRO/FORA + PROPS DE PRIMEIRO PLANO ────────
        var tireTransforms = new List<Transform3D>();
        // Monte denso dentro/na boca da Borracharia (3 camadas de profundidade)
        for (int layer = 0; layer < 4; layer++)
        {
            for (int col = 0; col < 5; col++)
            {
                float tx = 2.8f + col * 0.92f + (layer % 2) * 0.35f;
                float ty = 0.28f + layer * 0.38f;
                float tz = -5.2f + (layer % 2) * 0.55f;
                tireTransforms.Add(MakeXform(new Vector3(tx, ty, tz), rotX: (col + layer) % 3 == 0 ? 1.42f : 0f, rotY: col * 0.4f));
            }
        }
        // Pilhas no pátio esquerdo e direito (fora do corredor de combate)
        tireTransforms.Add(MakeXform(new Vector3(-9.4f, 0.20f, -2.8f)));
        tireTransforms.Add(MakeXform(new Vector3(-9.3f, 0.54f, -2.75f)));
        tireTransforms.Add(MakeXform(new Vector3(-8.5f, 0.42f, -2.5f), rotX: 1.44f, rotZ: 0.4f));
        tireTransforms.Add(MakeXform(new Vector3(9.4f, 0.20f, 3.6f)));
        tireTransforms.Add(MakeXform(new Vector3(9.35f, 0.54f, 3.65f)));
        tireTransforms.Add(MakeXform(new Vector3(9.42f, 0.88f, 3.58f)));
        tireTransforms.Add(MakeXform(new Vector3(8.5f, 0.42f, 4.1f), rotX: 1.48f, rotZ: -0.3f));

        AddMultiMesh("MontePneusOficina",
            new TorusMesh { InnerRadius = 0.22f, OuterRadius = 0.48f, Rings = 10, RingSegments = 8 },
            matPneu, tireTransforms);

        // Bicicleta vermelha encostada nos pneus da Borracharia
        BuildRedBicycle(new Vector3(6.4f, 0.18f, -3.55f));

        // Cone laranja, galão branco (canto inf. esq.), tijolos quebrados e engrenagens no chão
        AddMesh("ConeLaranja", new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.26f, Height = 0.72f, RadialSegments = 8 },
            PixelArtTextureFactory.CreateConeMaterial(), new Vector3(8.3f, 0.36f, -2.2f));
        AddMesh("GalaoBranco", new BoxMesh { Size = new Vector3(0.42f, 0.58f, 0.30f) },
            ProceduralPixelTextureFactory.RebocoDescascado(new Color(0.84f, 0.86f, 0.90f), Vector3.One),
            new Vector3(-9.6f, 0.29f, 4.8f), new Vector3(0, 0.35f, 0));

        var gearList = new List<Transform3D>
        {
            MakeXform(new Vector3(-1.4f, 0.04f, 3.9f)),
            MakeXform(new Vector3(-5.2f, 0.04f, -2.4f), scale: 0.85f),
            MakeXform(new Vector3(3.1f, 0.04f, 4.4f), scale: 1.1f)
        };
        AddMultiMesh("EngrenagensOficina",
            new CylinderMesh { TopRadius = 0.28f, BottomRadius = 0.28f, Height = 0.07f, RadialSegments = 8 },
            PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.52f, 0.55f, 0.62f)),
            gearList, castShadow: false);

        var brickList = new List<Transform3D>
        {
            MakeXform(new Vector3(-7.6f, 0.08f, 4.4f), rotY: 0.5f),
            MakeXform(new Vector3(-7.1f, 0.08f, 4.7f), rotY: 1.2f),
            MakeXform(new Vector3(-2.6f, 0.08f, 4.9f), rotY: 0.8f),
            MakeXform(new Vector3(4.8f, 0.08f, 5.1f), rotY: 2.1f)
        };
        AddMultiMesh("TijolosQuebrados", new BoxMesh { Size = new Vector3(0.32f, 0.14f, 0.18f) }, matTijolo, brickList);

        // Céu: Vórtice espiral cósmico roxo-escuro dominando o horizonte noturno
        AddHorizonSky("Urbano", new Color(0.10f, 0.01f, 0.22f), new Color(0.56f, 0.18f, 0.88f), new Color(0.34f, 0.16f, 0.72f), false);
    }

    private void BuildRedBicycle(Vector3 pos)
    {
        var bike = CreateGroup("BicicletaVermelha", pos);
        bike.Rotation = new Vector3(0.18f, -0.35f, 0.08f);
        var matFrame = new StandardMaterial3D { AlbedoColor = new Color(0.84f, 0.14f, 0.16f), Roughness = 0.35f, Metallic = 0.5f };
        var matWheel = PixelArtTextureFactory.CreateTireRubberMaterial();

        AddMesh(bike, "RodaEsq", new TorusMesh { InnerRadius = 0.24f, OuterRadius = 0.32f, Rings = 10, RingSegments = 6 }, matWheel, new Vector3(-0.55f, 0.32f, 0), new Vector3(Mathf.Pi * 0.5f, 0, 0));
        AddMesh(bike, "RodaDir", new TorusMesh { InnerRadius = 0.24f, OuterRadius = 0.32f, Rings = 10, RingSegments = 6 }, matWheel, new Vector3(0.55f, 0.32f, 0), new Vector3(Mathf.Pi * 0.5f, 0, 0));
        AddMesh(bike, "QuadroTop", new CylinderMesh { TopRadius = 0.025f, BottomRadius = 0.025f, Height = 1.05f, RadialSegments = 6 }, matFrame, new Vector3(0, 0.62f, 0), new Vector3(0, 0, Mathf.Pi * 0.5f));
        AddMesh(bike, "QuadroGarfo", new CylinderMesh { TopRadius = 0.025f, BottomRadius = 0.025f, Height = 0.78f, RadialSegments = 6 }, matFrame, new Vector3(0.45f, 0.62f, 0), new Vector3(0, 0, 0.24f));
        AddMesh(bike, "Guidao", new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.022f, Height = 0.45f, RadialSegments = 6 }, matFrame, new Vector3(0.38f, 0.96f, 0), new Vector3(Mathf.Pi * 0.5f, 0, 0));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // ÁREA 2: PRAÇA DO BOQUEIRÃO (Half-Pipe em U + Grafites + Frutos Vermelhos)
    // ══════════════════════════════════════════════════════════════════════════

    private void BuildArea02_PracaBoqueirao()
    {
        var matConcreto = ProceduralPixelTextureFactory.CalcadaPedraPortuguesa(new Vector3(10, 7, 1));
        var matRampConcrete = ProceduralPixelTextureFactory.ConcretoGrafitado(new Vector3(3, 2, 1));
        var matRailAzul = new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.46f, 0.76f), Metallic = 0.55f, Roughness = 0.38f };
        var matRaiz = ProceduralPixelTextureFactory.CascaMangueComVeias(new Color(0.24f, 0.36f, 0.28f));
        var matCeramica = PixelArtTextureFactory.CreateClayTerracottaMaterial();
        var matMush = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.42f, 0.68f, 0.88f), 1.4f);

        // Chão quadriculado rachado da praça
        AddWalkableFloor("PisoBoqueirao", new Vector3(24.4f, 0.4f, 16.4f), new Vector3(0, -0.2f, 0), matConcreto);

        // ── MARCO CENTRAL: PISTA DE SKATE HALF-PIPE EM U ──────────────────────
        var halfPipe = CreateGroup("HalfPipeBoqueirao", new Vector3(0, 0, -5.5f));

        // Plataforma Esquerda + Curva Esquerda + Fundo + Curva Direita + Plataforma Direita
        AddMesh(halfPipe, "DeckEsq", new BoxMesh { Size = new Vector3(2.8f, 3.1f, 3.4f) }, matRampConcrete, new Vector3(-6.4f, 1.55f, 0));
        AddMesh(halfPipe, "CurvaEsqTop", new BoxMesh { Size = new Vector3(1.5f, 0.35f, 3.3f) }, matRampConcrete, new Vector3(-4.55f, 2.05f, 0), new Vector3(0, 0, -0.95f));
        AddMesh(halfPipe, "CurvaEsqLow", new BoxMesh { Size = new Vector3(1.9f, 0.35f, 3.3f) }, matRampConcrete, new Vector3(-3.35f, 0.90f, 0), new Vector3(0, 0, -0.45f));
        AddMesh(halfPipe, "FundoPlano", new BoxMesh { Size = new Vector3(5.6f, 0.58f, 3.4f) }, matRampConcrete, new Vector3(0.0f, 0.29f, 0));
        AddMesh(halfPipe, "CurvaDirLow", new BoxMesh { Size = new Vector3(1.9f, 0.35f, 3.3f) }, matRampConcrete, new Vector3(3.35f, 0.90f, 0), new Vector3(0, 0, 0.45f));
        AddMesh(halfPipe, "CurvaDirTop", new BoxMesh { Size = new Vector3(1.5f, 0.35f, 3.3f) }, matRampConcrete, new Vector3(4.55f, 2.05f, 0), new Vector3(0, 0, 0.95f));
        AddMesh(halfPipe, "DeckDir", new BoxMesh { Size = new Vector3(2.8f, 3.1f, 3.4f) }, matRampConcrete, new Vector3(6.4f, 1.55f, 0));

        // Guarda-corpos tubulares AZUIS nas duas plataformas superiores
        BuildBlueSkateRail(halfPipe, new Vector3(-6.4f, 3.15f, -0.2f), matRailAzul);
        BuildBlueSkateRail(halfPipe, new Vector3(6.4f, 3.15f, -0.2f), matRailAzul);

        // GRAFITE ESQUERDO: Rostos teatrais/indígenas chorando tinta preta (textura pixel-art dedicada!)
        AddMesh(halfPipe, "GrafiteMascarasEsq", new QuadMesh { Size = new Vector2(2.72f, 3.0f) },
            CreateCryingMasksGraffitiMaterial(), new Vector3(-6.4f, 1.55f, 1.72f), castShadow: false);

        // GRAFITE DIREITO: Caveira de olhos cianos + HARMONIA (textura pixel-art dedicada!)
        AddMesh(halfPipe, "GrafiteCaveiraDir", new QuadMesh { Size = new Vector2(2.72f, 3.0f) },
            CreateCyanSkullGraffitiMaterial(), new Vector3(6.4f, 1.55f, 1.72f), castShadow: false);

        // INSCRIÇÃO VERMELHA FRONTAL: "O BRASIL É TERRA INDÍGENA"
        AddLabel(halfPipe, "O BRASIL É TERRA INDÍGENA",
            new Vector3(0.0f, 0.42f, 1.76f),
            new Color(0.92f, 0.22f, 0.16f),
            new Color(0.08f, 0.03f, 0.05f),
            44);

        // ── POÇA SOMBRIA CENTRAL COM CRIATURAS DE OLHOS CIANOS ────────────────
        var darkPuddleMat = PixelArtTextureFactory.CreateWaterReflectionMaterial(
            deepColor: new Color(0.02f, 0.03f, 0.08f),
            shallowColor: new Color(0.06f, 0.18f, 0.28f),
            sheenColor: new Color(0.14f, 0.72f, 0.88f),
            emissionIntensity: 0.16f,
            pixelGrid: 72.0f);
        if (darkPuddleMat != null)
        {
            AddMesh("PocaSombriaCentral", new CylinderMesh { TopRadius = 2.6f, BottomRadius = 2.6f, Height = 0.02f, RadialSegments = 14 },
                darkPuddleMat, new Vector3(-0.3f, 0.015f, -1.6f), castShadow: false);
        }
        BuildShadowPuddleCreature(new Vector3(-1.1f, 0.22f, -1.5f));
        BuildShadowPuddleCreature(new Vector3(0.7f, 0.18f, -1.9f));

        // ── RAÍZES DE MANGUE, COGUMELOS, VASOS QUEBRADOS E LANÇA DE PEDRA ─────
        var rootTransforms = new List<Transform3D>
        {
            MakeXform(new Vector3(-4.5f, 0.25f, -3.5f), rotX: 1.3f, rotY: 0.4f),
            MakeXform(new Vector3(-2.6f, 0.18f, -3.6f), rotX: 1.4f, rotY: -0.3f),
            MakeXform(new Vector3(2.8f, 0.22f, -3.5f), rotX: 1.35f, rotY: 0.6f),
            MakeXform(new Vector3(5.2f, 0.28f, -3.3f), rotX: 1.25f, rotY: -0.5f),
            MakeXform(new Vector3(-8.2f, 0.20f, 3.8f), rotX: 1.45f, rotY: 0.9f),
            MakeXform(new Vector3(7.4f, 0.22f, 3.9f), rotX: 1.40f, rotY: -0.7f)
        };
        AddMultiMesh("RaizesPraca", new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.22f, Height = 2.6f, RadialSegments = 6 }, matRaiz, rootTransforms);

        // Cogumelos cinza/azuis sobre a borda da rampa
        var mushSpots = new List<Transform3D>
        {
            MakeXform(new Vector3(-3.6f, 0.72f, -3.8f)),
            MakeXform(new Vector3(-3.2f, 0.66f, -3.7f), scale: 0.75f),
            MakeXform(new Vector3(-0.6f, 0.62f, -3.8f), scale: 0.85f),
            MakeXform(new Vector3(1.2f, 0.64f, -3.75f), scale: 0.70f)
        };
        AddMultiMesh("CogumelosRampa", new SphereMesh { Radius = 0.22f, Height = 0.16f, RadialSegments = 8, Rings = 4 }, matMush, mushSpots, castShadow: false);

        // Vasos de barro quebrados (cerâmica)
        AddMesh("VasoBarroEsq1", new CylinderMesh { TopRadius = 0.30f, BottomRadius = 0.22f, Height = 0.56f, RadialSegments = 8 }, matCeramica, new Vector3(-7.6f, 0.24f, 4.4f), new Vector3(0.75f, 0.4f, 0.5f));
        AddMesh("VasoBarroEsq2", new CylinderMesh { TopRadius = 0.24f, BottomRadius = 0.18f, Height = 0.42f, RadialSegments = 8 }, matCeramica, new Vector3(-6.2f, 0.18f, 4.8f), new Vector3(1.1f, -0.6f, 0.3f));
        AddMesh("VasoBarroDir", new CylinderMesh { TopRadius = 0.32f, BottomRadius = 0.24f, Height = 0.60f, RadialSegments = 8 }, matCeramica, new Vector3(8.2f, 0.26f, 3.8f), new Vector3(-0.65f, 0.8f, 0.4f));

        // Lança de pedra cravada no chão à direita
        var lanca = CreateGroup("LancaPedra", new Vector3(5.2f, 0.0f, 4.3f));
        lanca.Rotation = new Vector3(0.12f, 0, -0.22f);
        AddMesh(lanca, "CaboLanca", new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.06f, Height = 1.45f, RadialSegments = 6 }, ProceduralPixelTextureFactory.TabuasDeckMadeira(Vector3.One), new Vector3(0, 0.72f, 0));
        AddMesh(lanca, "PontaPedra", new PrismMesh { Size = new Vector3(0.26f, 0.48f, 0.12f) }, PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.62f, 0.66f, 0.72f)), new Vector3(0, 1.56f, 0));

        // ── FUNDO: ÁRVORES COM FRUTOS VERMELHOS, ALAMBRADO E POSTE TORTO ──────
        BuildRedFruitTree(new Vector3(-4.6f, 0, -8.4f), 1.18f);
        BuildRedFruitTree(new Vector3(3.4f, 0, -8.6f), 1.05f);

        // Alambrado metálico verde-escuro ao fundo
        var matAlambrado = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.10f, 0.24f, 0.22f),
            Roughness = 0.6f,
            Metallic = 0.4f
        };
        for (int p = -10; p <= 10; p += 2)
        {
            AddMesh($"AlambradoPoste_{p}", new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 3.8f, RadialSegments = 6 }, matAlambrado, new Vector3(p, 1.9f, -9.2f));
        }
        AddMesh("AlambradoTopo", new BoxMesh { Size = new Vector3(22.0f, 0.08f, 0.08f) }, matAlambrado, new Vector3(0, 3.75f, -9.2f));

        // Poste torto coberto de cipós à direita
        AddMesh("PosteTortoDir", new CylinderMesh { TopRadius = 0.10f, BottomRadius = 0.16f, Height = 5.8f, RadialSegments = 7 },
            PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.32f, 0.34f, 0.42f)),
            new Vector3(9.4f, 2.85f, -4.4f), new Vector3(0.06f, 0, 0.12f));
        AddMesh("LuminariaTorta", new BoxMesh { Size = new Vector3(0.95f, 0.18f, 0.36f) },
            PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.72f, 0.84f, 0.96f), 1.6f),
            new Vector3(8.5f, 5.55f, -4.2f), new Vector3(0, 0, 0.18f));

        // Céu noturno roxo em espiral
        AddHorizonSky("Urbano", new Color(0.11f, 0.04f, 0.24f), new Color(0.46f, 0.18f, 0.72f), new Color(0.24f, 0.56f, 0.78f), false);
    }

    private void BuildBlueSkateRail(Node3D parent, Vector3 deckTop, Material mat)
    {
        AddMesh(parent, "RailBarTop", new BoxMesh { Size = new Vector3(2.5f, 0.08f, 0.08f) }, mat, deckTop + new Vector3(0, 0.85f, -1.4f));
        AddMesh(parent, "RailBarMid", new BoxMesh { Size = new Vector3(2.5f, 0.06f, 0.06f) }, mat, deckTop + new Vector3(0, 0.45f, -1.4f));
        for (int i = -1; i <= 1; i++)
        {
            AddMesh(parent, $"RailPost_{i}", new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.04f, Height = 0.90f, RadialSegments = 6 }, mat, deckTop + new Vector3(i * 1.15f, 0.45f, -1.4f));
        }
    }

    private void BuildRedFruitTree(Vector3 pos, float scale)
    {
        var tree = CreateGroup("ArvoreFrutosVermelhos", pos);
        tree.Scale = Vector3.One * scale;
        var bark = ProceduralPixelTextureFactory.CascaMangueComVeias(new Color(0.18f, 0.32f, 0.34f));
        var fruitMat = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.12f, 0.24f), 2.8f);

        AddMesh(tree, "TroncoMain", new CylinderMesh { TopRadius = 0.22f, BottomRadius = 0.48f, Height = 4.6f, RadialSegments = 7 }, bark, new Vector3(0, 2.3f, 0), new Vector3(0, 0, -0.14f));
        AddMesh(tree, "GalhoEsq", new CylinderMesh { TopRadius = 0.10f, BottomRadius = 0.22f, Height = 3.6f, RadialSegments = 6 }, bark, new Vector3(-1.4f, 4.6f, 0.1f), new Vector3(0, 0, 0.62f));
        AddMesh(tree, "GalhoDir", new CylinderMesh { TopRadius = 0.10f, BottomRadius = 0.22f, Height = 3.4f, RadialSegments = 6 }, bark, new Vector3(1.5f, 4.5f, 0.1f), new Vector3(0, 0, -0.58f));

        // 10 frutos vermelhos brilhantes pendurados na copa
        Vector3[] fruits =
        {
            new(-2.4f, 5.2f, 0.3f), new(-1.6f, 5.9f, 0.4f), new(-0.8f, 5.0f, 0.4f), new(0.1f, 6.1f, 0.3f),
            new(0.9f, 5.4f, 0.4f), new(1.8f, 5.8f, 0.3f), new(2.5f, 5.0f, 0.4f), new(-1.9f, 4.3f, 0.35f),
            new(0.5f, 4.4f, 0.35f), new(2.1f, 4.2f, 0.35f)
        };
        var fruitXforms = fruits.Select(f => MakeXform(f)).ToList();
        AddMultiMesh(tree, "FrutosVermelhos", new SphereMesh { Radius = 0.16f, Height = 0.32f, RadialSegments = 7, Rings = 4 }, fruitMat, fruitXforms, castShadow: false);
        AddLight(tree, "LuzVermelhaFrutos", new Vector3(0, 5.2f, 1.2f), new Color(1.0f, 0.18f, 0.28f), 1.45f, 7.5f);
    }

    private void BuildShadowPuddleCreature(Vector3 pos)
    {
        var g = CreateGroup("CriaturaPoca", pos);
        var darkMat = new StandardMaterial3D { AlbedoColor = new Color(0.03f, 0.04f, 0.08f), Roughness = 0.9f };
        var eyeMat = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.0f, 0.96f, 0.88f), 3.4f);
        AddMesh(g, "Cabeca", new SphereMesh { Radius = 0.28f, Height = 0.52f, RadialSegments = 8, Rings = 5 }, darkMat, Vector3.Zero);
        AddMesh(g, "OlhoEsq", new SphereMesh { Radius = 0.045f, Height = 0.09f, RadialSegments = 6, Rings = 4 }, eyeMat, new Vector3(-0.08f, 0.06f, 0.24f), castShadow: false);
        AddMesh(g, "OlhoDir", new SphereMesh { Radius = 0.045f, Height = 0.09f, RadialSegments = 6, Rings = 4 }, eyeMat, new Vector3(0.08f, 0.06f, 0.24f), castShadow: false);
        _animatedNodes.Add((g, pos.Y, 2.2f, pos.X));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // ÁREA 3: PRAÇA DA SUDENE — PRIORIDADE MÁXIMA (Caixa d'Água 6 Pilares + Cratera Ciano)
    // ══════════════════════════════════════════════════════════════════════════

    private void BuildArea03_PracaSudene()
    {
        var matConcretoSudene = ProceduralPixelTextureFactory.RebocoDescascado(new Color(0.32f, 0.40f, 0.42f), new Vector3(6, 5, 1));
        var matConcretoTorre = ProceduralPixelTextureFactory.RebocoDescascado(new Color(0.28f, 0.44f, 0.44f), new Vector3(3, 2, 1));
        var matGosmaRoxa = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.68f, 0.16f, 1.0f), 3.0f);
        var matCianoAbissal = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.0f, 0.9608f, 0.8314f), 3.4f);
        var matPocoNegro = new StandardMaterial3D { AlbedoColor = new Color(0.01f, 0.015f, 0.03f), Roughness = 1.0f };
        var matGrafiti = ProceduralPixelTextureFactory.ConcretoGrafitado(new Vector3(2, 2, 1));
        var matFerroEnferrujado = PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.42f, 0.26f, 0.18f));
        var matLimoVerde = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.18f, 0.82f, 0.34f), 1.2f);
        var matRaiz = ProceduralPixelTextureFactory.CascaMangueComVeias(new Color(0.10f, 0.56f, 0.42f));

        // Chão de placas rachadas de concreto (caminhável de ponta a ponta)
        AddWalkableFloor("PisoSudene", new Vector3(24.4f, 0.4f, 16.4f), new Vector3(0, -0.2f, 0), matConcretoSudene);

        // ── MARCO PRINCIPAL AO FUNDO: CAIXA D'ÁGUA DA SUDENE (6 PILARES + GOSMA ROXA) ──
        var torre = CreateGroup("CaixaDAguaSudene", new Vector3(0.0f, 0.0f, -7.8f));

        // 6 pilares verticais em hexágono + tubo central
        const float pillarRadius = 1.65f;
        for (int i = 0; i < 6; i++)
        {
            float ang = i * Mathf.Pi / 3.0f + Mathf.Pi / 6.0f;
            float px = Mathf.Cos(ang) * pillarRadius;
            float pz = Mathf.Sin(ang) * pillarRadius;
            AddMesh(torre, $"Pilar_{i}", new BoxMesh { Size = new Vector3(0.34f, 6.2f, 0.34f) }, matConcretoTorre, new Vector3(px, 3.1f, pz));
        }
        AddMesh(torre, "TuboCentral", new CylinderMesh { TopRadius = 0.24f, BottomRadius = 0.28f, Height = 6.2f, RadialSegments = 8 }, matConcretoTorre, new Vector3(0, 3.1f, 0));

        // 2 vigas circulares horizontais interligando os 6 pilares
        AddMesh(torre, "VigaAnel_1", new TorusMesh { InnerRadius = 1.48f, OuterRadius = 1.82f, Rings = 12, RingSegments = 6 }, matConcretoTorre, new Vector3(0, 2.2f, 0));
        AddMesh(torre, "VigaAnel_2", new TorusMesh { InnerRadius = 1.48f, OuterRadius = 1.82f, Rings = 12, RingSegments = 6 }, matConcretoTorre, new Vector3(0, 4.3f, 0));

        // Escada metálica lateral subindo pelo pilar esquerdo
        AddMesh(torre, "EscadaTrilho1", new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 6.2f, RadialSegments = 6 }, matFerroEnferrujado, new Vector3(-1.82f, 3.1f, 0.45f));
        AddMesh(torre, "EscadaTrilho2", new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 6.2f, RadialSegments = 6 }, matFerroEnferrujado, new Vector3(-1.82f, 3.1f, 0.85f));
        for (int deg = 0; deg < 14; deg++)
        {
            AddMesh(torre, $"EscadaDegrau_{deg}", new BoxMesh { Size = new Vector3(0.05f, 0.05f, 0.44f) }, matFerroEnferrujado, new Vector3(-1.82f, 0.5f + deg * 0.42f, 0.65f));
        }

        // Reservatório cilíndrico elevado + base cônica + tampa + para-raios
        AddMesh(torre, "ReservatorioFunil", new CylinderMesh { TopRadius = 2.48f, BottomRadius = 1.88f, Height = 0.85f, RadialSegments = 14 }, matConcretoTorre, new Vector3(0, 6.45f, 0));
        AddMesh(torre, "ReservatorioCorpo", new CylinderMesh { TopRadius = 2.52f, BottomRadius = 2.48f, Height = 2.65f, RadialSegments = 14 }, matConcretoTorre, new Vector3(0, 8.15f, 0));
        AddMesh(torre, "ReservatorioTopo", new CylinderMesh { TopRadius = 2.25f, BottomRadius = 2.62f, Height = 0.42f, RadialSegments = 14 }, matConcretoTorre, new Vector3(0, 9.62f, 0));
        AddMesh(torre, "ParaRaios", new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.07f, Height = 0.95f, RadialSegments = 6 }, matFerroEnferrujado, new Vector3(0, 10.2f, 0));

        // Gosma roxa bioluminescente escorrendo do topo do reservatório pelos pilares até o chão
        AddMesh(torre, "AnelGosmaTopo", new TorusMesh { InnerRadius = 2.38f, OuterRadius = 2.62f, Rings = 14, RingSegments = 6 }, matGosmaRoxa, new Vector3(0, 9.42f, 0), castShadow: false);
        AddMesh(torre, "AnelGosmaBase", new TorusMesh { InnerRadius = 2.26f, OuterRadius = 2.54f, Rings = 14, RingSegments = 6 }, matGosmaRoxa, new Vector3(0, 6.72f, 0), castShadow: false);

        Vector3[] oozeStreams =
        {
            new(-1.15f, 7.6f, 2.30f), new(0.85f, 7.2f, 2.38f), new(1.95f, 7.5f, 1.48f),
            new(-1.42f, 3.2f, 0.92f), new(0.95f, 2.6f, 1.44f), new(0.15f, 1.4f, 0.35f)
        };
        float[] oozeHeights = { 3.2f, 3.8f, 3.0f, 5.8f, 5.2f, 2.8f };
        for (int i = 0; i < oozeStreams.Length; i++)
        {
            AddMesh(torre, $"GosmaRoxaStream_{i}",
                new CylinderMesh { TopRadius = 0.14f, BottomRadius = 0.09f, Height = oozeHeights[i], RadialSegments = 7 },
                matGosmaRoxa, oozeStreams[i], castShadow: false);
        }
        AddLight(torre, "LuzGosmaTorreTopo", new Vector3(0, 7.4f, 2.8f), new Color(0.72f, 0.22f, 1.0f), 2.8f, 11.0f);
        AddLight(torre, "LuzGosmaTorreBase", new Vector3(0, 1.8f, 1.8f), new Color(0.66f, 0.18f, 1.0f), 2.0f, 7.5f);

        // ── MARCO CENTRAL NO CHÃO: CRATERA ABISSAL CIANO (#00F5D4) ────────────
        var cratera = CreateGroup("CrateraAbissalCiano", new Vector3(0.0f, 0.0f, 0.8f));

        // Buraco escuro abissal + anel interno brilhante ciano
        AddMesh(cratera, "AbismoCore", new CylinderMesh { TopRadius = 1.95f, BottomRadius = 1.65f, Height = 0.04f, RadialSegments = 14 }, matPocoNegro, new Vector3(0, 0.02f, 0), castShadow: false);
        AddMesh(cratera, "BordaLuzCiano", new TorusMesh { InnerRadius = 1.80f, OuterRadius = 2.18f, Rings = 14, RingSegments = 6 }, matCianoAbissal, new Vector3(0, 0.04f, 0), castShadow: false);

        // 12 placas de concreto rachadas inclinadas ao redor da borda da cratera + 10 fissuras emissivas ciano irradiando
        for (int i = 0; i < 12; i++)
        {
            float a = i * (Mathf.Tau / 12.0f);
            float dist = 2.35f + (i % 3) * 0.22f;
            var slabPos = new Vector3(Mathf.Cos(a) * dist, 0.10f, Mathf.Sin(a) * dist * 0.78f);
            AddMesh(cratera, $"PlacaCratera_{i}",
                new BoxMesh { Size = new Vector3(0.95f, 0.16f, 0.72f) },
                matConcretoSudene,
                slabPos,
                new Vector3(Mathf.Sin(a) * 0.24f, -a, -Mathf.Cos(a) * 0.24f));

            // Fissura luminosa ciano saindo da borda
            float fissLen = 1.6f + (i % 3) * 0.55f;
            var fissPos = new Vector3(Mathf.Cos(a) * (2.2f + fissLen * 0.45f), 0.03f, Mathf.Sin(a) * (1.8f + fissLen * 0.35f));
            AddMesh(cratera, $"FissuraCiano_{i}",
                new BoxMesh { Size = new Vector3(fissLen, 0.025f, 0.11f) },
                matCianoAbissal, fissPos, new Vector3(0, -a, 0), castShadow: false);
        }

        // Névoa ciano subindo de dentro do buraco + OmniLight3D ciano intensa
        var fogCiano = PixelArtTextureFactory.CreateMangueFogMaterial(0.68f);
        if (fogCiano != null)
        {
            fogCiano.SetShaderParameter("color_purple", new Color(0.0f, 0.58f, 0.62f, 1.0f));
            fogCiano.SetShaderParameter("color_cyan", new Color(0.0f, 0.98f, 0.86f, 1.0f));
            AddMesh(cratera, "NevoaCratera", new PlaneMesh { Size = new Vector2(5.4f, 4.2f) }, fogCiano, new Vector3(0, 0.26f, 0), castShadow: false);
        }
        AddLight(cratera, "LuzAbissalCiano", new Vector3(0, 1.15f, 0), new Color(0.0f, 0.9608f, 0.8314f), 3.6f, 11.5f);

        // ── PROPS ESQUERDA: 2 MINI-RAMPAS DE SKATE (QUARTER-PIPES) + ÁRVORES ──
        BuildQuarterPipe(new Vector3(-7.6f, 0, -4.1f), 0.18f, matGrafiti, matFerroEnferrujado);
        BuildQuarterPipe(new Vector3(-4.2f, 0, -4.9f), -0.10f, matGrafiti, matFerroEnferrujado);
        BuildSudeneMangroveTree(new Vector3(-10.2f, 0, -2.6f), 1.25f, matRaiz);
        BuildSudeneMangroveTree(new Vector3(-3.0f, 0, -6.4f), 0.85f, matRaiz);

        // ── PROPS DIREITA: BALANÇO DE PARQUINHO ENFERRUJADO + BARRAS DE GINÁSTICA ──
        BuildRustedSwingSet(new Vector3(6.4f, 0, -4.3f), matFerroEnferrujado, matLimoVerde);
        BuildGymBars(new Vector3(9.1f, 0, -1.2f), matFerroEnferrujado, matLimoVerde);
        BuildSudeneMangroveTree(new Vector3(10.2f, 0, -2.4f), 1.22f, matRaiz);
        BuildSudeneMangroveTree(new Vector3(3.4f, 0, -6.2f), 0.88f, matRaiz);

        // Céu noturno com nuvens turbulentas verde-tóxico e roxo + cinturão de mangue ao fundo
        AddHorizonSky("Floresta",
            new Color(0.06f, 0.04f, 0.18f),   // Roxo abissal
            new Color(0.24f, 0.14f, 0.44f),   // Nuvens roxas
            new Color(0.08f, 0.62f, 0.40f),   // Nuvens verde-tóxico!
            false);
    }

    private void BuildQuarterPipe(Vector3 pos, float rotY, Material concreteMat, Material railMat)
    {
        var qp = CreateGroup("QuarterPipeSudene", pos);
        qp.Rotation = new Vector3(0, rotY, 0);
        AddMesh(qp, "BlocoTraseiro", new BoxMesh { Size = new Vector3(2.5f, 1.75f, 1.4f) }, concreteMat, new Vector3(0, 0.875f, -0.7f));
        AddMesh(qp, "RampaInclinada", new BoxMesh { Size = new Vector3(2.5f, 0.24f, 2.35f) }, concreteMat, new Vector3(0, 0.88f, 0.62f), new Vector3(0.68f, 0, 0));
        // Guarda-corpo superior
        AddMesh(qp, "RailTopo", new BoxMesh { Size = new Vector3(2.45f, 0.07f, 0.07f) }, railMat, new Vector3(0, 2.45f, -1.28f));
        for (int i = -1; i <= 1; i++)
            AddMesh(qp, $"RailPoste_{i}", new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.035f, Height = 0.72f, RadialSegments = 6 }, railMat, new Vector3(i * 1.15f, 2.10f, -1.28f));
    }

    private void BuildRustedSwingSet(Vector3 pos, Material ironMat, Material mossMat)
    {
        var sw = CreateGroup("BalancoParquinho", pos);
        sw.Rotation = new Vector3(0, -0.22f, 0);
        // Travessa superior + pernas em A
        AddMesh(sw, "VigaTopo", new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.07f, Height = 4.4f, RadialSegments = 6 }, ironMat, new Vector3(0, 2.55f, 0), new Vector3(0, 0, Mathf.Pi * 0.5f));
        float[] legXs = { -2.0f, 0.0f, 2.0f };
        for (int i = 0; i < legXs.Length; i++)
        {
            AddMesh(sw, $"PernaF_{i}", new CylinderMesh { TopRadius = 0.055f, BottomRadius = 0.065f, Height = 2.85f, RadialSegments = 6 }, ironMat, new Vector3(legXs[i], 1.32f, 0.55f), new Vector3(-0.38f, 0, 0));
            AddMesh(sw, $"PernaB_{i}", new CylinderMesh { TopRadius = 0.055f, BottomRadius = 0.065f, Height = 2.85f, RadialSegments = 6 }, ironMat, new Vector3(legXs[i], 1.32f, -0.55f), new Vector3(0.38f, 0, 0));
        }
        // Correntes e assentos enferrujados + cipós/limo verde-ciano pendurados
        float[] seatXs = { -1.0f, 1.0f };
        for (int i = 0; i < seatXs.Length; i++)
        {
            AddMesh(sw, $"CorrenteE_{i}", new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.02f, Height = 1.75f, RadialSegments = 5 }, ironMat, new Vector3(seatXs[i] - 0.25f, 1.65f, 0));
            AddMesh(sw, $"CorrenteD_{i}", new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.02f, Height = 1.75f, RadialSegments = 5 }, ironMat, new Vector3(seatXs[i] + 0.25f, 1.65f, 0));
            AddMesh(sw, $"Assento_{i}", new BoxMesh { Size = new Vector3(0.65f, 0.07f, 0.24f) }, ironMat, new Vector3(seatXs[i], 0.78f, 0), new Vector3(0.12f, 0, i == 0 ? 0.14f : -0.10f));
            AddMesh(sw, $"LimoCipo_{i}", new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.02f, Height = 1.35f, RadialSegments = 5 }, mossMat, new Vector3(seatXs[i] + 0.45f, 1.88f, 0.08f), castShadow: false);
        }
    }

    private void BuildGymBars(Vector3 pos, Material ironMat, Material mossMat)
    {
        var gym = CreateGroup("BarrasGinastica", pos);
        AddMesh(gym, "P1", new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.06f, Height = 1.85f, RadialSegments = 6 }, ironMat, new Vector3(-0.6f, 0.92f, 0), new Vector3(0, 0, 0.08f));
        AddMesh(gym, "P2", new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.06f, Height = 1.55f, RadialSegments = 6 }, ironMat, new Vector3(0.6f, 0.78f, 0.2f), new Vector3(0, 0, -0.12f));
        AddMesh(gym, "Barra", new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.04f, Height = 1.35f, RadialSegments = 6 }, ironMat, new Vector3(0, 1.68f, 0.1f), new Vector3(0, 0, Mathf.Pi * 0.5f + 0.14f));
        AddMesh(gym, "MusgoBarra", new SphereMesh { Radius = 0.22f, Height = 0.20f, RadialSegments = 7, Rings = 4 }, mossMat, new Vector3(0.25f, 1.60f, 0.12f), castShadow: false);
    }

    private void BuildSudeneMangroveTree(Vector3 pos, float scale, Material barkMat)
    {
        var t = CreateGroup("ArvoreSudene", pos);
        t.Scale = Vector3.One * scale;
        AddMesh(t, "Tronco", new CylinderMesh { TopRadius = 0.22f, BottomRadius = 0.52f, Height = 4.2f, RadialSegments = 7 }, barkMat, new Vector3(0, 2.1f, 0), new Vector3(0, 0, 0.10f));
        AddMesh(t, "Raiz1", new CylinderMesh { TopRadius = 0.10f, BottomRadius = 0.22f, Height = 2.4f, RadialSegments = 6 }, barkMat, new Vector3(0.9f, 0.85f, 0.4f), new Vector3(0.2f, 0, -0.68f));
        AddMesh(t, "Raiz2", new CylinderMesh { TopRadius = 0.10f, BottomRadius = 0.22f, Height = 2.2f, RadialSegments = 6 }, barkMat, new Vector3(-0.8f, 0.75f, 0.5f), new Vector3(0.18f, 0, 0.65f));
        var foliageTex = ProceduralPixelTextureFactory.GetMangueFoliageTexture(new Color(0.06f, 0.20f, 0.18f), new Color(0.14f, 0.48f, 0.34f));
        var swayMat = PixelArtTextureFactory.CreateWindSwayFoliageMaterial(foliageTex, 0.14f);
        if (swayMat != null)
        {
            AddMesh(t, "Copa", new QuadMesh { Size = new Vector2(3.6f, 2.4f) }, swayMat, new Vector3(0, 4.4f, 0.2f), castShadow: false);
        }
    }

    // ══════════════════════════════════════════════════════════════════════════
    // ÁREA 4: AVENIDA RECIFE (Pista Alagada Verde-Ácido + Ônibus RECIFE + SESI)
    // ══════════════════════════════════════════════════════════════════════════

    private void BuildArea04_AvRecife()
    {
        var matAsfaltoFaixa = ProceduralPixelTextureFactory.AsfaltoRachado(new Vector3(5, 3, 1), faixaAmarela: true, faixaBranca: true);
        var matCanteiro = ProceduralPixelTextureFactory.CalcadaPedraPortuguesa(new Vector3(6, 1, 1));
        var matTentaculo = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.16f, 0.88f, 0.24f), 1.6f);
        var matFerro = PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.32f, 0.34f, 0.40f));

        // Base de colisão plana caminhável + lâmina gigante de lodo verde-ácido neon (#39FF14)
        AddWalkableFloor("BaseColAvRecife", new Vector3(24.4f, 0.4f, 16.4f), new Vector3(0, -0.2f, 0), matAsfaltoFaixa);

        var sludgeMat = PixelArtTextureFactory.CreateWaterReflectionMaterial(
            deepColor: new Color(0.02f, 0.10f, 0.04f),
            shallowColor: new Color(0.06f, 0.46f, 0.14f),
            sheenColor: new Color(0.2235f, 1.0f, 0.0784f), // #39FF14 verde-ácido neon!
            emissionIntensity: 0.36f,
            pixelGrid: 120.0f);
        if (sludgeMat != null)
        {
            AddMesh("LodoVerdeAcidoAvRecife", new PlaneMesh { Size = new Vector2(32.0f, 24.0f) }, sludgeMat, new Vector3(0, 0.015f, -1.5f), castShadow: false);
        }

        // Pista central semi-submersa com canteiro central e faixas amarelas/brancas
        AddMesh("PistaNorte", new BoxMesh { Size = new Vector3(19.5f, 0.08f, 2.8f) }, matAsfaltoFaixa, new Vector3(0, 0.03f, -1.0f));
        AddMesh("CanteiroCentral", new BoxMesh { Size = new Vector3(19.5f, 0.14f, 0.85f) }, matCanteiro, new Vector3(0, 0.06f, 0.85f));
        AddMesh("PistaSul", new BoxMesh { Size = new Vector3(19.5f, 0.08f, 2.8f) }, matAsfaltoFaixa, new Vector3(0, 0.03f, 2.7f));

        // ── ÔNIBUS URBANO LARANJA E BRANCO ("RECIFE") PRESO POR TENTÁCULOS ────
        var bus = CreateGroup("OnibusRecife", new Vector3(4.2f, 0.02f, -4.8f));
        bus.Rotation = new Vector3(0.04f, -0.26f, -0.05f);
        var matBusLaranja = ProceduralPixelTextureFactory.ChapaContainerMaritimo(new Color(0.92f, 0.38f, 0.10f));
        var matBusBranco = ProceduralPixelTextureFactory.RebocoDescascado(new Color(0.88f, 0.88f, 0.92f), Vector3.One);
        var matVidro = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.10f, 0.32f, 0.42f), 0.7f);
        var matFarol = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.88f, 0.40f), 3.0f);

        AddMesh(bus, "BusBaseLaranja", new BoxMesh { Size = new Vector3(5.6f, 1.25f, 2.2f) }, matBusLaranja, new Vector3(0, 0.72f, 0));
        AddMesh(bus, "BusTopoBranco", new BoxMesh { Size = new Vector3(5.55f, 1.05f, 2.15f) }, matBusBranco, new Vector3(0, 1.82f, 0));
        AddMesh(bus, "BusJanelas", new BoxMesh { Size = new Vector3(5.1f, 0.68f, 2.24f) }, matVidro, new Vector3(0, 1.72f, 0));
        AddMesh(bus, "BusFarol1", new BoxMesh { Size = new Vector3(0.14f, 0.24f, 0.34f) }, matFarol, new Vector3(-2.82f, 0.65f, -0.68f));
        AddMesh(bus, "BusFarol2", new BoxMesh { Size = new Vector3(0.14f, 0.24f, 0.34f) }, matFarol, new Vector3(-2.82f, 0.65f, 0.68f));
        AddLabel(bus, "RECIFE", new Vector3(-2.85f, 2.12f, 0), new Color(1.0f, 0.62f, 0.18f), new Color(0.05f, 0.02f, 0.06f), 30, rotY: -Mathf.Pi * 0.5f);
        AddLabel(bus, "RECIFE • IPSEP", new Vector3(0, 1.05f, 1.14f), new Color(1.0f, 0.95f, 0.85f), new Color(0.32f, 0.10f, 0.04f), 26);

        // Tentáculos verdes envolvendo o ônibus
        AddMesh(bus, "Tentaculo1", new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.18f, Height = 2.9f, RadialSegments = 7 }, matTentaculo, new Vector3(-0.9f, 1.45f, 1.25f), new Vector3(0.18f, 0, 0.32f));
        AddMesh(bus, "Tentaculo2", new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.16f, Height = 3.1f, RadialSegments = 7 }, matTentaculo, new Vector3(1.2f, 1.55f, 1.15f), new Vector3(-0.20f, 0, -0.28f));

        // ── 4 CARROS ILHADOS COM PARASITAS DE OLHOS CIANOS NO TETO ────────────
        BuildStrandedCar(new Vector3(-5.8f, 0.02f, -4.4f), 0.22f, new Color(0.76f, 0.78f, 0.82f));  // Prata
        BuildStrandedCar(new Vector3(-9.2f, 0.02f, 4.9f), -0.18f, new Color(0.92f, 0.76f, 0.16f));  // Amarelo
        BuildStrandedCar(new Vector3(9.4f, 0.02f, -3.2f), -0.35f, new Color(0.86f, 0.88f, 0.90f));  // Branco
        BuildStrandedCar(new Vector3(-1.4f, 0.02f, -7.2f), 0.08f, new Color(0.42f, 0.45f, 0.50f));  // Cinza (fundo)

        // ── SEMÁFORO VERMELHO, PLACA PROIBIDO ESTACIONAR (E) E SESI ESPERANÇA ─
        var semaforo = CreateGroup("SemaforoAvRecife", new Vector3(-7.4f, 0, -3.4f));
        AddMesh(semaforo, "Poste", new CylinderMesh { TopRadius = 0.09f, BottomRadius = 0.12f, Height = 4.6f, RadialSegments = 7 }, matFerro, new Vector3(0, 2.3f, 0));
        AddMesh(semaforo, "Braco", new BoxMesh { Size = new Vector3(1.8f, 0.12f, 0.12f) }, matFerro, new Vector3(0.85f, 4.3f, 0));
        AddMesh(semaforo, "Caixa", new BoxMesh { Size = new Vector3(0.36f, 0.95f, 0.34f) }, new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.08f, 0.12f) }, new Vector3(1.55f, 4.05f, 0.08f));
        AddMesh(semaforo, "LuzVermelha", new SphereMesh { Radius = 0.13f, Height = 0.26f, RadialSegments = 8, Rings = 5 },
            PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.10f, 0.10f), 4.0f),
            new Vector3(1.55f, 4.32f, 0.24f), castShadow: false);
        AddLight(semaforo, "OmniVermelho", new Vector3(1.55f, 4.2f, 0.8f), new Color(1.0f, 0.14f, 0.14f), 2.4f, 8.5f);

        // Placa de Proibido Estacionar (E) na borda direita
        var placaE = CreateGroup("PlacaProibidoEstacionar", new Vector3(7.6f, 0, 4.6f));
        AddMesh(placaE, "Haste", new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.04f, Height = 1.95f, RadialSegments = 6 }, matFerro, new Vector3(0, 0.98f, 0));
        AddMesh(placaE, "DiscoE", new QuadMesh { Size = new Vector2(0.68f, 0.68f) }, CreateNoParkingSignMaterial(), new Vector3(0, 1.88f, 0.06f), castShadow: false);

        // Fachada comercial verde-clara "SESI Esperança" à direita + Posto alagado à esquerda
        var sesi = CreateGroup("FachadaSesiEsperanca", new Vector3(9.4f, 0, -7.2f));
        AddMesh(sesi, "ParedeSesi", new BoxMesh { Size = new Vector3(5.8f, 4.4f, 2.8f) },
            ProceduralPixelTextureFactory.RebocoDescascado(new Color(0.46f, 0.72f, 0.56f), new Vector3(3, 2, 1)),
            new Vector3(0, 2.2f, 0));
        AddMesh(sesi, "PortaSesi", new BoxMesh { Size = new Vector3(2.4f, 2.2f, 0.2f) },
            ProceduralPixelTextureFactory.PortaEnrolarMetalica(new Color(0.22f, 0.28f, 0.30f)),
            new Vector3(0, 1.1f, 1.42f));
        AddLabel(sesi, "SESI Esperança", new Vector3(0, 3.45f, 1.52f), new Color(0.95f, 0.98f, 0.92f), new Color(0.08f, 0.28f, 0.18f), 34);

        var posto = CreateGroup("PostoAlagadoEsq", new Vector3(-9.4f, 0, -6.8f));
        AddMesh(posto, "Marquise", new BoxMesh { Size = new Vector3(5.6f, 0.45f, 3.6f) }, ProceduralPixelTextureFactory.ChapaContainerMaritimo(new Color(0.18f, 0.44f, 0.68f)), new Vector3(0, 3.65f, 0));
        AddMesh(posto, "PilarPosto1", new BoxMesh { Size = new Vector3(0.36f, 3.6f, 0.36f) }, matCanteiro, new Vector3(-2.0f, 1.8f, 1.1f));
        AddMesh(posto, "PilarPosto2", new BoxMesh { Size = new Vector3(0.36f, 3.6f, 0.36f) }, matCanteiro, new Vector3(2.0f, 1.8f, 1.1f));

        // Emaranhado de fios caídos cruzando a Avenida Recife pingando lodo
        var wireMat = new StandardMaterial3D { AlbedoColor = new Color(0.05f, 0.06f, 0.08f), Roughness = 0.7f };
        ModularPropStylizer.AddCatenaryCurve(this, new Vector3(-9.0f, 4.6f, -3.4f), new Vector3(9.2f, 4.5f, -3.6f), 1.35f, 0.032f, wireMat, 10);
        ModularPropStylizer.AddCatenaryCurve(this, new Vector3(-9.0f, 4.2f, -3.2f), new Vector3(9.2f, 4.1f, -3.4f), 1.75f, 0.028f, wireMat, 10);
        ModularPropStylizer.AddCatenaryCurve(this, new Vector3(-7.4f, 4.4f, -3.4f), new Vector3(-4.2f, 1.1f, -3.8f), 0.55f, 0.026f, matTentaculo, 7);

        // Horizonte: Vórtice cósmico roxo gigante com raios engolindo o final da Avenida Recife
        AddHorizonSky("Urbano", new Color(0.12f, 0.02f, 0.26f), new Color(0.68f, 0.24f, 0.94f), new Color(0.0f, 0.92f, 0.84f), true);
    }

    private void BuildStrandedCar(Vector3 pos, float rotY, Color carColor)
    {
        var car = CreateGroup("CarroIlhado", pos);
        car.Rotation = new Vector3(0.06f, rotY, -0.05f);
        var bodyMat = ProceduralPixelTextureFactory.ChapaContainerMaritimo(carColor);
        var glassMat = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.10f, 0.28f, 0.38f), 0.5f);
        var paraMat = new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.06f, 0.14f), Roughness = 0.8f };
        var eyeMat = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.0f, 0.96f, 0.88f), 3.6f);

        AddMesh(car, "Chassi", new BoxMesh { Size = new Vector3(2.65f, 0.72f, 1.38f) }, bodyMat, new Vector3(0, 0.38f, 0));
        AddMesh(car, "Cabine", new BoxMesh { Size = new Vector3(1.45f, 0.54f, 1.24f) }, bodyMat, new Vector3(-0.1f, 0.96f, 0));
        AddMesh(car, "Vidro", new BoxMesh { Size = new Vector3(1.25f, 0.36f, 1.28f) }, glassMat, new Vector3(-0.1f, 0.98f, 0));

        // Parasita sombrio com olhos cianos no teto do carro
        AddMesh(car, "Parasita", new SphereMesh { Radius = 0.24f, Height = 0.34f, RadialSegments = 7, Rings = 4 }, paraMat, new Vector3(0.05f, 1.36f, 0));
        AddMesh(car, "ParaOlho1", new SphereMesh { Radius = 0.04f, Height = 0.08f, RadialSegments = 6, Rings = 4 }, eyeMat, new Vector3(-0.07f, 1.40f, 0.22f), castShadow: false);
        AddMesh(car, "ParaOlho2", new SphereMesh { Radius = 0.04f, Height = 0.08f, RadialSegments = 6, Rings = 4 }, eyeMat, new Vector3(0.12f, 1.40f, 0.22f), castShadow: false);
    }

    // ── Texturas Pixel-Art Dedicadas (Grafites Boqueirão & Placa E Av. Recife) ─

    private static StandardMaterial3D CreateCryingMasksGraffitiMaterial()
    {
        const int W = 48, H = 56;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                Color c = new(0.26f, 0.32f, 0.34f); // Concreto base

                // Máscara superior (rosto teatral chorando tinta preta)
                int dx1 = x - 24, dy1 = y - 18;
                if (dx1 * dx1 * 1.3f + dy1 * dy1 < 150)
                {
                    c = new Color(0.76f, 0.78f, 0.72f);
                    // Olhos chorando tinta preta
                    if ((Math.Abs(dx1 + 5) <= 2 || Math.Abs(dx1 - 5) <= 2) && dy1 >= -3 && dy1 <= 14)
                        c = new Color(0.04f, 0.04f, 0.09f);
                    // Boca triste
                    if (Math.Abs(dx1) <= 4 && Math.Abs(dy1 - 7) <= 1)
                        c = new Color(0.06f, 0.04f, 0.10f);
                }

                // Duas máscaras inferiores com olhos cianos luminosos
                int dx2 = x - 14, dy2 = y - 40;
                int dx3 = x - 34, dy3 = y - 40;
                if (dx2 * dx2 + dy2 * dy2 < 110 || dx3 * dx3 + dy3 * dy3 < 110)
                {
                    c = new Color(0.32f, 0.56f, 0.54f);
                    if ((Math.Abs(dx2 + 3) <= 1 || Math.Abs(dx2 - 3) <= 1) && Math.Abs(dy2 + 2) <= 1)
                        c = new Color(0.0f, 0.96f, 0.88f);
                    if ((Math.Abs(dx3 + 3) <= 1 || Math.Abs(dx3 - 3) <= 1) && Math.Abs(dy3 + 2) <= 1)
                        c = new Color(0.0f, 0.96f, 0.88f);
                    if ((Math.Abs(dx2) <= 3 && dy2 >= 3 && dy2 <= 8) || (Math.Abs(dx3) <= 3 && dy3 >= 3 && dy3 <= 8))
                        c = new Color(0.04f, 0.04f, 0.09f);
                }

                img.SetPixel(x, y, c);
            }
        }

        return new StandardMaterial3D
        {
            AlbedoTexture = ImageTexture.CreateFromImage(img),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Roughness = 0.84f
        };
    }

    private static StandardMaterial3D CreateCyanSkullGraffitiMaterial()
    {
        const int W = 48, H = 56;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                Color c = new(0.28f, 0.34f, 0.36f);
                int dx = x - 26, dy = y - 20;

                // Crânio branco pixelado
                bool cranium = dx * dx + dy * dy < 145;
                bool jaw = Math.Abs(dx) <= 7 && dy is >= 7 and <= 15;
                if (cranium || jaw)
                {
                    c = new Color(0.86f, 0.90f, 0.88f);
                    // Olhos cianos brilhantes
                    if ((Math.Abs(dx + 5) <= 2 || Math.Abs(dx - 5) <= 2) && Math.Abs(dy + 1) <= 2)
                        c = new Color(0.0f, 0.98f, 0.90f);
                    // Nariz e dentes
                    if (Math.Abs(dx) <= 1 && dy is >= 3 and <= 6)
                        c = new Color(0.06f, 0.06f, 0.12f);
                    if (dy is >= 10 and <= 14 && (dx % 3 == 0))
                        c = new Color(0.06f, 0.06f, 0.12f);
                }

                // Tag colorido abaixo ("HARMONIA")
                if (y is >= 40 and <= 49 && x is >= 6 and <= 42 && ((x + y) % 4 != 0))
                {
                    c = y < 44 ? new Color(0.95f, 0.82f, 0.18f) : new Color(0.0f, 0.92f, 0.82f);
                }

                img.SetPixel(x, y, c);
            }
        }

        return new StandardMaterial3D
        {
            AlbedoTexture = ImageTexture.CreateFromImage(img),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Roughness = 0.82f,
            EmissionEnabled = true,
            Emission = new Color(0.0f, 0.45f, 0.45f),
            EmissionEnergyMultiplier = 0.22f
        };
    }

    private static StandardMaterial3D CreateNoParkingSignMaterial()
    {
        const int S = 32;
        var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float d = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f));
                if (d > 15.0f)
                {
                    img.SetPixel(x, y, new Color(0, 0, 0, 0));
                    continue;
                }

                Color c = d > 11.2f ? new Color(0.88f, 0.12f, 0.14f) : new Color(0.94f, 0.95f, 0.96f);
                // Letra "E" preta no centro
                bool isE = (x is >= 11 and <= 13 && y is >= 9 and <= 22)
                        || (x is >= 11 and <= 20 && (y is 9 or 10 or 15 or 16 or 21 or 22));
                if (isE) c = new Color(0.08f, 0.08f, 0.12f);
                // Faixa diagonal vermelha de proibido
                if (Math.Abs(x - y) <= 2 && d <= 14.5f) c = new Color(0.88f, 0.12f, 0.14f);

                img.SetPixel(x, y, c);
            }
        }

        return new StandardMaterial3D
        {
            AlbedoTexture = ImageTexture.CreateFromImage(img),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor,
            AlphaScissorThreshold = 0.5f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
    }

    // ── Helpers Comuns ────────────────────────────────────────────────────────

    private void AddHorizonSky(string preset, Color abyss, Color mid, Color accent, bool lightning)
    {
        var skyMat = PixelArtTextureFactory.CreateCosmicVortexSkyMaterial(abyss, mid, accent, lightning);
        if (skyMat != null)
        {
            AddMesh("SkyVortexBackdrop", new QuadMesh { Size = new Vector2(56.0f, 24.0f) }, skyMat, new Vector3(0, 8.2f, -15.6f), castShadow: false);
        }

        var mistMat = PixelArtTextureFactory.CreateMangueFogMaterial(0.42f);
        if (mistMat != null)
        {
            AddMesh("MistBackdrop", new QuadMesh { Size = new Vector2(48.0f, 8.0f) }, mistMat, new Vector3(0, 2.6f, -12.2f), castShadow: false);
        }

        var skylineTex = ProceduralPixelTextureFactory.GetRecifeSkylineTexture(preset);
        var skySil = new StandardMaterial3D
        {
            AlbedoTexture = skylineTex,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor,
            AlphaScissorThreshold = 0.45f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        AddMesh("SkylineBackdrop", new QuadMesh { Size = new Vector2(46.0f, 11.5f) }, skySil, new Vector3(0, 4.4f, -11.0f), castShadow: false);
    }

    private void AddWalkableFloor(string name, Vector3 size, Vector3 pos, Material mat)
    {
        var body = new StaticBody3D { Name = name, Position = pos };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat });
        AddChild(body);
    }

    private Node3D CreateGroup(string name, Vector3 pos)
    {
        var g = new Node3D { Name = name, Position = pos };
        AddChild(g);
        return g;
    }

    private void AddMesh(string name, Mesh mesh, Material mat, Vector3 pos, Vector3? rot = null, bool castShadow = true)
        => AddMesh(this, name, mesh, mat, pos, rot, castShadow);

    private static void AddMesh(Node3D parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3? rot = null, bool castShadow = true)
    {
        parent.AddChild(new MeshInstance3D
        {
            Name = name,
            Mesh = mesh,
            MaterialOverride = mat,
            Position = pos,
            Rotation = rot ?? Vector3.Zero,
            CastShadow = castShadow
                ? GeometryInstance3D.ShadowCastingSetting.On
                : GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    private static void AddLabel(Node3D parent, string text, Vector3 pos, Color color, Color outline, int fontSize = 36, float rotY = 0f)
    {
        parent.AddChild(new Label3D
        {
            Text = text,
            Position = pos,
            Rotation = new Vector3(0, rotY, 0),
            Modulate = color,
            OutlineModulate = outline,
            FontSize = fontSize,
            OutlineSize = 8,
            PixelSize = 0.0085f
        });
    }

    private static OmniLight3D AddLight(Node3D parent, string name, Vector3 pos, Color color, float energy, float range)
    {
        var light = new OmniLight3D
        {
            Name = name,
            Position = pos,
            LightColor = color,
            LightEnergy = energy,
            OmniRange = range
        };
        parent.AddChild(light);
        return light;
    }

    private void AddMultiMesh(string name, Mesh mesh, Material mat, List<Transform3D> transforms, bool castShadow = true)
        => AddMultiMesh(this, name, mesh, mat, transforms, castShadow);

    private static void AddMultiMesh(Node3D parent, string name, Mesh mesh, Material mat, List<Transform3D> transforms, bool castShadow = true)
    {
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = transforms.Count
        };
        for (int i = 0; i < transforms.Count; i++)
            mm.SetInstanceTransform(i, transforms[i]);

        parent.AddChild(new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = mm,
            MaterialOverride = mat,
            CastShadow = castShadow
                ? GeometryInstance3D.ShadowCastingSetting.On
                : GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    private static Transform3D MakeXform(Vector3 pos, float rotX = 0f, float rotY = 0f, float rotZ = 0f, float scale = 1f)
    {
        var basis = Basis.FromEuler(new Vector3(rotX, rotY, rotZ)).Scaled(new Vector3(scale, scale, scale));
        return new Transform3D(basis, pos);
    }
}
