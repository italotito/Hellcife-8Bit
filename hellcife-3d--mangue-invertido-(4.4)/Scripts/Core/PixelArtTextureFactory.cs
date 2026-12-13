using DungeonVTT.Core;
using DungeonVTT.Core.Enums;
using Godot;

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
    /// Aplica uma textura pixel-art a um Sprite3D normalizando PixelSize para atingir a altura 3D desejada.
    /// </summary>
    public static void ApplySpriteTexture(Sprite3D sprite, string resPath, float targetWorldHeight = 1.35f, Color? fallbackColor = null)
    {
        var tex = LoadTexture(resPath) ?? CreateSolidPixelFallback(fallbackColor ?? new Color(0.2f, 0.85f, 0.9f));
        sprite.Texture = tex;
        sprite.TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
        sprite.Billboard = BaseMaterial3D.BillboardModeEnum.FixedY;
        sprite.Shaded = true;
        sprite.AlphaCut = SpriteBase3D.AlphaCutMode.OpaquePrepass;
        sprite.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;

        int h = Math.Max(1, tex.GetHeight());
        sprite.PixelSize = targetWorldHeight / h;
    }

    public static string GetHeroSpritePath(ClassePersonagem classe) => classe switch
    {
        ClassePersonagem.Guerreiro  => "res://Assets/Sprites/Herois/guerreiro_sprite.png",
        ClassePersonagem.Mago       => "res://Assets/Sprites/Herois/mago_sprite.png",
        ClassePersonagem.Ladino     => "res://Assets/Sprites/Herois/ladino_sprite.png",
        ClassePersonagem.Clerigo    => "res://Assets/Sprites/Herois/Clerigo.png",
        ClassePersonagem.Paladino   => "res://Assets/Sprites/Herois/paladino.png",
        ClassePersonagem.Druida     => "res://Assets/Sprites/Herois/druida_sprite.png",
        ClassePersonagem.Bardo      => "res://Assets/Sprites/Herois/bardo_sprite2.png",
        ClassePersonagem.Monge      => "res://Assets/Sprites/Herois/monge_sprite.png",
        ClassePersonagem.Ranger     => "res://Assets/Sprites/Herois/ranger.png",
        ClassePersonagem.Feiticeiro => "res://Assets/Sprites/Herois/feiticeiro_sprite.png",
        ClassePersonagem.Necromante => "res://Assets/Sprites/Herois/necromante.png",
        _                           => "res://Assets/Sprites/Herois/guerreiro_sprite.png"
    };

    public static Texture2D? LoadItemIcon(ItemBase item)
    {
        string fileName = System.IO.Path.GetFileName(item.ImagemArquivo ?? string.Empty);
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            string[] candidates =
            {
                $"res://Assets/Armas/{fileName}",
                $"res://Assets/Itens/{fileName}",
                $"res://Assets/UI/{fileName}"
            };

            foreach (var path in candidates)
            {
                var tex = LoadTexture(path);
                if (tex != null) return tex;
            }
        }

        // Fallbacks temáticos conhecidos
        if (item.Tipo == TipoItem.Pocao)
            return LoadTexture("res://Assets/Itens/Pocao-Vida.png");
        if (item.Nome.Contains("Tomo", StringComparison.OrdinalIgnoreCase))
            return LoadTexture("res://Assets/Armas/TomoArcano-nivel-1.png");

        return null;
    }

    // ── Materiais Procedurais Pixel-Art 32-bit (Nearest, prontos para troca por PNG) ──

    public static StandardMaterial3D CreateAsphaltMaterial(Vector3? uvScale = null)
    {
        var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        var rng = new Random(1994);

        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float n = (float)rng.NextDouble();
                Color c = new(0.11f + n * 0.04f, 0.115f + n * 0.04f, 0.16f + n * 0.05f);

                // Rachaduras escuras no asfalto do Ipsep
                bool crack = (x == y / 2 + 6 && y > 4 && y < 26)
                          || (y == 19 && x > 14 && x < 28)
                          || (x == 22 && y > 18 && y < 29);
                if (crack)
                    c = new Color(0.04f, 0.045f, 0.07f);

                // Poça úmida sutil (reflexo ciano noturno)
                if ((x - 8) * (x - 8) + (y - 24) * (y - 24) < 12)
                    c = c.Lerp(new Color(0.08f, 0.22f, 0.28f), 0.35f);

                img.SetPixel(x, y, c);
            }
        }

        return BuildPixelMaterial(img, roughness: 0.78f, uvScale: uvScale ?? new Vector3(10, 7, 1));
    }

    public static StandardMaterial3D CreateSidewalkMaterial(Vector3? uvScale = null)
    {
        var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        var rng = new Random(2026);

        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float n = (float)rng.NextDouble() * 0.05f;
                Color c = new(0.28f + n, 0.27f + n, 0.33f + n);

                // Rejunte de placas de calçada 16x16
                if (x % 16 == 0 || y % 16 == 0)
                    c = new Color(0.13f, 0.12f, 0.18f);
                else if (x % 16 == 1 || y % 16 == 1)
                    c = new Color(0.36f, 0.35f, 0.42f);

                img.SetPixel(x, y, c);
            }
        }

        return BuildPixelMaterial(img, roughness: 0.9f, uvScale: uvScale ?? new Vector3(12, 2, 1));
    }

    public static StandardMaterial3D CreateBrickWallMaterial(Color baseTint, Vector3? uvScale = null)
    {
        var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        var rng = new Random(125);

        for (int y = 0; y < 32; y++)
        {
            int row = y / 8;
            int offset = (row % 2) * 8;
            for (int x = 0; x < 32; x++)
            {
                bool mortar = (y % 8 == 0) || ((x + offset) % 16 == 0);
                if (mortar)
                {
                    img.SetPixel(x, y, baseTint.Darkened(0.55f));
                }
                else
                {
                    float jitter = ((float)rng.NextDouble() - 0.5f) * 0.12f;
                    var brick = new Color(
                        Mathf.Clamp(baseTint.R + jitter, 0f, 1f),
                        Mathf.Clamp(baseTint.G + jitter, 0f, 1f),
                        Mathf.Clamp(baseTint.B + jitter, 0f, 1f));
                    img.SetPixel(x, y, brick);
                }
            }
        }

        return BuildPixelMaterial(img, roughness: 0.92f, uvScale: uvScale ?? new Vector3(4, 2, 1));
    }

    public static StandardMaterial3D CreateTileRoofMaterial(Vector3? uvScale = null)
    {
        var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool ridge = x % 4 == 0;
                bool lap = y % 8 == 0;
                Color c = new(0.42f, 0.19f, 0.14f);
                if (ridge) c = c.Lightened(0.14f);
                if (lap) c = c.Darkened(0.35f);
                img.SetPixel(x, y, c);
            }
        }

        return BuildPixelMaterial(img, roughness: 0.85f, uvScale: uvScale ?? new Vector3(6, 2, 1));
    }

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

        return BuildPixelMaterial(img, roughness: 0.92f, uvScale: new Vector3(3, 1, 1));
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

    private static StandardMaterial3D BuildPixelMaterial(Image img, float roughness, Vector3 uvScale, float metallic = 0.0f)
    {
        var tex = ImageTexture.CreateFromImage(img);
        return new StandardMaterial3D
        {
            AlbedoTexture = tex,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Roughness = roughness,
            Metallic = metallic,
            Uv1Scale = uvScale
        };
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
