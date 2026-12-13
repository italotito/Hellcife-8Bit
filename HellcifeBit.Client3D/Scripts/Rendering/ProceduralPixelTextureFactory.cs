using Godot;

namespace HellcifeBit.Client3D.Rendering;

/// <summary>
/// Fábrica PBR Pixel-Art 32-bit (estilo Sea of Stars) com cache em memória.
/// Gera ImageTexture nítidas (Filter = Nearest, Mipmaps = false) acompanhadas automaticamente
/// de NormalMapTexture (calculado via gradiente Sobel do heightmap pixel-a-pixel) e RoughnessTexture.
/// </summary>
public static class ProceduralPixelTextureFactory
{
    private static readonly Dictionary<string, StandardMaterial3D> _materialCache = new();
    private static readonly Dictionary<string, Texture2D> _textureCache = new();

    public static void ClearCache()
    {
        _materialCache.Clear();
        _textureCache.Clear();
    }

    // ── 1. AsfaltoRachado ─────────────────────────────────────────────────────

    public static StandardMaterial3D AsfaltoRachado(
        Vector3? uvScale = null,
        bool faixaAmarela = false,
        bool faixaBranca = false)
    {
        var scale = uvScale ?? new Vector3(6, 6, 1);
        string key = $"AsfaltoRachado_{scale}_{faixaAmarela}_{faixaBranca}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];
        var rng = new Random(199401);

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float grit = (float)rng.NextDouble();
                float aggregate = Hash01(x * 3, y * 3, 17);
                float hVal = 0.52f + grit * 0.16f + (aggregate - 0.5f) * 0.12f;
                float rVal = 0.80f + grit * 0.14f;

                Color c = new(
                    0.105f + grit * 0.045f + aggregate * 0.02f,
                    0.110f + grit * 0.045f + aggregate * 0.02f,
                    0.155f + grit * 0.055f + aggregate * 0.025f);

                // Manchas de óleo / umidade escuras e reflexivas
                float oilDist1 = Mathf.Sqrt((x - 18) * (x - 18) + (y - 44) * (y - 44));
                float oilDist2 = Mathf.Sqrt((x - 50) * (x - 50) + (y - 16) * (y - 16));
                if (oilDist1 < 9.5f + aggregate * 3.0f || oilDist2 < 7.0f + grit * 2.5f)
                {
                    c = c.Lerp(new Color(0.06f, 0.14f, 0.21f), 0.52f);
                    rVal = 0.14f;
                    hVal -= 0.06f;
                }

                // Rachaduras profundas ramificadas (Normal Map forte)
                bool crackMain = Math.Abs(x - (y / 2 + 12)) <= 0 && y is > 5 and < 56;
                bool crackBranch1 = Math.Abs(y - (34 + (x - 28) / 3)) <= 0 && x is > 22 and < 58;
                bool crackBranch2 = Math.Abs(x - (44 - (y - 38) / 2)) <= 0 && y is > 34 and < 60;
                bool crackEdge = Math.Abs(x - (y / 2 + 13)) <= 0 && y is > 8 and < 52;

                if (crackMain || crackBranch1 || crackBranch2)
                {
                    c = new Color(0.03f, 0.032f, 0.055f);
                    hVal = 0.05f;
                    rVal = 0.94f;
                }
                else if (crackEdge)
                {
                    c = c.Lightened(0.08f);
                    hVal = 0.72f;
                }

                // Faixa amarela ou branca desgastada opcional
                if (faixaAmarela && y is >= 29 and <= 34 && (x % 32) < 20 && grit > 0.16f)
                {
                    c = c.Lerp(new Color(0.84f, 0.66f, 0.14f), 0.78f);
                    rVal = 0.72f;
                    hVal += 0.06f;
                }
                else if (faixaBranca && y is >= 4 and <= 7 && grit > 0.20f)
                {
                    c = c.Lerp(new Color(0.76f, 0.78f, 0.84f), 0.72f);
                    rVal = 0.74f;
                    hVal += 0.05f;
                }

                albedo.SetPixel(x, y, c);
                height[x, y] = hVal;
                rough[x, y] = rVal;
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 3.4f, normalScale: 1.15f);
        _materialCache[key] = mat;
        return mat;
    }

    // ── 2. CalcadaPedraPortuguesa ─────────────────────────────────────────────

    public static StandardMaterial3D CalcadaPedraPortuguesa(Vector3? uvScale = null)
    {
        var scale = uvScale ?? new Vector3(6, 2, 1);
        string key = $"CalcadaPedraPortuguesa_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                // Meio-fio de concreto na borda inferior (y >= 54)
                if (y >= 54)
                {
                    float n = Hash01(x, y, 31) * 0.07f;
                    bool junta = x % 16 == 0;
                    Color curb = junta
                        ? new Color(0.14f, 0.14f, 0.19f)
                        : new Color(0.36f + n, 0.36f + n, 0.41f + n);
                    if (y == 54) curb = curb.Lightened(0.16f);
                    albedo.SetPixel(x, y, curb);
                    height[x, y] = junta ? 0.22f : (y == 54 ? 0.88f : 0.78f + n);
                    rough[x, y] = 0.88f;
                    continue;
                }

                // Pedrinhas portuguesas 4x4 formando onda clássica de calçadão recifense
                int cellX = x / 4;
                int cellY = y / 4;
                int lx = x % 4;
                int ly = y % 4;
                bool grout = lx == 0 || ly == 0;

                float wave = Mathf.Sin(cellX * 0.75f) * 2.2f;
                bool darkStone = ((int)Mathf.Floor(cellY + wave) % 4 + 4) % 4 < 2;
                float stoneVar = Hash01(cellX, cellY, 71) * 0.08f;

                if (grout)
                {
                    albedo.SetPixel(x, y, new Color(0.12f, 0.115f, 0.16f));
                    height[x, y] = 0.18f;
                    rough[x, y] = 0.96f;
                }
                else
                {
                    Color stone = darkStone
                        ? new Color(0.17f + stoneVar, 0.18f + stoneVar, 0.24f + stoneVar)
                        : new Color(0.48f + stoneVar, 0.47f + stoneVar, 0.52f + stoneVar);

                    // Bevel de topo da pedrinha
                    if (lx == 1 && ly == 1) stone = stone.Lightened(0.08f);
                    albedo.SetPixel(x, y, stone);
                    height[x, y] = 0.72f + stoneVar + (lx == 2 && ly == 2 ? 0.10f : 0.0f);
                    rough[x, y] = darkStone ? 0.68f : 0.78f;
                }
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 3.0f, normalScale: 1.05f);
        _materialCache[key] = mat;
        return mat;
    }

    // ── 3. LajotaTerreiro ─────────────────────────────────────────────────────

    public static StandardMaterial3D LajotaTerreiro(Vector3? uvScale = null)
    {
        var scale = uvScale ?? new Vector3(6, 5, 1);
        string key = $"LajotaTerreiro_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int tx = x / 16;
                int ty = y / 16;
                int lx = x % 16;
                int ly = y % 16;
                bool grout = lx == 0 || ly == 0 || lx == 15 || ly == 15;

                if (grout)
                {
                    albedo.SetPixel(x, y, new Color(0.18f, 0.11f, 0.09f));
                    height[x, y] = 0.16f;
                    rough[x, y] = 0.94f;
                }
                else
                {
                    float tileTone = (Hash01(tx, ty, 53) - 0.5f) * 0.10f;
                    float speck = (Hash01(x, y, 97) - 0.5f) * 0.05f;
                    Color clay = new(
                        Mathf.Clamp(0.60f + tileTone + speck, 0.25f, 0.85f),
                        Mathf.Clamp(0.26f + tileTone * 0.6f + speck, 0.12f, 0.55f),
                        Mathf.Clamp(0.16f + tileTone * 0.4f + speck, 0.08f, 0.35f));

                    if (lx == 1 || ly == 1) clay = clay.Lightened(0.09f);
                    if (lx == 14 || ly == 14) clay = clay.Darkened(0.12f);

                    albedo.SetPixel(x, y, clay);
                    height[x, y] = 0.78f + speck * 0.5f;
                    rough[x, y] = 0.36f + Hash01(tx, ty, 19) * 0.16f; // Brilho cerâmico quente para velas
                }
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 2.6f, normalScale: 0.95f);
        _materialCache[key] = mat;
        return mat;
    }

    // ── 4. ParquetEspinhadePeixe ──────────────────────────────────────────────

    public static StandardMaterial3D ParquetEspinhadePeixe(Vector3? uvScale = null)
    {
        var scale = uvScale ?? new Vector3(9, 6, 1);
        string key = $"ParquetEspinhadePeixe_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                // Padrão herringbone clássico em tacos 16x4 alternados
                int bx = x / 16;
                int by = y / 16;
                bool horizontal = ((bx + by) % 2) == 0;
                int lx = x % 16;
                int ly = y % 16;

                int plankId = horizontal ? (ly / 4) : (lx / 4);
                bool seam = horizontal
                    ? (ly % 4 == 0 || lx == 0)
                    : (lx % 4 == 0 || ly == 0);

                float grain = horizontal
                    ? Mathf.Sin(lx * 0.65f + plankId * 2.1f) * 0.03f
                    : Mathf.Sin(ly * 0.65f + plankId * 2.1f) * 0.03f;
                float tone = (Hash01(bx * 7 + plankId, by * 11, 29) - 0.5f) * 0.12f;

                if (seam)
                {
                    albedo.SetPixel(x, y, new Color(0.11f, 0.065f, 0.045f));
                    height[x, y] = 0.28f;
                    rough[x, y] = 0.65f;
                }
                else
                {
                    Color wood = new(
                        Mathf.Clamp(0.32f + tone + grain, 0.14f, 0.58f),
                        Mathf.Clamp(0.19f + tone * 0.7f + grain, 0.08f, 0.40f),
                        Mathf.Clamp(0.13f + tone * 0.5f + grain * 0.5f, 0.06f, 0.30f));

                    albedo.SetPixel(x, y, wood);
                    height[x, y] = 0.76f + grain;
                    rough[x, y] = 0.11f + Math.Abs(tone) * 0.4f; // Verniz espelhado ~0.12!
                }
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 2.0f, normalScale: 0.75f, metallic: 0.18f);
        mat.MetallicSpecular = 0.92f;
        _materialCache[key] = mat;
        return mat;
    }

    // ── 5. TabuasDeckMadeira ──────────────────────────────────────────────────

    public static StandardMaterial3D TabuasDeckMadeira(Vector3? uvScale = null)
    {
        var scale = uvScale ?? new Vector3(4, 3, 1);
        string key = $"TabuasDeckMadeira_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            int plank = y / 8;
            int ly = y % 8;
            int splitX = (plank * 23 + 17) % W;

            for (int x = 0; x < W; x++)
            {
                bool gap = ly == 0 || Math.Abs(x - splitX) == 0;
                bool nail = (ly == 2 || ly == 6) && (Math.Abs(x - splitX) == 2 || x == 3 || x == 60);

                if (gap)
                {
                    albedo.SetPixel(x, y, new Color(0.04f, 0.035f, 0.055f));
                    height[x, y] = 0.05f;
                    rough[x, y] = 0.98f;
                }
                else if (nail)
                {
                    albedo.SetPixel(x, y, new Color(0.18f, 0.16f, 0.20f));
                    height[x, y] = 0.92f;
                    rough[x, y] = 0.42f;
                }
                else
                {
                    float plankTone = (Hash01(plank, 3, 83) - 0.5f) * 0.10f;
                    float grain = Mathf.Sin(x * 0.25f + plank * 3.7f) * 0.03f + (Hash01(x / 2, y, 13) - 0.5f) * 0.04f;

                    // Nó na madeira
                    int knotX = (plank * 19 + 31) % 52 + 6;
                    float knotDist = Mathf.Sqrt((x - knotX) * (x - knotX) * 0.45f + (ly - 4) * (ly - 4));
                    bool knot = knotDist < 1.8f;

                    Color c = new(
                        Mathf.Clamp(0.28f + plankTone + grain, 0.10f, 0.48f),
                        Mathf.Clamp(0.20f + plankTone * 0.8f + grain, 0.08f, 0.36f),
                        Mathf.Clamp(0.15f + plankTone * 0.5f + grain * 0.6f, 0.06f, 0.28f));

                    if (knot) c = c.Darkened(0.36f);
                    // Musgo úmido próximo às frestas
                    if (ly == 1 && Hash01(x / 3, plank, 41) > 0.58f)
                    {
                        c = c.Lerp(new Color(0.08f, 0.28f, 0.24f), 0.48f);
                    }

                    albedo.SetPixel(x, y, c);
                    height[x, y] = knot ? 0.52f : (0.72f + grain * 1.4f);
                    rough[x, y] = ly == 1 ? 0.45f : 0.84f;
                }
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 3.4f, normalScale: 1.15f);
        _materialCache[key] = mat;
        return mat;
    }

    // ── 6. TijoloAparenteDesgastado ───────────────────────────────────────────

    public static StandardMaterial3D TijoloAparenteDesgastado(Color? baseTint = null, Vector3? uvScale = null)
    {
        var tint = baseTint ?? new Color(0.56f, 0.24f, 0.19f);
        var scale = uvScale ?? new Vector3(3, 2, 1);
        string key = $"TijoloDesgastado_{tint.ToHtml()}_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            int row = y / 8;
            int ly = y % 8;
            int offset = (row % 2) * 8;

            for (int x = 0; x < W; x++)
            {
                int col = (x + offset) / 16;
                int lx = (x + offset) % 16;
                bool mortar = ly == 0 || lx == 0;

                // Umidade verde e musgo roxo nas bases (y > 46)
                float baseFactor = Mathf.Clamp((y - 44.0f) / 20.0f, 0.0f, 1.0f);
                float mossNoise = Hash01(x / 2, y / 2, 67);

                if (mortar)
                {
                    Color m = tint.Darkened(0.58f);
                    if (baseFactor > 0.2f && mossNoise > 0.35f)
                        m = m.Lerp(new Color(0.14f, 0.28f, 0.18f), baseFactor * 0.6f);
                    albedo.SetPixel(x, y, m);
                    height[x, y] = 0.15f;
                    rough[x, y] = 0.96f;
                }
                else
                {
                    float brickVar = (Hash01(col, row, 125) - 0.5f) * 0.16f;
                    float micro = (Hash01(x, y, 19) - 0.5f) * 0.06f;
                    Color b = new(
                        Mathf.Clamp(tint.R + brickVar + micro, 0.05f, 1f),
                        Mathf.Clamp(tint.G + brickVar * 0.7f + micro, 0.04f, 1f),
                        Mathf.Clamp(tint.B + brickVar * 0.6f + micro, 0.04f, 1f));

                    if (ly == 1) b = b.Lightened(0.08f);
                    if (ly == 7) b = b.Darkened(0.14f);

                    float rVal = 0.88f + micro;
                    if (baseFactor > 0.1f && mossNoise > 0.42f)
                    {
                        Color stain = mossNoise > 0.74f
                            ? new Color(0.32f, 0.12f, 0.44f) // Musgo roxo do Mangue Invertido
                            : new Color(0.12f, 0.30f, 0.18f); // Umidade verde
                        b = b.Lerp(stain, baseFactor * 0.68f);
                        rVal = 0.48f;
                    }

                    albedo.SetPixel(x, y, b);
                    height[x, y] = 0.76f + brickVar * 0.4f + micro;
                    rough[x, y] = rVal;
                }
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 3.6f, normalScale: 1.25f, triplanar: true);
        _materialCache[key] = mat;
        return mat;
    }

    // ── 7. RebocoDescascado ───────────────────────────────────────────────────

    public static StandardMaterial3D RebocoDescascado(Color paintColor, Vector3? uvScale = null)
    {
        var scale = uvScale ?? new Vector3(3, 2, 1);
        string key = $"RebocoDescascado_{paintColor.ToHtml()}_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                // Duas áreas descascadas expondo tijolos internos
                float p1 = Mathf.Sqrt((x - 20) * (x - 20) * 0.7f + (y - 42) * (y - 42));
                float p2 = Mathf.Sqrt((x - 50) * (x - 50) + (y - 18) * (y - 18) * 1.2f);
                float edgeNoise = Hash01(x / 2, y / 2, 101) * 4.5f;
                bool exposedBrick = (p1 + edgeNoise < 13.5f) || (p2 + edgeNoise < 10.5f);

                if (exposedBrick)
                {
                    int row = y / 8;
                    int offset = (row % 2) * 8;
                    bool mortar = (y % 8 == 0) || ((x + offset) % 16 == 0);
                    Color brick = mortar
                        ? new Color(0.22f, 0.16f, 0.14f)
                        : new Color(0.54f, 0.24f, 0.17f).Darkened(Hash01(x / 8, row, 17) * 0.2f);
                    albedo.SetPixel(x, y, brick);
                    height[x, y] = mortar ? 0.16f : 0.38f;
                    rough[x, y] = 0.93f;
                }
                else
                {
                    float grime = (Hash01(x, y, 211) - 0.5f) * 0.08f;
                    float streak = Hash01(x / 2, 0, 47) * Mathf.Clamp(y / 64.0f, 0f, 1f) * 0.18f;
                    Color plaster = new(
                        Mathf.Clamp(paintColor.R + grime - streak, 0.04f, 1f),
                        Mathf.Clamp(paintColor.G + grime - streak * 0.9f, 0.04f, 1f),
                        Mathf.Clamp(paintColor.B + grime - streak * 0.7f, 0.04f, 1f));

                    // Borda quebrada do reboco com brilho claro
                    bool peelRim = (p1 + edgeNoise < 15.2f) || (p2 + edgeNoise < 12.2f);
                    if (peelRim) plaster = plaster.Lightened(0.14f);

                    albedo.SetPixel(x, y, plaster);
                    height[x, y] = peelRim ? 0.92f : (0.78f + grime);
                    rough[x, y] = 0.85f;
                }
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 3.4f, normalScale: 1.2f, triplanar: true);
        _materialCache[key] = mat;
        return mat;
    }

    // ── 8. AzulejoMetroQuebrado ───────────────────────────────────────────────

    public static StandardMaterial3D AzulejoMetroQuebrado(Vector3? uvScale = null)
    {
        var scale = uvScale ?? new Vector3(4, 2, 1);
        string key = $"AzulejoMetro_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int tx = x / 16;
                int ty = y / 16;
                int lx = x % 16;
                int ly = y % 16;
                bool grout = lx == 0 || ly == 0;
                bool missingTile = (tx == 2 && ty == 1) || (tx == 0 && ty == 3);

                if (missingTile)
                {
                    float g = Hash01(x, y, 37) * 0.07f;
                    albedo.SetPixel(x, y, new Color(0.16f + g, 0.17f + g, 0.19f + g));
                    height[x, y] = 0.20f + g;
                    rough[x, y] = 0.95f;
                }
                else if (grout)
                {
                    albedo.SetPixel(x, y, new Color(0.12f, 0.15f, 0.18f));
                    height[x, y] = 0.22f;
                    rough[x, y] = 0.94f;
                }
                else
                {
                    float tileVar = (Hash01(tx, ty, 59) - 0.5f) * 0.07f;
                    Color tile = new(0.76f + tileVar, 0.80f + tileVar, 0.84f + tileVar);
                    float rVal = 0.18f; // Azulejo esmaltado brilhante!
                    float hVal = 0.84f;

                    // Rachadura diagonal em alguns azulejos
                    if ((tx == 1 && ty == 2 && Math.Abs(lx - ly) == 0)
                        || (tx == 3 && ty == 0 && Math.Abs(lx + ly - 14) == 0))
                    {
                        tile = new Color(0.18f, 0.20f, 0.24f);
                        hVal = 0.30f;
                        rVal = 0.88f;
                    }

                    // Manchas de limo verde nas partes baixas
                    if (y > 42 && Hash01(x / 2, y / 2, 131) > 0.52f)
                    {
                        tile = tile.Lerp(new Color(0.12f, 0.36f, 0.24f), 0.58f);
                        rVal = 0.42f;
                    }

                    albedo.SetPixel(x, y, tile);
                    height[x, y] = hVal;
                    rough[x, y] = rVal;
                }
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 3.2f, normalScale: 1.1f, triplanar: true);
        _materialCache[key] = mat;
        return mat;
    }

    // ── 9A. TelhaBarro ────────────────────────────────────────────────────────

    public static StandardMaterial3D TelhaBarro(Vector3? uvScale = null)
    {
        var scale = uvScale ?? new Vector3(5, 2, 1);
        string key = $"TelhaBarro_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 32, H = 32;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            int lap = y % 8;
            for (int x = 0; x < W; x++)
            {
                float wave = Mathf.Sin(x * Mathf.Pi / 4.0f) * 0.5f + 0.5f;
                float stain = (Hash01(x / 4, y / 8, 73) - 0.5f) * 0.14f;
                Color c = new(
                    Mathf.Clamp(0.46f + wave * 0.14f + stain, 0.15f, 0.78f),
                    Mathf.Clamp(0.20f + wave * 0.08f + stain * 0.5f, 0.08f, 0.45f),
                    Mathf.Clamp(0.13f + wave * 0.05f, 0.05f, 0.30f));

                if (lap == 0) c = c.Darkened(0.42f);
                if (lap == 1) c = c.Lightened(0.10f);

                albedo.SetPixel(x, y, c);
                height[x, y] = (lap == 0 ? 0.15f : 0.35f + wave * 0.58f);
                rough[x, y] = 0.84f - wave * 0.10f;
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 3.8f, normalScale: 1.25f);
        _materialCache[key] = mat;
        return mat;
    }

    // ── 9B. ZincoEnferrujado ──────────────────────────────────────────────────

    public static StandardMaterial3D ZincoEnferrujado(Vector3? uvScale = null)
    {
        var scale = uvScale ?? new Vector3(4, 2, 1);
        string key = $"ZincoEnferrujado_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float corrugation = Mathf.Sin(x * Mathf.Pi / 4.0f) * 0.5f + 0.5f;
                float rustPatch = Hash01(x / 4, y / 4, 223) * 0.65f + Hash01(x, y, 31) * 0.35f;
                bool isRust = rustPatch > 0.64f;
                bool seamY = y % 32 == 0;

                Color metal = new Color(0.38f, 0.42f, 0.47f).Lerp(new Color(0.56f, 0.60f, 0.66f), corrugation);
                Color rust = new Color(0.48f, 0.21f, 0.09f).Lerp(new Color(0.64f, 0.30f, 0.11f), Hash01(x, y, 7));

                Color c = isRust ? metal.Lerp(rust, 0.82f) : metal;
                if (seamY) c = c.Darkened(0.40f);

                albedo.SetPixel(x, y, c);
                height[x, y] = seamY ? 0.15f : (0.28f + corrugation * 0.65f);
                rough[x, y] = isRust ? 0.90f : (0.34f + (1.0f - corrugation) * 0.18f);
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 3.8f, normalScale: 1.25f, metallic: 0.48f);
        _materialCache[key] = mat;
        return mat;
    }

    // ── 10. ChapaContainerMaritimo ────────────────────────────────────────────

    public static StandardMaterial3D ChapaContainerMaritimo(Color containerColor, Vector3? uvScale = null)
    {
        var scale = uvScale ?? new Vector3(3, 1, 1);
        string key = $"ChapaContainer_{containerColor.ToHtml()}_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            bool frameBorder = y < 5 || y > 58;
            for (int x = 0; x < W; x++)
            {
                bool verticalFrame = x < 4 || x > 59;
                float rib = ((x % 8) is 1 or 2 or 3) ? 1.0f : ((x % 8) is 0 or 4 ? 0.55f : 0.18f);
                float rustNoise = Hash01(x / 2, y / 3, 413);
                bool rustEdge = (frameBorder || verticalFrame || y > 50) && rustNoise > 0.52f;
                bool scratch = Hash01(x, y, 91) > 0.94f;

                Color c = frameBorder || verticalFrame
                    ? containerColor.Darkened(0.22f)
                    : containerColor.Darkened(0.20f).Lerp(containerColor.Lightened(0.14f), rib);

                float rVal = 0.44f;
                if (rustEdge)
                {
                    c = c.Lerp(new Color(0.52f, 0.22f, 0.09f), 0.76f);
                    rVal = 0.90f;
                }
                else if (scratch)
                {
                    c = c.Lightened(0.28f);
                    rVal = 0.28f;
                }

                albedo.SetPixel(x, y, c);
                height[x, y] = (frameBorder || verticalFrame) ? 0.88f : (0.25f + rib * 0.65f);
                rough[x, y] = rVal;
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 3.6f, normalScale: 1.2f, metallic: 0.46f);
        _materialCache[key] = mat;
        return mat;
    }

    // ── 11. ConcretoGrafitado ─────────────────────────────────────────────────

    public static StandardMaterial3D ConcretoGrafitado(Vector3? uvScale = null)
    {
        var scale = uvScale ?? new Vector3(2, 2, 1);
        string key = $"ConcretoGrafitado_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 64;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        Color[] sprayPalette =
        {
            new(0.0f, 0.96f, 0.83f),  // Ciano
            new(1.0f, 0.12f, 0.56f),  // Magenta
            new(1.0f, 0.86f, 0.12f),  // Amarelo
            new(0.95f, 0.96f, 1.0f)   // Branco
        };

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float n = Hash01(x, y, 79) * 0.08f;
                bool joint = x == 32 || y == 32;
                Color c = joint
                    ? new Color(0.14f, 0.14f, 0.18f)
                    : new Color(0.29f + n, 0.30f + n, 0.35f + n);
                float hVal = joint ? 0.20f : (0.68f + n);
                float rVal = 0.88f;

                // Tags e manchas de spray pixelado
                float tag1 = Mathf.Sqrt((x - 18) * (x - 18) * 0.45f + (y - 22) * (y - 22));
                float tag2 = Mathf.Sqrt((x - 44) * (x - 44) * 0.55f + (y - 42) * (y - 42));
                float tag3 = Mathf.Sqrt((x - 36) * (x - 36) * 0.35f + (y - 18) * (y - 18));

                if (tag1 < 9.5f + Hash01(x, y, 5) * 2.5f)
                {
                    c = c.Lerp(sprayPalette[0], tag1 < 7.0f ? 0.88f : 0.45f);
                    rVal = 0.62f;
                }
                if (tag2 < 10.5f + Hash01(x, y, 9) * 2.5f)
                {
                    c = c.Lerp(sprayPalette[1], tag2 < 7.5f ? 0.88f : 0.45f);
                    rVal = 0.62f;
                }
                if (tag3 < 7.0f + Hash01(x, y, 11) * 2.0f)
                {
                    c = c.Lerp(sprayPalette[2], 0.82f);
                    rVal = 0.62f;
                }
                // Contorno branco pixelado estilo graffiti throw-up
                if ((tag1 is >= 7.0f and <= 8.2f) || (tag2 is >= 7.5f and <= 8.8f))
                {
                    c = sprayPalette[3];
                }

                albedo.SetPixel(x, y, c);
                height[x, y] = hVal;
                rough[x, y] = rVal;
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 2.4f, normalScale: 0.9f);
        _materialCache[key] = mat;
        return mat;
    }

    // ── Materiais Complementares para Arquitetura Composta & Level Dressing ───

    public static StandardMaterial3D PortaEnrolarMetalica(Color? tint = null, Vector3? uvScale = null)
    {
        var baseCol = tint ?? new Color(0.24f, 0.28f, 0.34f);
        var scale = uvScale ?? new Vector3(2, 2, 1);
        string key = $"PortaEnrolar_{baseCol.ToHtml()}_{scale}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 32, H = 32;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            int slat = y % 4;
            for (int x = 0; x < W; x++)
            {
                float grit = Hash01(x, y, 61) * 0.08f;
                Color c = slat switch
                {
                    0 => baseCol.Darkened(0.45f),
                    1 => baseCol.Lightened(0.14f),
                    _ => baseCol
                };
                if (y > 24 && Hash01(x / 2, y, 17) > 0.55f)
                    c = c.Lerp(new Color(0.46f, 0.20f, 0.10f), 0.65f); // Ferrugem inferior

                albedo.SetPixel(x, y, new Color(
                    Mathf.Clamp(c.R + grit, 0, 1),
                    Mathf.Clamp(c.G + grit, 0, 1),
                    Mathf.Clamp(c.B + grit, 0, 1)));
                height[x, y] = slat == 0 ? 0.15f : (slat == 1 ? 0.92f : 0.62f);
                rough[x, y] = 0.44f + grit;
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, scale, normalStrength: 3.6f, normalScale: 1.15f, metallic: 0.52f);
        _materialCache[key] = mat;
        return mat;
    }

    public static StandardMaterial3D BueiroMetalico()
    {
        const string key = "BueiroMetalico";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 32, H = 32;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                bool border = x < 3 || x > 28 || y < 3 || y > 28;
                bool slot = !border && (x % 4 == 1 || x % 4 == 2) && y > 4 && y < 27 && y != 15 && y != 16;
                if (slot)
                {
                    albedo.SetPixel(x, y, new Color(0.02f, 0.02f, 0.04f));
                    height[x, y] = 0.04f;
                    rough[x, y] = 0.96f;
                }
                else
                {
                    float r = Hash01(x, y, 19);
                    Color iron = new Color(0.22f, 0.23f, 0.27f).Lerp(new Color(0.40f, 0.22f, 0.14f), r > 0.68f ? 0.55f : 0f);
                    albedo.SetPixel(x, y, iron);
                    height[x, y] = border ? 0.88f : 0.76f;
                    rough[x, y] = 0.55f;
                }
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, Vector3.One, normalStrength: 4.0f, normalScale: 1.25f, metallic: 0.65f);
        _materialCache[key] = mat;
        return mat;
    }

    public static StandardMaterial3D CascaMangueComVeias(Color? veinColor = null)
    {
        var vein = veinColor ?? new Color(0.75f, 0.12f, 0.28f);
        string key = $"CascaMangueVeias_{vein.ToHtml()}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 32, H = 32;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                bool ridge = (x + (y / 3)) % 5 == 0;
                bool isVein = (x + (y / 2)) % 11 == 0 && Hash01(x, y / 2, 43) > 0.25f;
                Color bark = ridge ? new Color(0.11f, 0.09f, 0.13f) : new Color(0.22f, 0.17f, 0.20f);
                if (isVein) bark = bark.Lerp(vein, 0.72f);

                albedo.SetPixel(x, y, bark);
                height[x, y] = ridge ? 0.22f : (isVein ? 0.88f : 0.68f);
                rough[x, y] = isVein ? 0.35f : 0.90f;
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, new Vector3(2, 3, 1), normalStrength: 3.6f, normalScale: 1.2f);
        _materialCache[key] = mat;
        return mat;
    }

    public static StandardMaterial3D PedraMuseuColuna(Color? tint = null)
    {
        var col = tint ?? new Color(0.68f, 0.64f, 0.74f);
        string key = $"PedraMuseu_{col.ToHtml()}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 32, H = 32;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float flute = Mathf.Sin(x * Mathf.Pi / 4.0f) * 0.5f + 0.5f;
                float vein = Hash01(x / 2, y / 2, 89) * 0.08f;
                Color c = col.Darkened(0.16f).Lerp(col.Lightened(0.10f), flute);
                c = new Color(Mathf.Clamp(c.R - vein, 0, 1), Mathf.Clamp(c.G - vein, 0, 1), Mathf.Clamp(c.B - vein * 0.6f, 0, 1));
                albedo.SetPixel(x, y, c);
                height[x, y] = 0.30f + flute * 0.60f;
                rough[x, y] = 0.42f;
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, new Vector3(2, 3, 1), normalStrength: 2.8f, normalScale: 1.0f);
        _materialCache[key] = mat;
        return mat;
    }

    public static StandardMaterial3D XilogravuraCordel(int variant = 0)
    {
        string key = $"Xilogravura_{variant}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 32, H = 40;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        Color paper = variant % 2 == 0 ? new Color(0.88f, 0.80f, 0.62f) : new Color(0.74f, 0.84f, 0.82f);
        Color ink = new(0.08f, 0.05f, 0.12f);

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                bool frame = x < 3 || x > W - 4 || y < 3 || y > H - 4;
                bool borderInk = x == 4 || x == W - 5 || y == 4 || y == H - 5;
                int cx = x - W / 2;
                int cy = y - H / 2;
                bool art = !frame && (
                    borderInk
                    || (Math.Abs(cx) < 8 && Math.Abs(cy) < 10 && ((cx * cx + cy * cy) % 9 < 4))
                    || (y > 28 && y < 34 && x > 6 && x < W - 6 && (x % 3 != 0)));

                Color c = frame ? new Color(0.32f, 0.18f, 0.10f) : (art ? ink : paper);
                albedo.SetPixel(x, y, c);
                height[x, y] = frame ? 0.90f : (art ? 0.56f : 0.62f);
                rough[x, y] = frame ? 0.50f : 0.86f;
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, Vector3.One, normalStrength: 2.2f, normalScale: 0.8f);
        _materialCache[key] = mat;
        return mat;
    }

    public static StandardMaterial3D SombrinhaFrevoMaterial(int variant = 0)
    {
        string key = $"SombrinhaFrevo_{variant}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 32, H = 16;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        Color[] colors =
        {
            new(0.98f, 0.16f, 0.24f), // Vermelho
            new(1.0f, 0.86f, 0.12f),  // Amarelo
            new(0.10f, 0.78f, 0.34f), // Verde
            new(0.12f, 0.52f, 0.98f)  // Azul
        };

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int slice = ((x / 4) + variant) % 4;
                bool rib = x % 4 == 0;
                Color c = rib ? colors[slice].Darkened(0.35f) : colors[slice];
                if (y > 13) c = Colors.White;
                albedo.SetPixel(x, y, c);
                height[x, y] = rib ? 0.88f : 0.62f;
                rough[x, y] = 0.52f;
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, Vector3.One, normalStrength: 2.0f, normalScale: 0.75f);
        mat.EmissionEnabled = true;
        mat.Emission = colors[variant % 4];
        mat.EmissionEnergyMultiplier = 0.35f;
        _materialCache[key] = mat;
        return mat;
    }

    public static StandardMaterial3D FitaK7Material(Color labelColor)
    {
        string key = $"FitaK7_{labelColor.ToHtml()}";
        if (_materialCache.TryGetValue(key, out var cached)) return cached;

        const int W = 32, H = 20;
        var albedo = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var height = new float[W, H];
        var rough = new float[W, H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                bool label = x is >= 3 and <= 28 && y is >= 3 and <= 13;
                bool window = x is >= 9 and <= 22 && y is >= 6 and <= 11;
                bool reel1 = (x - 12) * (x - 12) + (y - 8) * (y - 8) <= 4;
                bool reel2 = (x - 19) * (x - 19) + (y - 8) * (y - 8) <= 4;

                Color c = new(0.10f, 0.09f, 0.16f);
                if (label) c = labelColor;
                if (window) c = new Color(0.04f, 0.05f, 0.09f);
                if (reel1 || reel2) c = new Color(0.95f, 0.96f, 1.0f);

                albedo.SetPixel(x, y, c);
                height[x, y] = window ? 0.35f : 0.78f;
                rough[x, y] = window ? 0.16f : 0.45f;
            }
        }

        var mat = BuildPbrMaterial(albedo, height, rough, Vector3.One, normalStrength: 2.0f, normalScale: 0.8f);
        mat.EmissionEnabled = true;
        mat.Emission = labelColor;
        mat.EmissionEnergyMultiplier = 0.55f;
        _materialCache[key] = mat;
        return mat;
    }

    // ── Texturas 2D Pixel-Art para Folhagem, Fitas e Skyline Panorâmico ───────

    public static Texture2D GetMangueFoliageTexture(Color baseColor, Color tipColor)
    {
        string key = $"Folhagem_{baseColor.ToHtml()}_{tipColor.ToHtml()}";
        if (_textureCache.TryGetValue(key, out var cached)) return cached;

        const int W = 32, H = 32;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                img.SetPixel(x, y, new Color(0, 0, 0, 0));
            }
        }

        // Desenha 7 lâminas/folhas orgânicas saindo da base (y = 31) para cima
        int[] bases = { 5, 9, 13, 16, 19, 23, 27 };
        int[] heights = { 17, 23, 27, 29, 26, 22, 16 };
        float[] leans = { -0.35f, -0.22f, -0.08f, 0.04f, 0.14f, 0.24f, 0.36f };

        for (int i = 0; i < bases.Length; i++)
        {
            int h = heights[i];
            for (int dy = 0; dy < h; dy++)
            {
                float t = dy / (float)h;
                int y = H - 1 - dy;
                int cx = Mathf.Clamp((int)(bases[i] + leans[i] * dy), 1, W - 2);
                int halfWidth = t < 0.65f ? 1 : 0;

                Color col = baseColor.Lerp(tipColor, t);
                for (int dx = -halfWidth; dx <= halfWidth; dx++)
                {
                    int px = Mathf.Clamp(cx + dx, 0, W - 1);
                    Color pixelCol = dx == 0 ? col : col.Darkened(0.22f);
                    img.SetPixel(px, y, new Color(pixelCol.R, pixelCol.G, pixelCol.B, 1.0f));
                }
            }
        }

        var tex = ImageTexture.CreateFromImage(img);
        _textureCache[key] = tex;
        return tex;
    }

    public static Texture2D GetTerreiroRibbonTexture()
    {
        const string key = "FitasTerreiroTex";
        if (_textureCache.TryGetValue(key, out var cached)) return cached;

        const int W = 64, H = 32;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        Color[] palette =
        {
            new(1.0f, 0.18f, 0.28f),
            new(1.0f, 0.84f, 0.14f),
            new(0.0f, 0.92f, 0.82f),
            new(0.98f, 0.96f, 0.92f),
            new(0.75f, 0.26f, 1.0f),
            new(0.18f, 0.86f, 0.42f)
        };

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                img.SetPixel(x, y, new Color(0, 0, 0, 0));
            }
        }

        // Cordão superior + fitas penduradas de comprimentos variados
        for (int x = 0; x < W; x++)
        {
            img.SetPixel(x, 0, new Color(0.92f, 0.86f, 0.72f, 1));
            img.SetPixel(x, 1, new Color(0.72f, 0.64f, 0.52f, 1));
        }

        for (int i = 0; i < 16; i++)
        {
            int sx = i * 4 + 1;
            int len = 14 + (int)(Hash01(i, 7, 19) * 16);
            Color col = palette[i % palette.Length];
            for (int y = 2; y < Math.Min(H, len); y++)
            {
                img.SetPixel(sx, y, col);
                if (sx + 1 < W) img.SetPixel(sx + 1, y, col.Darkened(0.14f));
            }
        }

        var tex = ImageTexture.CreateFromImage(img);
        _textureCache[key] = tex;
        return tex;
    }

    public static Texture2D GetRecifeSkylineTexture(string preset)
    {
        string key = $"Skyline_{preset}";
        if (_textureCache.TryGetValue(key, out var cached)) return cached;

        const int W = 160, H = 64;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                img.SetPixel(x, y, new Color(0, 0, 0, 0));

        Color silhouette = preset switch
        {
            "Floresta" => new Color(0.03f, 0.08f, 0.11f, 1.0f),
            "Porto"    => new Color(0.06f, 0.03f, 0.12f, 1.0f),
            "Museu"    => new Color(0.07f, 0.03f, 0.14f, 1.0f),
            _          => new Color(0.05f, 0.04f, 0.12f, 1.0f)
        };

        Color windowWarm = new(1.0f, 0.78f, 0.34f, 1.0f);
        Color windowCyan = new(0.0f, 0.96f, 0.83f, 1.0f);
        Color windowPink = new(1.0f, 0.15f, 0.56f, 1.0f);

        var rng = new Random(preset.GetHashCode() ^ 2026);

        if (preset == "Floresta")
        {
            // Silhueta densa de copas e raízes gigantes da Lagoa do Araçá
            for (int x = 0; x < W; x++)
            {
                int canopy = (int)(26 + Mathf.Sin(x * 0.14f) * 10 + Mathf.Sin(x * 0.37f) * 6 + rng.Next(0, 4));
                for (int y = H - 1; y >= Math.Max(4, H - canopy); y--)
                {
                    Color c = silhouette;
                    if (y == H - canopy + 2 && rng.NextDouble() > 0.82)
                        c = windowCyan.Darkened(0.25f); // Esporos/cogumelos distantes
                    img.SetPixel(x, y, c);
                }
            }
        }
        else
        {
            // Prédios de Recife, torres de caixa d'água, pontes e guindastes
            int cursor = 0;
            while (cursor < W)
            {
                int bw = rng.Next(8, 18);
                int bh = preset == "Ibura"
                    ? rng.Next(12, 34) + (cursor * 16 / W) // Morro subindo
                    : rng.Next(14, 48);
                bh = Math.Clamp(bh, 10, H - 6);

                for (int x = cursor; x < Math.Min(W, cursor + bw); x++)
                {
                    for (int y = H - 1; y >= H - bh; y--)
                    {
                        Color c = silhouette;
                        bool winGrid = (x - cursor) >= 2 && (x - cursor) <= bw - 3
                                    && (x - cursor) % 3 == 0 && (y % 4 == 0)
                                    && y > H - bh + 3 && y < H - 4;
                        if (winGrid && Hash01(x, y, 55) > 0.62f)
                        {
                            c = preset == "Porto"
                                ? (Hash01(x, y, 9) > 0.5f ? windowCyan : windowPink)
                                : (Hash01(x, y, 9) > 0.72f ? windowCyan : windowWarm);
                        }
                        img.SetPixel(x, y, c);
                    }
                }

                // Antena ou guindaste portuário no topo
                if (preset == "Porto" && rng.NextDouble() > 0.55 && cursor + 4 < W)
                {
                    int ax = cursor + bw / 2;
                    for (int y = Math.Max(2, H - bh - 14); y < H - bh; y++)
                        img.SetPixel(ax, y, silhouette);
                    for (int bx = Math.Max(0, ax - 10); bx < Math.Min(W, ax + 12); bx++)
                        img.SetPixel(bx, Math.Max(2, H - bh - 12), silhouette);
                    img.SetPixel(ax, Math.Max(2, H - bh - 14), windowPink);
                }

                cursor += bw + rng.Next(0, 3);
            }
        }

        var tex = ImageTexture.CreateFromImage(img);
        _textureCache[key] = tex;
        return tex;
    }

    // ── Núcleo PBR: Gera Albedo + Sobel NormalMap + RoughnessTexture ──────────

    public static StandardMaterial3D BuildPbrMaterial(
        Image albedoImg,
        float[,] heightMap,
        float[,] roughnessMap,
        Vector3 uvScale,
        float normalStrength = 3.0f,
        float normalScale = 1.0f,
        float metallic = 0.0f,
        bool triplanar = false)
    {
        int w = albedoImg.GetWidth();
        int h = albedoImg.GetHeight();

        var normalImg = GenerateNormalMapFromHeight(heightMap, w, h, normalStrength);
        var roughImg = GenerateRoughnessImage(roughnessMap, w, h);

        return new StandardMaterial3D
        {
            AlbedoTexture = ImageTexture.CreateFromImage(albedoImg),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            NormalEnabled = true,
            NormalTexture = ImageTexture.CreateFromImage(normalImg),
            NormalScale = normalScale,
            Roughness = 1.0f,
            RoughnessTexture = ImageTexture.CreateFromImage(roughImg),
            RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Red,
            Metallic = metallic,
            Uv1Scale = uvScale,
            Uv1Triplanar = triplanar
        };
    }

    private static Image GenerateNormalMapFromHeight(float[,] height, int w, int h, float strength)
    {
        var normalImg = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);

        for (int y = 0; y < h; y++)
        {
            int ym = (y - 1 + h) % h;
            int yp = (y + 1) % h;

            for (int x = 0; x < w; x++)
            {
                int xm = (x - 1 + w) % w;
                int xp = (x + 1) % w;

                // Filtro Sobel tileável (wrap-around nas bordas)
                float tl = height[xm, ym];
                float t  = height[x,  ym];
                float tr = height[xp, ym];
                float l  = height[xm, y];
                float r  = height[xp, y];
                float bl = height[xm, yp];
                float b  = height[x,  yp];
                float br = height[xp, yp];

                float dx = (tr + 2f * r + br) - (tl + 2f * l + bl);
                float dy = (bl + 2f * b + br) - (tl + 2f * t + tr);

                var n = new Vector3(-dx * strength, -dy * strength, 1.0f).Normalized();
                normalImg.SetPixel(x, y, new Color(
                    n.X * 0.5f + 0.5f,
                    n.Y * 0.5f + 0.5f,
                    n.Z * 0.5f + 0.5f,
                    1.0f));
            }
        }

        return normalImg;
    }

    private static Image GenerateRoughnessImage(float[,] rough, int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float r = Mathf.Clamp(rough[x, y], 0.04f, 1.0f);
                img.SetPixel(x, y, new Color(r, r, r, 1.0f));
            }
        }
        return img;
    }

    private static float Hash01(int x, int y, int seed)
    {
        unchecked
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            n ^= n >> 16;
            return (n & 0x7FFFFFFF) / (float)0x7FFFFFFF;
        }
    }
}
