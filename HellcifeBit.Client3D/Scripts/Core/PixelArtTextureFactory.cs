using DungeonVTT.Core;
using DungeonVTT.Core.Enums;
using Godot;
using HellcifeBit.Client3D.Rendering;

namespace HellcifeBit.Client3D.Core;

/// <summary>
/// Fábrica de texturas/materiais procedurais pixel-art (Nearest) e resolvedor seguro de assets
/// copiados de HellcifeBit.Blazor para HellcifeBit.Client3D/Assets.
/// </summary>
public static class PixelArtTextureFactory
{
    /// <summary>
    /// Carrega uma Texture2D do projeto Godot. Se o arquivo ainda não foi importado pelo editor (.import),
    /// faz fallback automático carregando o PNG direto via Image.LoadFromFile.
    /// </summary>
    public static Texture2D? LoadTexture(string resPath)
    {
        if (string.IsNullOrWhiteSpace(resPath))
            return null;

        if (ResourceLoader.Exists(resPath))
        {
            var loaded = ResourceLoader.Load<Texture2D>(resPath);
            if (loaded != null)
                return loaded;
        }

        string globalPath = ProjectSettings.GlobalizePath(resPath);
        if (System.IO.File.Exists(globalPath))
        {
            var img = new Image();
            if (img.Load(globalPath) == Error.Ok)
            {
                return ImageTexture.CreateFromImage(img);
            }
        }

        return null;
    }

    /// <summary>
    /// Aplica uma textura pixel-art a um Sprite3D normalizando PixelSize para atingir a altura 3D desejada
    /// e opcionalmente acopla o shader customizado sprite_fx.gdshader (flash + outline 1px + Y-Billboard shaded).
    /// </summary>
    public static ShaderMaterial? ApplySpriteTexture(
        Sprite3D sprite,
        string resPath,
        float targetWorldHeight = 1.35f,
        Color? fallbackColor = null,
        bool attachSpriteFxShader = false)
    {
        var tex = LoadTexture(resPath) ?? AssetResolver3D.ResolveByPathOrName(resPath) ?? CreateSolidPixelFallback(fallbackColor ?? new Color(0.2f, 0.85f, 0.9f));
        return ApplyTextureDirect(sprite, tex, targetWorldHeight, attachSpriteFxShader, anchorFeet: false);
    }

    /// <summary>
    /// Aplica diretamente uma Texture2D já resolvida (via AssetResolver3D) a um Sprite3D,
    /// com suporte opcional a ancoragem na base dos pés (Centered = false, Offset = (-w/2, 0)).
    /// </summary>
    public static ShaderMaterial? ApplyTextureDirect(
        Sprite3D sprite,
        Texture2D tex,
        float targetWorldHeight = 1.50f,
        bool attachSpriteFxShader = true,
        bool anchorFeet = false)
    {
        sprite.Texture = tex;
        sprite.TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
        sprite.Billboard = BaseMaterial3D.BillboardModeEnum.FixedY;
        sprite.Shaded = true;
        sprite.AlphaCut = SpriteBase3D.AlphaCutMode.OpaquePrepass;
        sprite.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;

        int w = Math.Max(1, tex.GetWidth());
        int h = Math.Max(1, tex.GetHeight());
        sprite.PixelSize = targetWorldHeight / h;

        if (anchorFeet)
        {
            sprite.Centered = false;
            sprite.Offset = new Vector2(-w / 2.0f, 0.0f);
            sprite.Position = Vector3.Zero;
        }
        else
        {
            sprite.Centered = true;
            sprite.Offset = Vector2.Zero;
        }

        if (!attachSpriteFxShader)
        {
            sprite.MaterialOverride = null;
            return null;
        }

        var mat = CreateSpriteFxMaterial(tex);
        if (mat != null)
        {
            sprite.MaterialOverride = mat;
        }
        return mat;
    }

    /// <summary>Cria um ShaderMaterial individual baseado em sprite_fx.gdshader para flash e contorno 1px.</summary>
    public static ShaderMaterial? CreateSpriteFxMaterial(Texture2D texture)
    {
        var shader = ResourceLoader.Load<Shader>("res://Assets/Shaders/sprite_fx.gdshader");
        if (shader == null) return null;

        var mat = new ShaderMaterial { Shader = shader };
        mat.SetShaderParameter("albedo_tex", texture);
        mat.SetShaderParameter("flip_h", false);
        mat.SetShaderParameter("tint_color", Colors.White);
        mat.SetShaderParameter("flash_amount", 0.0f);
        mat.SetShaderParameter("flash_color", Colors.White);
        mat.SetShaderParameter("outline_enabled", false);
        mat.SetShaderParameter("outline_color", new Color(0.0f, 0.9608f, 0.8314f, 1.0f));
        float outlineThickness = Mathf.Clamp(texture.GetWidth() / 160.0f, 1.0f, 7.0f);
        mat.SetShaderParameter("outline_thickness", outlineThickness);
        return mat;
    }

