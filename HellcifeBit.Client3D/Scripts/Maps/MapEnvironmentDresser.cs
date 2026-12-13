using Godot;
using HellcifeBit.Client3D.Core;
using HellcifeBit.Client3D.Rendering;

namespace HellcifeBit.Client3D.Maps;

/// <summary>
/// Construtor de Level Dressing HD-2D & Micro-Props (usando materiais PBR em cache e MultiMeshInstance3D)
/// para cada um dos 6 mapas da campanha do Hellcife 3D.
/// Garante corredores centrais livres para navegação/combate (X em [-9, 9], Z em [-2.6, 4.6])
/// e bordas sul baixas (Z > 5.0) para jamais obstruir a CameraRig25D.
/// </summary>
public partial class MapEnvironmentDresser : Node3D
{
    private readonly List<(Node3D Node, float BaseY, float Speed, float Phase, float SpinSpeed)> _floatingProps = new();
    private ShaderMaterial? _afogadosWaterMat;
    private float _time;

    public void BuildForMap(int mapaIndex)
    {
        if (GetChildCount() > 0) return;

        switch (mapaIndex)
        {
            case 0: BuildIpsepDressing(); break;
            case 1: BuildIburaDressing(); break;
            case 2: BuildLagoaAracaDressing(); break;
            case 3: BuildAfogadosDressing(); break;
            case 4: BuildCaisEstelitaDressing(); break;
            case 5: BuildMuseuNordesteDressing(); break;
        }
    }

    public void OnStageChanged(int mapaIndex, int estagioIndex, bool ehSafeHub)
    {
        // Ativa redemoinho na lâmina d'água de Afogados no estágio final (Comportas Abissais)
        if (mapaIndex == 3 && _afogadosWaterMat != null)
        {
            _afogadosWaterMat.SetShaderParameter("whirlpool_strength", estagioIndex >= 4 ? 0.88f : 0.0f);
        }

        foreach (Node child in GetChildren())
        {
            if (child is not Node3D group) continue;
            string nome = group.Name.ToString();

            if (nome == "Dress_SafeHubOnly")
            {
                group.Visible = ehSafeHub;
            }
            else if (nome.StartsWith("Dress_Stage_", StringComparison.OrdinalIgnoreCase))
            {
                string sufixo = nome["Dress_Stage_".Length..];
                if (int.TryParse(sufixo, out int targetIdx))
                {
                    group.Visible = targetIdx == estagioIndex;
                }
            }
        }
    }

    public override void _Process(double delta)
    {
        if (_floatingProps.Count == 0) return;

        float dt = (float)delta;
        _time += dt;

        foreach (var item in _floatingProps)
        {
            if (!IsInstanceValid(item.Node)) continue;
            var pos = item.Node.Position;
            pos.Y = item.BaseY + Mathf.Sin(_time * item.Speed + item.Phase) * 0.16f;
            item.Node.Position = pos;
            if (Mathf.Abs(item.SpinSpeed) > 0.001f)
            {
                item.Node.RotateY(dt * item.SpinSpeed);
            }
        }
    }

    // ── MAPA 1: IPSEP (Oficina do Marquinhos, Boqueirão, Sudene, Av. Recife) ──

    private void BuildIpsepDressing()
    {
        var baseGroup = CreateGroup("Dress_Base");
        var matPneu = PixelArtTextureFactory.CreateTireRubberMaterial();
        var matCone = PixelArtTextureFactory.CreateConeMaterial();
        var matBarrilAzul = PixelArtTextureFactory.CreateMetalBarrelMaterial(new Color(0.14f, 0.42f, 0.70f));
        var matBarrilVerde = PixelArtTextureFactory.CreateMetalBarrelMaterial(new Color(0.20f, 0.50f, 0.30f));
        var matFerro = PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.36f, 0.38f, 0.44f));

        // 1. MultiMesh de Pilhas Assimétricas de Pneus (empilhados e tombados fora do corredor)
        var tireTransforms = new List<Transform3D>
        {
            // Pilha esquerda perto da Borracharia
            MakeXform(new Vector3(-9.6f, 0.18f, -3.5f)),
            MakeXform(new Vector3(-9.52f, 0.50f, -3.45f), rotY: 0.4f),
            MakeXform(new Vector3(-9.65f, 0.82f, -3.52f), rotY: -0.3f),
            MakeXform(new Vector3(-8.85f, 0.40f, -3.25f), rotX: 1.38f, rotZ: 0.45f), // Tombado
            // Pilha direita perto do Disque Águas
            MakeXform(new Vector3(9.4f, 0.18f, -3.6f)),
            MakeXform(new Vector3(9.46f, 0.50f, -3.55f), rotY: 0.9f),
            MakeXform(new Vector3(8.7f, 0.18f, -3.9f)),
            MakeXform(new Vector3(8.65f, 0.38f, -3.15f), rotX: 1.45f, rotZ: -0.35f),
            // Borda sul (baixa, não bloqueia câmera)
            MakeXform(new Vector3(-8.8f, 0.18f, 5.6f)),
            MakeXform(new Vector3(-8.1f, 0.18f, 5.8f)),
            MakeXform(new Vector3(8.4f, 0.18f, 5.5f)),
            MakeXform(new Vector3(7.7f, 0.36f, 5.75f), rotX: 1.42f, rotZ: 0.2f)
        };
        AddMultiMesh(baseGroup, "PneusMultiMesh",
            new TorusMesh { InnerRadius = 0.22f, OuterRadius = 0.46f, Rings = 10, RingSegments = 8 },
            matPneu, tireTransforms);

        // 2. MultiMesh de Engrenagens / Ferramentas metálicas espalhadas no asfalto
        var gearTransforms = new List<Transform3D>
        {
            MakeXform(new Vector3(-6.2f, 0.04f, -2.5f), rotY: 0.5f),
            MakeXform(new Vector3(-4.1f, 0.04f, -2.9f), rotY: 1.2f, scale: 0.8f),
            MakeXform(new Vector3(2.8f, 0.04f, -2.8f), rotY: 2.1f, scale: 1.15f),
            MakeXform(new Vector3(6.4f, 0.04f, -2.6f), rotY: 0.3f, scale: 0.9f),
            MakeXform(new Vector3(-1.4f, 0.04f, 4.9f), rotY: 1.7f, scale: 0.85f),
            MakeXform(new Vector3(4.2f, 0.04f, 5.2f), rotY: 2.8f)
        };
        AddMultiMesh(baseGroup, "EngrenagensChao",
            new CylinderMesh { TopRadius = 0.24f, BottomRadius = 0.24f, Height = 0.06f, RadialSegments = 8 },
            matFerro, gearTransforms, castShadow: false);

        // 3. Tambores de óleo e Cones laranja nas laterais
        AddBoxOrCyl(baseGroup, "Tambor_1", new CylinderMesh { TopRadius = 0.38f, BottomRadius = 0.38f, Height = 1.05f, RadialSegments = 10 }, matBarrilAzul, new Vector3(-9.9f, 0.525f, -1.6f));
        AddBoxOrCyl(baseGroup, "Tambor_2", new CylinderMesh { TopRadius = 0.38f, BottomRadius = 0.38f, Height = 1.05f, RadialSegments = 10 }, matBarrilVerde, new Vector3(-9.4f, 0.525f, -0.7f));
        AddBoxOrCyl(baseGroup, "Tambor_3", new CylinderMesh { TopRadius = 0.38f, BottomRadius = 0.38f, Height = 1.05f, RadialSegments = 10 }, matBarrilAzul, new Vector3(9.8f, 0.525f, -1.5f));
        AddBoxOrCyl(baseGroup, "Cone_1", new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.26f, Height = 0.65f, RadialSegments = 8 }, matCone, new Vector3(-4.8f, 0.325f, 4.9f));
        AddBoxOrCyl(baseGroup, "Cone_2", new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.26f, Height = 0.65f, RadialSegments = 8 }, matCone, new Vector3(5.6f, 0.325f, 4.8f));

        // 4. Tufos de mato balançando nos cantos da calçada
        AddSwayingFoliageCluster(baseGroup, "MatoCalcada", new[]
        {
            new Vector3(-10.4f, 0.45f, -4.1f),
            new Vector3(-1.2f, 0.45f, -4.3f),
            new Vector3(0.4f, 0.45f, -4.2f),
            new Vector3(10.2f, 0.45f, -4.1f)
        }, new Color(0.10f, 0.28f, 0.20f), new Color(0.18f, 0.54f, 0.36f), 0.95f);

        // ── Stage 1: Praça do Boqueirão (Rampa de Skate em U grafitada + Árvores com frutos vermelhos) ──
        var stage1 = CreateGroup("Dress_Stage_1", visible: false);
        var matGrafiti = ProceduralPixelTextureFactory.ConcretoGrafitado(new Vector3(3, 2, 1));
        var matPipe = PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.75f, 0.78f, 0.84f));
        AddBoxOrCyl(stage1, "HalfPipeBase", new BoxMesh { Size = new Vector3(6.6f, 0.26f, 3.0f) }, matGrafiti, new Vector3(0.0f, 0.13f, -4.2f));
        AddBoxOrCyl(stage1, "HalfPipeEsq", new BoxMesh { Size = new Vector3(1.8f, 1.45f, 3.0f) }, matGrafiti, new Vector3(-3.6f, 0.72f, -4.2f), new Vector3(0, 0, -0.48f));
        AddBoxOrCyl(stage1, "HalfPipeDir", new BoxMesh { Size = new Vector3(1.8f, 1.45f, 3.0f) }, matGrafiti, new Vector3(3.6f, 0.72f, -4.2f), new Vector3(0, 0, 0.48f));
        // Guarda-corpos tubulares no topo da pista
        AddBoxOrCyl(stage1, "CorrimaoEsq", new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 3.0f, RadialSegments = 6 }, matPipe, new Vector3(-4.25f, 1.55f, -4.2f), new Vector3(Mathf.Pi * 0.5f, 0, 0));
        AddBoxOrCyl(stage1, "CorrimaoDir", new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 3.0f, RadialSegments = 6 }, matPipe, new Vector3(4.25f, 1.55f, -4.2f), new Vector3(Mathf.Pi * 0.5f, 0, 0));

        // Árvores com frutos vermelhos brilhantes
        BuildBoqueiraoTree(stage1, new Vector3(-8.2f, 0.15f, -4.4f));
        BuildBoqueiraoTree(stage1, new Vector3(8.2f, 0.15f, -4.4f));

        // ── Stage 2: Praça da Sudene (Caixa d'água sobre pilares + Gosma roxa + Cratera ciano) ──
        var stage2 = CreateGroup("Dress_Stage_2", visible: false);
        var matConcreto = PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.42f, 0.43f, 0.48f));
        var matGosma = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.62f, 0.14f, 0.96f), 2.4f);
        var matCratera = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.0f, 0.96f, 0.83f), 3.0f);

        Vector3[] pilPos = { new(-0.75f, 1.2f, -4.8f), new(1.75f, 1.2f, -4.8f), new(-0.75f, 1.2f, -3.6f), new(1.75f, 1.2f, -3.6f) };
        for (int i = 0; i < pilPos.Length; i++)
            AddBoxOrCyl(stage2, $"PilarSudene_{i}", new BoxMesh { Size = new Vector3(0.28f, 2.5f, 0.28f) }, matConcreto, pilPos[i]);

        // Fios de gosma roxa escorrendo da caixa d'água
        AddBoxOrCyl(stage2, "Gosma_1", new CylinderMesh { TopRadius = 0.14f, BottomRadius = 0.24f, Height = 2.4f, RadialSegments = 8 }, matGosma, new Vector3(0.1f, 1.2f, -3.45f));
        AddBoxOrCyl(stage2, "Gosma_2", new CylinderMesh { TopRadius = 0.10f, BottomRadius = 0.18f, Height = 2.1f, RadialSegments = 8 }, matGosma, new Vector3(1.1f, 1.05f, -3.55f));
        // Cratera luminosa ciano no chão
        AddBoxOrCyl(stage2, "CrateraCiano", new CylinderMesh { TopRadius = 1.65f, BottomRadius = 1.95f, Height = 0.08f, RadialSegments = 12 }, matCratera, new Vector3(0.5f, 0.04f, -2.5f), castShadow: false);
        AddLight(stage2, "LuzCratera", new Vector3(0.5f, 0.8f, -2.5f), new Color(0.0f, 0.96f, 0.83f), 2.4f, 6.5f);

        // ── Stage 3: Avenida Recife (Carros ilhados adicionais + Barreira + Faróis) ──
        var stage3 = CreateGroup("Dress_Stage_3", visible: false);
        var matCarro = ProceduralPixelTextureFactory.ChapaContainerMaritimo(new Color(0.74f, 0.22f, 0.24f));
        var matFarol = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.90f, 0.45f), 2.8f);
        AddBoxOrCyl(stage3, "CarroIlhadoCorpo", new BoxMesh { Size = new Vector3(2.8f, 0.95f, 1.45f) }, matCarro, new Vector3(7.6f, 0.40f, -3.1f), new Vector3(0.08f, -0.35f, 0.12f));
        AddBoxOrCyl(stage3, "CarroIlhadoTeto", new BoxMesh { Size = new Vector3(1.5f, 0.55f, 1.32f) }, matCarro, new Vector3(7.5f, 1.02f, -3.1f), new Vector3(0.08f, -0.35f, 0.12f));
        AddBoxOrCyl(stage3, "CarroFarol", new BoxMesh { Size = new Vector3(0.14f, 0.20f, 0.95f) }, matFarol, new Vector3(6.2f, 0.45f, -2.7f), new Vector3(0, -0.35f, 0));
    }

    private void BuildBoqueiraoTree(Node3D parent, Vector3 pos)
    {
        var trunkMat = ProceduralPixelTextureFactory.CascaMangueComVeias(new Color(0.32f, 0.18f, 0.14f));
        var fruitMat = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.16f, 0.22f), 2.2f);
        var canopyTex = ProceduralPixelTextureFactory.GetMangueFoliageTexture(new Color(0.08f, 0.30f, 0.18f), new Color(0.22f, 0.62f, 0.34f));
        var canopyMat = PixelArtTextureFactory.CreateWindSwayFoliageMaterial(canopyTex, swayStrength: 0.12f);

        AddBoxOrCyl(parent, "ArvoreTronco", new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.28f, Height = 2.6f, RadialSegments = 7 }, trunkMat, pos + new Vector3(0, 1.3f, 0));
        if (canopyMat != null)
        {
            AddBoxOrCyl(parent, "ArvoreCopa", new QuadMesh { Size = new Vector2(2.8f, 2.2f) }, canopyMat, pos + new Vector3(0, 2.85f, 0.1f), castShadow: false);
        }
        // Frutos vermelhos brilhantes na copa
        AddBoxOrCyl(parent, "Fruto1", new SphereMesh { Radius = 0.14f, Height = 0.28f, RadialSegments = 6, Rings = 4 }, fruitMat, pos + new Vector3(-0.65f, 2.55f, 0.32f), castShadow: false);
        AddBoxOrCyl(parent, "Fruto2", new SphereMesh { Radius = 0.13f, Height = 0.26f, RadialSegments = 6, Rings = 4 }, fruitMat, pos + new Vector3(0.55f, 2.85f, 0.35f), castShadow: false);
        AddBoxOrCyl(parent, "Fruto3", new SphereMesh { Radius = 0.12f, Height = 0.24f, RadialSegments = 6, Rings = 4 }, fruitMat, pos + new Vector3(0.05f, 2.35f, 0.38f), castShadow: false);
    }

    // ── MAPA 2: IBURA (Ladeira inclinada real, Escadarias, Fiação, Raízes nos Bueiros) ──

    private void BuildIburaDressing()
    {
        var baseGroup = CreateGroup("Dress_Base");
        var matConcreto = PixelArtTextureFactory.CreateConcreteMaterial(new Color(0.36f, 0.36f, 0.42f), new Vector3(2, 1, 1));
        var matBueiro = ProceduralPixelTextureFactory.BueiroMetalico();
        var matRaizCiano = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.0f, 0.96f, 0.83f), 2.5f);
        var matRaizMag = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.95f, 0.18f, 0.68f), 2.5f);
        var matMuro = ProceduralPixelTextureFactory.RebocoDescascado(new Color(0.56f, 0.44f, 0.30f), new Vector3(4, 1, 1));

        // 1. Escadaria lateral estreita subindo o morro à esquerda (Z = -4.2 até -7.6)
        for (int s = 0; s < 8; s++)
        {
            float y = 0.15f + s * 0.22f;
            float z = -3.8f - s * 0.48f;
            AddBoxOrCyl(baseGroup, $"DegrauEsq_{s}", new BoxMesh { Size = new Vector3(1.85f, 0.24f, 0.52f) }, matConcreto, new Vector3(-5.2f, y, z));
        }
        // Segunda escadaria estreita à direita
        for (int s = 0; s < 8; s++)
        {
            float y = 0.15f + s * 0.22f;
            float z = -3.8f - s * 0.48f;
            AddBoxOrCyl(baseGroup, $"DegrauDir_{s}", new BoxMesh { Size = new Vector3(1.85f, 0.24f, 0.52f) }, matConcreto, new Vector3(2.2f, y, z));
        }

        // 2. Mureta baixa de contenção na borda sul (Z = 6.2, altura 0.55 para não tampar a câmera)
        AddBoxOrCyl(baseGroup, "MuretaSul_1", new BoxMesh { Size = new Vector3(9.5f, 0.55f, 0.36f) }, matMuro, new Vector3(-6.2f, 0.28f, 6.3f));
        AddBoxOrCyl(baseGroup, "MuretaSul_2", new BoxMesh { Size = new Vector3(9.5f, 0.55f, 0.36f) }, matMuro, new Vector3(6.2f, 0.28f, 6.3f));

        // 3. Bueiros com raízes ciano/magenta irrompendo das rachaduras
        Vector3[] bueiroSpots = { new(-8.2f, 0.02f, -3.1f), new(-1.2f, 0.02f, -3.2f), new(6.8f, 0.02f, -3.1f) };
        for (int i = 0; i < bueiroSpots.Length; i++)
        {
            var bp = bueiroSpots[i];
            AddBoxOrCyl(baseGroup, $"BueiroIbura_{i}", new BoxMesh { Size = new Vector3(0.95f, 0.04f, 0.55f) }, matBueiro, bp, castShadow: false);
            var rootMat = i % 2 == 0 ? matRaizCiano : matRaizMag;
            AddBoxOrCyl(baseGroup, $"RaizBueiroA_{i}", new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.11f, Height = 1.25f, RadialSegments = 6 }, rootMat, bp + new Vector3(-0.15f, 0.52f, 0), new Vector3(0.22f, 0, 0.35f));
            AddBoxOrCyl(baseGroup, $"RaizBueiroB_{i}", new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.09f, Height = 0.95f, RadialSegments = 6 }, rootMat, bp + new Vector3(0.18f, 0.38f, 0.1f), new Vector3(-0.15f, 0, -0.40f));
        }

        // 4. Rede aérea de fios catenários cruzando a ladeira
        var wireMat = new StandardMaterial3D { AlbedoColor = new Color(0.05f, 0.05f, 0.08f), Roughness = 0.7f };
        ModularPropStylizer.AddCatenaryCurve(baseGroup, new Vector3(-7.5f, 4.55f, -3.0f), new Vector3(7.2f, 4.75f, -3.0f), 1.05f, 0.03f, wireMat, 10);
        ModularPropStylizer.AddCatenaryCurve(baseGroup, new Vector3(-7.5f, 4.25f, -2.8f), new Vector3(7.2f, 4.35f, -2.8f), 1.35f, 0.026f, wireMat, 10);
    }

    // ── MAPA 3: LAGOA DO ARAÇÁ (Deck suspenso, Túnel de raízes, Cogumelos, Oásis) ──

    private void BuildLagoaAracaDressing()
    {
        var baseGroup = CreateGroup("Dress_Base");
        var matEstaca = ProceduralPixelTextureFactory.TabuasDeckMadeira(new Vector3(1, 2, 1));
        var matCasca = ProceduralPixelTextureFactory.CascaMangueComVeias(new Color(0.86f, 0.12f, 0.24f));
        var matLanterna = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.68f, 0.20f), 3.0f);

        // 1. Estacas de madeira e lanternas quentes ao longo das bordas do deck
        Vector3[] postSpots =
        {
            new(-10.2f, 0.45f, -1.8f), new(-5.4f, 0.45f, -1.8f), new(0.2f, 0.45f, -1.8f), new(5.8f, 0.45f, -1.8f),
            new(-9.6f, 0.45f, 4.6f), new(-3.2f, 0.45f, 4.6f), new(3.2f, 0.45f, 4.6f), new(8.6f, 0.45f, 4.6f)
        };
        for (int i = 0; i < postSpots.Length; i++)
        {
            var p = postSpots[i];
            float tilt = (i % 2 == 0 ? 0.08f : -0.09f);
            AddBoxOrCyl(baseGroup, $"EstacaDeck_{i}", new CylinderMesh { TopRadius = 0.11f, BottomRadius = 0.14f, Height = 1.45f, RadialSegments = 7 }, matEstaca, p, new Vector3(tilt, 0, -tilt));
            if (i % 2 == 0 && p.Z < 0)
            {
                AddBoxOrCyl(baseGroup, $"LanternaDeck_{i}", new BoxMesh { Size = new Vector3(0.24f, 0.34f, 0.24f) }, matLanterna, p + new Vector3(0, 0.78f, 0.12f));
                AddLight(baseGroup, $"LuzLanterna_{i}", p + new Vector3(0, 0.85f, 0.25f), new Color(1.0f, 0.68f, 0.24f), 1.9f, 5.2f);
            }
        }

        // 2. Arco/túnel natural de raízes colossais ao fundo (Z = -5.6)
        AddBoxOrCyl(baseGroup, "ArcoRaiz_Esq", new CylinderMesh { TopRadius = 0.28f, BottomRadius = 0.56f, Height = 6.2f, RadialSegments = 8 }, matCasca, new Vector3(-5.2f, 2.8f, -5.6f), new Vector3(0, 0, -0.58f));
        AddBoxOrCyl(baseGroup, "ArcoRaiz_Dir", new CylinderMesh { TopRadius = 0.28f, BottomRadius = 0.56f, Height = 6.2f, RadialSegments = 8 }, matCasca, new Vector3(5.2f, 2.8f, -5.6f), new Vector3(0, 0, 0.58f));
        AddBoxOrCyl(baseGroup, "ArcoRaiz_Topo", new CylinderMesh { TopRadius = 0.26f, BottomRadius = 0.32f, Height = 7.4f, RadialSegments = 8 }, matCasca, new Vector3(0.0f, 5.1f, -5.6f), new Vector3(0, 0, Mathf.Pi * 0.5f));

        // 3. Vegetação de mangue / taboa balançando ao vento (MultiMesh / quads)
        AddSwayingFoliageCluster(baseGroup, "TaboaLagoa", new[]
        {
            new Vector3(-10.4f, 0.55f, -3.4f), new Vector3(-8.4f, 0.55f, -4.6f),
            new Vector3(-4.2f, 0.55f, -5.2f), new Vector3(3.8f, 0.55f, -5.1f),
            new Vector3(8.5f, 0.55f, -4.2f), new Vector3(10.2f, 0.55f, -1.2f),
            new Vector3(-10.2f, 0.55f, 3.8f), new Vector3(9.6f, 0.55f, 3.6f)
        }, new Color(0.04f, 0.22f, 0.24f), new Color(0.06f, 0.66f, 0.58f), 1.45f, emissionColor: new Color(0.0f, 0.96f, 0.83f), emissionStrength: 0.25f);

        // 4. Safe Hub Only: Oásis dos Druidas (pedras cristalinas esmeralda/azul)
        var oasis = CreateGroup("Dress_SafeHubOnly", visible: false);
        var matCristal = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.18f, 0.98f, 0.72f), 2.8f);
        Vector3[] crystalSpots = { new(-6.6f, 0.6f, -4.2f), new(-2.8f, 0.75f, -4.8f), new(1.4f, 0.65f, -4.4f) };
        for (int i = 0; i < crystalSpots.Length; i++)
        {
            AddBoxOrCyl(oasis, $"CristalOasis_{i}", new PrismMesh { Size = new Vector3(0.55f, 1.35f, 0.55f) }, matCristal, crystalSpots[i]);
        }
    }

    // ── MAPA 4: AFOGADOS (Arcos + Ganchos, Metrô Azulejado, Terreiro Lajota/Fitas, Comportas) ──

    private void BuildAfogadosDressing()
    {
        var baseGroup = CreateGroup("Dress_Base");
        var matFerro = PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.32f, 0.34f, 0.38f));
        var matCaixote = PixelArtTextureFactory.CreateWoodCrateMaterial();

        // Captura shader da lâmina d'água de Afogados para ativar redemoinho no Stage 4
        var parentWater = GetParent()?.GetNodeOrNull<MeshInstance3D>("Geometria/LaminaAguaAfogados/Mesh");
        _afogadosWaterMat = parentWater?.MaterialOverride as ShaderMaterial;

        // 1. Ganchos metálicos pendurados sob o arco do Mercado de Afogados
        for (int i = 0; i < 5; i++)
        {
            float hx = -4.2f + i * 1.5f;
            AddBoxOrCyl(baseGroup, $"GanchoMercado_{i}", new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 0.85f, RadialSegments = 6 }, matFerro, new Vector3(hx, 3.75f, -5.8f));
            AddBoxOrCyl(baseGroup, $"GanchoCurva_{i}", new TorusMesh { InnerRadius = 0.08f, OuterRadius = 0.14f, Rings = 8, RingSegments = 6 }, matFerro, new Vector3(hx, 3.25f, -5.8f));
        }

        // 2. Caixotes "CARRINHOS" e barris parcialmente submersos nas bordas
        Vector3[] crateSpots = { new(-9.6f, 0.28f, 0.8f), new(-9.1f, 0.22f, 2.2f), new(9.2f, 0.26f, -1.8f), new(8.6f, 0.24f, 4.9f) };
        for (int i = 0; i < crateSpots.Length; i++)
        {
            AddBoxOrCyl(baseGroup, $"CaixoteSubmerso_{i}", new BoxMesh { Size = new Vector3(0.95f, 0.82f, 0.95f) }, matCaixote, crateSpots[i], new Vector3(0.12f, i * 0.6f, -0.10f));
        }

        // ── Stage 0: Estação de Metrô Submersa (Pilares de Azulejo Quebrado + Vagão inclinado) ──
        var stage0 = CreateGroup("Dress_Stage_0", visible: true);
        var matAzulejo = ProceduralPixelTextureFactory.AzulejoMetroQuebrado(new Vector3(2, 3, 1));
        var matVagao = ProceduralPixelTextureFactory.ChapaContainerMaritimo(new Color(0.18f, 0.44f, 0.68f));
        AddBoxOrCyl(stage0, "PilarMetro_1", new BoxMesh { Size = new Vector3(1.1f, 4.2f, 1.1f) }, matAzulejo, new Vector3(-7.6f, 2.1f, -4.8f));
        AddBoxOrCyl(stage0, "PilarMetro_2", new BoxMesh { Size = new Vector3(1.1f, 4.2f, 1.1f) }, matAzulejo, new Vector3(6.8f, 2.1f, -4.8f));
        AddBoxOrCyl(stage0, "VagaoInclinado", new BoxMesh { Size = new Vector3(5.8f, 2.3f, 2.2f) }, matVagao, new Vector3(7.4f, 0.95f, -5.6f), new Vector3(0.10f, -0.22f, -0.18f));
        var placaMetro = new Label3D
        {
            Text = "ESTAÇÃO AFOGADOS • LINHA CENTRO",
            Position = new Vector3(-7.6f, 3.6f, -4.15f),
            Modulate = new Color(0.75f, 0.96f, 1.0f),
            OutlineModulate = new Color(0.05f, 0.12f, 0.22f),
            FontSize = 26,
            OutlineSize = 6,
            PixelSize = 0.008f
        };
        stage0.AddChild(placaMetro);

        // ── Safe Hub Only: Terreiro da Estação Velha (Piso Lajota Terracota + Fitas Coloridas ao Vento) ──
        var safeHub = CreateGroup("Dress_SafeHubOnly", visible: false);
        var matLajota = ProceduralPixelTextureFactory.LajotaTerreiro(new Vector3(6, 3, 1));
        AddBoxOrCyl(safeHub, "PisoLajotaTerreiro", new BoxMesh { Size = new Vector3(11.5f, 0.24f, 5.2f) }, matLajota, new Vector3(-3.8f, 0.06f, -3.6f));

        var ribbonTex = ProceduralPixelTextureFactory.GetTerreiroRibbonTexture();
        var ribbonMat = PixelArtTextureFactory.CreateWindSwayFoliageMaterial(ribbonTex, swayStrength: 0.18f, invertAnchor: true);
        if (ribbonMat != null)
        {
            AddBoxOrCyl(safeHub, "FitasTerreiro_1", new QuadMesh { Size = new Vector2(5.2f, 1.55f) }, ribbonMat, new Vector3(-6.2f, 3.35f, -3.5f), castShadow: false);
            AddBoxOrCyl(safeHub, "FitasTerreiro_2", new QuadMesh { Size = new Vector2(5.2f, 1.55f) }, ribbonMat, new Vector3(-1.2f, 3.35f, -3.5f), castShadow: false);
        }
    }

    // ── MAPA 5: CAIS JOSÉ ESTELITA (Guarita RFFSA, Contêineres 3 alturas, Cabos Neon) ──

    private void BuildCaisEstelitaDressing()
    {
        var baseGroup = CreateGroup("Dress_Base");
        var matTijolo = ProceduralPixelTextureFactory.TijoloAparenteDesgastado(new Color(0.46f, 0.24f, 0.20f), new Vector3(2, 2, 1));
        var matPortao = PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.34f, 0.26f, 0.22f));
        var matNeonCiano = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.0f, 0.9608f, 0.8314f), 3.4f);
        var matNeonMagenta = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(1.0f, 0.0f, 0.498f), 3.4f);

        // 1. Guarita RFFSA e Portão de Ferro Enferrujado no flanco esquerdo
        AddBoxOrCyl(baseGroup, "GuaritaRffsa", new BoxMesh { Size = new Vector3(2.4f, 2.8f, 2.2f) }, matTijolo, new Vector3(-10.1f, 1.4f, -4.4f));
        AddBoxOrCyl(baseGroup, "PortaoFerro", new BoxMesh { Size = new Vector3(2.2f, 2.4f, 0.14f) }, matPortao, new Vector3(-8.4f, 1.2f, -4.6f), new Vector3(0, 0.42f, 0));

        // 2. Terceira altura de contêiner e pilhas laterais com cabos neon catenários
        var matContVerde = ProceduralPixelTextureFactory.ChapaContainerMaritimo(new Color(0.14f, 0.44f, 0.34f));
        AddBoxOrCyl(baseGroup, "Container_3Altura", new BoxMesh { Size = new Vector3(5.6f, 2.35f, 2.4f) }, matContVerde, new Vector3(3.4f, 3.65f, -6.9f), new Vector3(0, -0.06f, 0));

        // Cabos de energia neon ciano e magenta em curvas catenárias conectando os contêineres ao guindaste
        ModularPropStylizer.AddCatenaryCurve(baseGroup, new Vector3(-6.8f, 4.9f, -5.8f), new Vector3(0.4f, 4.7f, -5.6f), 0.72f, 0.065f, matNeonCiano, 9);
        ModularPropStylizer.AddCatenaryCurve(baseGroup, new Vector3(0.4f, 4.7f, -5.6f), new Vector3(8.8f, 5.4f, -5.4f), 0.88f, 0.065f, matNeonMagenta, 9);
        ModularPropStylizer.AddCatenaryCurve(baseGroup, new Vector3(-9.8f, 3.1f, -4.2f), new Vector3(-3.2f, 4.9f, -6.1f), 0.55f, 0.055f, matNeonMagenta, 8);

        // ── Stage 4: Antena Pirata do Vampiro Valança + Caixas de Som Pulsantes ──
        var stage4 = CreateGroup("Dress_Stage_4", visible: false);
        AddBoxOrCyl(stage4, "TorreAntena", new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.32f, Height = 7.2f, RadialSegments = 6 }, matPortao, new Vector3(0.5f, 3.6f, -5.4f));
        AddBoxOrCyl(stage4, "PratoAntena", new CylinderMesh { TopRadius = 1.45f, BottomRadius = 0.25f, Height = 0.45f, RadialSegments = 10 }, matNeonMagenta, new Vector3(0.5f, 6.4f, -5.0f), new Vector3(0.55f, 0, 0));
    }

    // ── MAPA 6: MUSEU DE ARTE DO NORDESTE (Colunas, Xilogravuras, Frevo, Fitas K7 Orbitando) ──

    private void BuildMuseuNordesteDressing()
    {
        var baseGroup = CreateGroup("Dress_Base");
        var matColuna = ProceduralPixelTextureFactory.PedraMuseuColuna(new Color(0.72f, 0.68f, 0.78f));
        var matParede = ProceduralPixelTextureFactory.RebocoDescascado(new Color(0.24f, 0.16f, 0.34f), new Vector3(6, 2, 1));
        var matChamaRoxa = PixelArtTextureFactory.CreateEmissiveNeonMaterial(new Color(0.76f, 0.22f, 1.0f), 3.2f);
        var matFerro = PixelArtTextureFactory.CreateRustedMetalMaterial(new Color(0.18f, 0.16f, 0.24f));

        // 1. Parede de galeria ao fundo + Colunas caneladas clássicas + Arcos
        AddBoxOrCyl(baseGroup, "ParedeGaleriaEsq", new BoxMesh { Size = new Vector3(8.5f, 5.4f, 0.5f) }, matParede, new Vector3(-7.4f, 2.7f, -7.2f));
        AddBoxOrCyl(baseGroup, "ParedeGaleriaDir", new BoxMesh { Size = new Vector3(8.5f, 5.4f, 0.5f) }, matParede, new Vector3(7.4f, 2.7f, -7.2f));

        float[] colXs = { -10.2f, -5.6f, -2.8f, 2.8f, 5.6f, 10.2f };
        for (int i = 0; i < colXs.Length; i++)
        {
            AddBoxOrCyl(baseGroup, $"ColunaMuseu_{i}", new CylinderMesh { TopRadius = 0.34f, BottomRadius = 0.38f, Height = 5.4f, RadialSegments = 10 }, matColuna, new Vector3(colXs[i], 2.7f, -6.5f));
            AddBoxOrCyl(baseGroup, $"Capitel_{i}", new BoxMesh { Size = new Vector3(0.95f, 0.32f, 0.95f) }, matColuna, new Vector3(colXs[i], 5.45f, -6.5f));
        }

        // 2. Quadros de Xilogravura e Cordel nas paredes
        for (int i = 0; i < 4; i++)
        {
            float qx = i < 2 ? (-9.0f + i * 2.8f) : (4.2f + (i - 2) * 2.8f);
            AddBoxOrCyl(baseGroup, $"Xilogravura_{i}", new BoxMesh { Size = new Vector3(1.55f, 2.05f, 0.10f) },
                ProceduralPixelTextureFactory.XilogravuraCordel(i), new Vector3(qx, 2.85f, -6.88f), castShadow: false);
        }

        // 3. Lustres de ferro com velas roxas flutuando alto
        float[] lustreXs = { -5.2f, 5.2f };
        for (int i = 0; i < lustreXs.Length; i++)
        {
            AddBoxOrCyl(baseGroup, $"LustreAro_{i}", new TorusMesh { InnerRadius = 0.72f, OuterRadius = 0.86f, Rings = 12, RingSegments = 6 }, matFerro, new Vector3(lustreXs[i], 4.6f, -2.2f));
            for (int c = 0; c < 4; c++)
            {
                float a = c * Mathf.Pi * 0.5f;
                AddBoxOrCyl(baseGroup, $"LustreVela_{i}_{c}", new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.06f, Height = 0.36f, RadialSegments = 6 }, matChamaRoxa,
                    new Vector3(lustreXs[i] + Mathf.Cos(a) * 0.78f, 4.82f, -2.2f + Mathf.Sin(a) * 0.78f), castShadow: false);
            }
        }

        // 4. Sombrinhas de Frevo coloridas flutuando e girando sobre o piso espelhado
        Vector3[] frevoSpots =
        {
            new(-7.4f, 3.25f, -3.2f), new(-3.2f, 3.65f, -4.1f),
            new(3.4f, 3.55f, -4.0f), new(7.6f, 3.20f, -3.1f)
        };
        for (int i = 0; i < frevoSpots.Length; i++)
        {
            var umbrella = new Node3D { Name = $"SombrinhaFlutuante_{i}", Position = frevoSpots[i] };
            var canopy = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.72f, Height = 0.34f, RadialSegments = 8 },
                MaterialOverride = ProceduralPixelTextureFactory.SombrinhaFrevoMaterial(i),
                Rotation = new Vector3(0.22f, 0, i % 2 == 0 ? 0.25f : -0.25f)
            };
            var handle = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 0.92f, RadialSegments = 6 },
                MaterialOverride = matFerro,
                Position = new Vector3(0, -0.36f, 0)
            };
            umbrella.AddChild(canopy);
            umbrella.AddChild(handle);
            baseGroup.AddChild(umbrella);
            _floatingProps.Add((umbrella, frevoSpots[i].Y, 1.9f + i * 0.25f, i * 1.4f, i % 2 == 0 ? 0.85f : -0.85f));
        }

        // 5. Fitas K7 Cósmicas flutuando e fitas magnéticas desenrolando ao redor do Grande Toca-Fitas do Juízo
        Color[] k7Colors =
        {
            new(0.0f, 0.96f, 0.83f),
            new(1.0f, 0.14f, 0.58f),
            new(1.0f, 0.82f, 0.18f),
            new(0.68f, 0.28f, 1.0f)
        };
        Vector3[] k7Spots =
        {
            new(-3.2f, 2.35f, -5.3f), new(-1.8f, 3.45f, -5.6f),
            new(2.1f, 3.40f, -5.6f), new(3.5f, 2.40f, -5.3f)
        };
        var tapeMat = new StandardMaterial3D { AlbedoColor = new Color(0.09f, 0.05f, 0.14f), Metallic = 0.55f, Roughness = 0.22f };

        for (int i = 0; i < k7Spots.Length; i++)
        {
            var k7 = new MeshInstance3D
            {
                Name = $"FitaK7Flutuante_{i}",
                Mesh = new BoxMesh { Size = new Vector3(0.88f, 0.56f, 0.14f) },
                MaterialOverride = ProceduralPixelTextureFactory.FitaK7Material(k7Colors[i]),
                Position = k7Spots[i],
                Rotation = new Vector3(0.18f, i * 0.35f, -0.15f + i * 0.1f)
            };
            baseGroup.AddChild(k7);
            _floatingProps.Add((k7, k7Spots[i].Y, 2.3f, i * 1.1f, 0.55f));

            // Fita magnética escura desenrolando em curva até o Grande Toca-Fitas (0.2, 2.0, -6.6)
            ModularPropStylizer.AddCatenaryCurve(baseGroup, k7Spots[i], new Vector3(0.2f, 2.15f, -6.2f), 0.45f, 0.032f, tapeMat, 7);
        }
    }

    // ── Helpers Reutilizáveis (Otimizados com MultiMesh & Materiais Compartilhados) ──

    private Node3D CreateGroup(string name, bool visible = true)
    {
        var g = new Node3D { Name = name, Visible = visible };
        AddChild(g);
        return g;
    }

    private static void AddBoxOrCyl(
        Node3D parent,
        string name,
        Mesh mesh,
        Material mat,
        Vector3 pos,
        Vector3? rot = null,
        bool castShadow = true)
    {
        var mi = new MeshInstance3D
        {
            Name = name,
            Mesh = mesh,
            MaterialOverride = mat,
            Position = pos,
            Rotation = rot ?? Vector3.Zero,
            CastShadow = castShadow
                ? GeometryInstance3D.ShadowCastingSetting.On
                : GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(mi);
    }

    private static void AddLight(Node3D parent, string name, Vector3 pos, Color color, float energy, float range)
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
    }

    private static void AddMultiMesh(
        Node3D parent,
        string name,
        Mesh mesh,
        Material mat,
        List<Transform3D> transforms,
        bool castShadow = true)
    {
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = transforms.Count
        };

        for (int i = 0; i < transforms.Count; i++)
        {
            mm.SetInstanceTransform(i, transforms[i]);
        }

        var mmi = new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = mm,
            MaterialOverride = mat,
            CastShadow = castShadow
                ? GeometryInstance3D.ShadowCastingSetting.On
                : GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(mmi);
    }

    private static void AddSwayingFoliageCluster(
        Node3D parent,
        string name,
        Vector3[] positions,
        Color baseColor,
        Color tipColor,
        float quadSize,
        Color? emissionColor = null,
        float emissionStrength = 0.0f)
    {
        var tex = ProceduralPixelTextureFactory.GetMangueFoliageTexture(baseColor, tipColor);
        var mat = PixelArtTextureFactory.CreateWindSwayFoliageMaterial(tex, 0.14f, false, emissionColor, emissionStrength);
        if (mat == null) return;

        var mesh = new QuadMesh { Size = new Vector2(quadSize, quadSize * 0.9f) };
        var transforms = new List<Transform3D>(positions.Length * 2);
        foreach (var p in positions)
        {
            transforms.Add(MakeXform(p, rotY: 0.18f));
            transforms.Add(MakeXform(p + new Vector3(0.15f, 0, -0.10f), rotY: -0.58f));
        }

        AddMultiMesh(parent, name, mesh, mat, transforms, castShadow: false);
    }

    private static Transform3D MakeXform(Vector3 pos, float rotX = 0f, float rotY = 0f, float rotZ = 0f, float scale = 1f)
    {
        var basis = Basis.FromEuler(new Vector3(rotX, rotY, rotZ)).Scaled(new Vector3(scale, scale, scale));
        return new Transform3D(basis, pos);
    }
}