    public static ShaderMaterial? CreateMangueFogMaterial(float opacity = 0.42f)
    {
        var shader = ResourceLoader.Load<Shader>("res://Assets/Shaders/mangue_fog.gdshader");
        if (shader == null) return null;

        var mat = new ShaderMaterial { Shader = shader };
        mat.SetShaderParameter("fog_opacity", opacity);
        return mat;
    }

    public static ShaderMaterial? CreatePuddleWaterMaterial()
    {
        var shader = ResourceLoader.Load<Shader>("res://Assets/Shaders/puddle_water.gdshader");
        if (shader == null) return null;

        return new ShaderMaterial { Shader = shader };
    }

    public static ShaderMaterial? CreateCosmicVortexSkyMaterial(
        Color? abyssColor = null,
        Color? magentaColor = null,
        Color? cyanColor = null,
        bool enableLightning = false)
    {
        var shader = ResourceLoader.Load<Shader>("res://Assets/Shaders/cosmic_vortex_sky.gdshader");
        if (shader == null) return null;

        var mat = new ShaderMaterial { Shader = shader };
        if (abyssColor.HasValue) mat.SetShaderParameter("color_abyss", abyssColor.Value);
        if (magentaColor.HasValue) mat.SetShaderParameter("color_magenta", magentaColor.Value);
        if (cyanColor.HasValue) mat.SetShaderParameter("color_cyan", cyanColor.Value);
        mat.SetShaderParameter("lightning_enabled", enableLightning ? 1.0f : 0.0f);
        return mat;
    }

    public static ShaderMaterial? CreateWindSwayFoliageMaterial(
        Texture2D texture,
        float swayStrength = 0.14f,
        bool invertAnchor = false,
        Color? emissionColor = null,
        float emissionStrength = 0.0f)
    {
        var shader = ResourceLoader.Load<Shader>("res://Assets/Shaders/wind_sway_foliage.gdshader");
        if (shader == null) return null;

        var mat = new ShaderMaterial { Shader = shader };
        mat.SetShaderParameter("albedo_tex", texture);
        mat.SetShaderParameter("sway_strength", swayStrength);
        mat.SetShaderParameter("invert_anchor", invertAnchor);
        if (emissionColor.HasValue) mat.SetShaderParameter("emission_color", emissionColor.Value);
        mat.SetShaderParameter("emission_strength", emissionStrength);
        return mat;
    }

    public static ShaderMaterial? CreateWaterReflectionMaterial(
        Color? deepColor = null,
        Color? shallowColor = null,
        Color? sheenColor = null,
        float emissionIntensity = 0.24f,
        float whirlpoolStrength = 0.0f,
        float pixelGrid = 112.0f)
    {
        var shader = ResourceLoader.Load<Shader>("res://Assets/Shaders/water_reflection_pixel.gdshader");
        if (shader == null) return null;

        var mat = new ShaderMaterial { Shader = shader };
        if (deepColor.HasValue) mat.SetShaderParameter("deep_color", deepColor.Value);
        if (shallowColor.HasValue) mat.SetShaderParameter("shallow_color", shallowColor.Value);
        if (sheenColor.HasValue) mat.SetShaderParameter("sheen_color", sheenColor.Value);
        mat.SetShaderParameter("emission_intensity", emissionIntensity);
        mat.SetShaderParameter("whirlpool_strength", whirlpoolStrength);
        mat.SetShaderParameter("pixel_grid", pixelGrid);
        return mat;
    }

    public static string GetHeroSpritePath(ClassePersonagem classe) => classe switch
    {
        ClassePersonagem.Guerreiro  => "res://Assets/Sprites/Herois/guerreiro.png",
        ClassePersonagem.Mago       => "res://Assets/Sprites/Herois/mago.png",
        ClassePersonagem.Ladino     => "res://Assets/Sprites/Herois/ladino.png",
        ClassePersonagem.Clerigo    => "res://Assets/Sprites/Herois/Clerigo.png",
        ClassePersonagem.Paladino   => "res://Assets/Sprites/Herois/paladino.png",
        ClassePersonagem.Druida     => "res://Assets/Sprites/Herois/druida.png",
        ClassePersonagem.Bardo      => "res://Assets/Sprites/Herois/bardo.png",
        ClassePersonagem.Monge      => "res://Assets/Sprites/Herois/monge.png",
        ClassePersonagem.Ranger     => "res://Assets/Sprites/Herois/ranger.png",
        ClassePersonagem.Feiticeiro => "res://Assets/Sprites/Herois/feiticeiro.png",
        ClassePersonagem.Necromante => "res://Assets/Sprites/Herois/necromante.png",
        _                           => "res://Assets/Sprites/Herois/guerreiro.png"
    };

    public static Texture2D? LoadItemIcon(ItemBase item)
        => AssetResolver3D.ResolveItemTexture(item);

    // ── Materiais Procedurais Pixel-Art 32-bit PBR (delegados ao ProceduralPixelTextureFactory com cache) ──

    public static StandardMaterial3D CreateAsphaltMaterial(Vector3? uvScale = null)
        => ProceduralPixelTextureFactory.AsfaltoRachado(uvScale ?? new Vector3(10, 7, 1));

    public static StandardMaterial3D CreateSidewalkMaterial(Vector3? uvScale = null)
        => ProceduralPixelTextureFactory.CalcadaPedraPortuguesa(uvScale ?? new Vector3(12, 2, 1));

    public static StandardMaterial3D CreateBrickWallMaterial(Color baseTint, Vector3? uvScale = null)
        => ProceduralPixelTextureFactory.TijoloAparenteDesgastado(baseTint, uvScale ?? new Vector3(4, 2, 1));

    public static StandardMaterial3D CreateTileRoofMaterial(Vector3? uvScale = null)
        => ProceduralPixelTextureFactory.TelhaBarro(uvScale ?? new Vector3(6, 2, 1));

    public static StandardMaterial3D CreateTireRubberMaterial()
    {
        var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool tread = (x + y) % 4 == 0;
                Color c = tread ? new Color(0.14f, 0.15f, 0.18f) : new Color(0.06f, 0.065f, 0.085f);
                img.SetPixel(x, y, c);
            }
        }

        return BuildPixelMaterial(img, roughness: 0.92f, uvScale: new Vector3(3, 1, 1), normalSeed: 777, normalFreq: 0.30f, normalBumpStrength: 10.0f, normalScale: 1.25f);
    }

    public static StandardMaterial3D CreateConeMaterial()
    {
        var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        for (int y = 0; y < 16; y++)
        {
            bool stripe = y is >= 6 and <= 9;
            Color c = stripe ? new Color(0.92f, 0.94f, 0.96f) : new Color(0.95f, 0.36f, 0.08f);
            for (int x = 0; x < 16; x++)
                img.SetPixel(x, y, c);
        }

        return BuildPixelMaterial(img, roughness: 0.65f, uvScale: Vector3.One);
    }

    public static StandardMaterial3D CreateMetalBarrelMaterial(Color tint)
    {
        var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        for (int y = 0; y < 16; y++)
        {
            bool rib = y is 4 or 11;
            Color c = rib ? tint.Lightened(0.18f) : tint;
            if (y is 5 or 12) c = tint.Darkened(0.28f);
            for (int x = 0; x < 16; x++)
                img.SetPixel(x, y, c);
        }

        return BuildPixelMaterial(img, roughness: 0.52f, uvScale: Vector3.One, metallic: 0.35f);
    }

    public static StandardMaterial3D CreateWoodCrateMaterial()
    {
        var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool frame = x is 0 or 1 or 14 or 15 || y is 0 or 1 or 14 or 15 || x == y;
                bool plank = y % 4 == 0;
                Color c = new(0.45f, 0.29f, 0.16f);
                if (plank) c = c.Darkened(0.25f);
                if (frame) c = new Color(0.35f, 0.22f, 0.11f);
                img.SetPixel(x, y, c);
            }
        }

        return BuildPixelMaterial(img, roughness: 0.88f, uvScale: Vector3.One);
    }

    public static StandardMaterial3D CreateEmissiveNeonMaterial(Color color, float energy = 2.6f)
    {
        return new StandardMaterial3D
        {
            AlbedoColor = color,
            EmissionEnabled = true,
            Emission = color,
            EmissionEnergyMultiplier = energy,
            Roughness = 0.25f,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest
        };
    }

    // ── Materiais Adicionais dos 6 Biomas de Recife (Fase 4B) ─────────────────

    public static StandardMaterial3D CreateConcreteMaterial(Color? tint = null, Vector3? uvScale = null)
    {
        Color baseCol = tint ?? new Color(0.38f, 0.39f, 0.44f);
        var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        var rng = new Random(404);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float d = ((float)rng.NextDouble() - 0.5f) * 0.08f;
                img.SetPixel(x, y, new Color(
                    Mathf.Clamp(baseCol.R + d, 0, 1),
                    Mathf.Clamp(baseCol.G + d, 0, 1),
                    Mathf.Clamp(baseCol.B + d, 0, 1)));
            }
        return BuildPixelMaterial(img, roughness: 0.92f, uvScale: uvScale ?? new Vector3(2, 2, 1), normalSeed: 404, normalFreq: 0.24f, normalBumpStrength: 6.0f, normalScale: 0.85f);
    }

    public static StandardMaterial3D CreateZincRoofMaterial()
        => ProceduralPixelTextureFactory.ZincoEnferrujado(new Vector3(4, 2, 1));

    public static StandardMaterial3D CreateCorrugatedContainerMaterial(Color baseTint)
        => ProceduralPixelTextureFactory.ChapaContainerMaritimo(baseTint, new Vector3(3, 1, 1));

    public static StandardMaterial3D CreateMangroveBarkMaterial()
        => ProceduralPixelTextureFactory.CascaMangueComVeias();

    public static StandardMaterial3D CreateLagoonDeckWoodMaterial(Vector3? uvScale = null)
        => ProceduralPixelTextureFactory.TabuasDeckMadeira(uvScale ?? new Vector3(4, 3, 1));

    public static StandardMaterial3D CreateWaxedFrevoFloorMaterial(Vector3? uvScale = null)
        => ProceduralPixelTextureFactory.ParquetEspinhadePeixe(uvScale ?? new Vector3(10, 7, 1));

    public static StandardMaterial3D CreateClayTerracottaMaterial()
    {
        var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        var rng = new Random(1010);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float d = ((float)rng.NextDouble() - 0.5f) * 0.09f;
                img.SetPixel(x, y, new Color(
                    Mathf.Clamp(0.72f + d, 0, 1),
                    Mathf.Clamp(0.38f + d, 0, 1),
                    Mathf.Clamp(0.24f + d, 0, 1)));
            }
        return BuildPixelMaterial(img, roughness: 0.84f, uvScale: Vector3.One, normalSeed: 1010, normalFreq: 0.25f, normalBumpStrength: 6.0f, normalScale: 0.85f);
    }

    public static StandardMaterial3D CreateToxicSludgeMaterial(Color glowColor)
    {
        var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                bool swirl = ((x * x + y * y) % 11) < 3;
                Color c = swirl ? glowColor : glowColor.Darkened(0.62f);
                img.SetPixel(x, y, c);
            }

        var mat = BuildPixelMaterial(img, roughness: 0.12f, uvScale: new Vector3(8, 6, 1), metallic: 0.18f);
        mat.EmissionEnabled = true;
        mat.Emission = glowColor;
        mat.EmissionEnergyMultiplier = 0.85f;
        return mat;
    }

    public static StandardMaterial3D CreateRustedMetalMaterial(Color? tint = null)
    {
        Color baseCol = tint ?? new Color(0.32f, 0.24f, 0.20f);
        var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        var rng = new Random(1212);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                bool rust = rng.Next(100) < 35;
                img.SetPixel(x, y, rust ? new Color(0.46f, 0.22f, 0.12f) : baseCol);
            }
        return BuildPixelMaterial(img, roughness: 0.68f, uvScale: new Vector3(2, 2, 1), metallic: 0.55f, normalSeed: 1212, normalFreq: 0.28f, normalBumpStrength: 8.5f, normalScale: 1.0f);
    }

    private static StandardMaterial3D BuildPixelMaterial(
        Image img,
        float roughness,
        Vector3 uvScale,
        float metallic = 0.0f,
        int? normalSeed = null,
        float normalFreq = 0.18f,
        float normalBumpStrength = 6.0f,
        float normalScale = 0.8f)
    {
        var tex = ImageTexture.CreateFromImage(img);
        var mat = new StandardMaterial3D
        {
            AlbedoTexture = tex,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Roughness = roughness,
            Metallic = metallic,
            Uv1Scale = uvScale
        };

        if (normalSeed.HasValue)
        {
            var noise = new FastNoiseLite
            {
                Seed = normalSeed.Value,
                NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin,
                Frequency = normalFreq
            };

            var normalTex = new NoiseTexture2D
            {
                Width = 32,
                Height = 32,
                Seamless = true,
                AsNormalMap = true,
                BumpStrength = normalBumpStrength,
                Noise = noise
            };

            mat.NormalEnabled = true;
            mat.NormalTexture = normalTex;
            mat.NormalScale = normalScale;
        }

        return mat;
    }

    private static ImageTexture CreateSolidPixelFallback(Color color)
    {
        var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                bool border = x == 0 || y == 0 || x == 31 || y == 31;
                img.SetPixel(x, y, border ? Colors.White : color);
            }
        }
        return ImageTexture.CreateFromImage(img);
    }
}
