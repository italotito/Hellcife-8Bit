using System.Globalization;
using System.Text;
using DungeonVTT.Core;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;
using Godot;

namespace HellcifeBit.Client3D.Rendering;

/// <summary>
/// Resolvedor centralizado e inteligente de texturas 32-bit (Filter = Nearest) entre HellcifeBit.Core e Godot 4.
/// Opera em cascata de 4 níveis:
///  1. Caminho direto (converte /img/... ou sprites/... para res://Assets/img/...)
///  2. Índice normalizado de todos os arquivos em res://Assets/ (sem acentos/espaços/hífens/underscores)
///  3. Match parcial por palavras-chave e sinônimos na pasta correta (monstros/, mapas/, npc/, armas/)
///  4. Fallback limpo com silhueta pixel-art transparente (nunca bloco magenta sólido) + GD.PushWarning.
/// </summary>
public static class AssetResolver3D
{
    private record IndexedAsset(string ResPath, string NormalizedStem, string[] Tokens, string Category);

    private static readonly Dictionary<string, Texture2D> _textureCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly List<IndexedAsset> _index = new();
    private static readonly Dictionary<string, string> _exactNormalized = new(StringComparer.Ordinal);
    private static bool _indexed;

    private static readonly HashSet<string> _stopWords = new(StringComparer.Ordinal)
    {
        "de", "da", "do", "dos", "das", "o", "a", "os", "as", "e", "em", "no", "na", "nos", "nas",
        "um", "uma", "com", "para", "por", "mapa", "area", "estagio", "nivel", "invertido", "invertida"
    };

    private static readonly Dictionary<string, string[]> _synonyms = new(StringComparer.Ordinal)
    {
        ["alado"] = new[] { "voador", "mutante" },
        ["voador"] = new[] { "alado" },
        ["caranguejo"] = new[] { "carangueijo" },
        ["carangueijo"] = new[] { "caranguejo" },
        ["pirinho"] = new[] { "pirinho", "miniboss" },
        ["boqueirao"] = new[] { "boqueirao", "skate" },
        ["av"] = new[] { "avenida", "recife" },
        ["hidrocolosso"] = new[] { "hidro", "colosso", "tejipio" },
        ["guardiao"] = new[] { "colosso", "vazio" }
    };

    // ── API Pública de Alto Nível ─────────────────────────────────────────────

    public static Texture2D ResolveMonsterTexture(Monstro? monstro)
    {
        if (monstro == null)
            return GetOrCreateFallbackSilhouette("MonstroNulo");

        EnsureIndexed();

        string key = $"monster|{monstro.ImagemArquivo}|{monstro.Nome}";
        if (_textureCache.TryGetValue(key, out var cached)) return cached;

        // Nível 1: Caminho direto (Core usa "sprites/Monstros/X.png" ou "/img/sprites/Monstros/X.png")
        var tex = TryResolveDirectPath(monstro.ImagemArquivo, "sprites/Monstros");

        // Nível 2: Índice normalizado pelo nome do arquivo ou nome do monstro
        tex ??= TryResolveNormalized(System.IO.Path.GetFileNameWithoutExtension(monstro.ImagemArquivo ?? string.Empty), "monstros");
        tex ??= TryResolveNormalized(monstro.Nome, "monstros");

        // Nível 3: Match parcial por palavras-chave na pasta de monstros
        tex ??= TryResolveByKeywords(monstro.Nome, monstro.ImagemArquivo, "monstros");

        // Nível 4: Fallback limpo com silhueta transparente estilizada + aviso no Output
        if (tex == null)
        {
            GD.PushWarning($"[AssetResolver3D] Sprite de monstro não encontrado para '{monstro.Nome}' (ImagemArquivo='{monstro.ImagemArquivo}'). Usando silhueta pixel-art limpa.");
            tex = GetOrCreateFallbackSilhouette(monstro.Nome);
        }

        _textureCache[key] = tex;
        return tex;
    }

    public static Texture2D ResolveMapTexture(Estagio? estagio, Mapa? mapa = null)
    {
        EnsureIndexed();

        string imgPath = estagio?.ImagemFundo ?? string.Empty;
        string stageName = estagio?.Nome ?? string.Empty;
        string mapName = mapa?.Nome ?? string.Empty;
        string key = $"map|{imgPath}|{stageName}|{mapName}";
        if (_textureCache.TryGetValue(key, out var cached)) return cached;

        // Nível 1: Caminho direto (/img/mapas/Mapa_Sudene_Invertido.png -> res://Assets/img/mapas/...)
        var tex = TryResolveDirectPath(imgPath, "mapas");

        // Nível 2: Índice normalizado pelo nome do arquivo ou nome da área
        tex ??= TryResolveNormalized(System.IO.Path.GetFileNameWithoutExtension(imgPath), "mapas");
        tex ??= TryResolveNormalized(stageName, "mapas");

        // Nível 3: Match parcial por palavras-chave (primeiro pelo nome do estágio, depois do mapa)
        tex ??= TryResolveByKeywords($"{stageName} {mapName}", imgPath, "mapas");

        // Nível 4: Fallback atmosférico limpo (nunca Oficina hardcoded e nunca caixa rosa)
        if (tex == null)
        {
            GD.PushWarning($"[AssetResolver3D] Arte de mapa não encontrada para '{mapName} / {stageName}' (ImagemFundo='{imgPath}'). Usando panorama noturno procedural.");
            tex = GetOrCreateFallbackMapBackdrop(stageName);
        }

        _textureCache[key] = tex;
        return tex;
    }

    public static Texture2D ResolveNpcTexture(Npc? npc)
    {
        if (npc == null) return GetOrCreateFallbackSilhouette("Npc");
        EnsureIndexed();

        string key = $"npc|{npc.ImagemArquivo}|{npc.Nome}";
        if (_textureCache.TryGetValue(key, out var cached)) return cached;

        var tex = TryResolveDirectPath(npc.ImagemArquivo, "sprites/NPC");
        tex ??= TryResolveNormalized(System.IO.Path.GetFileNameWithoutExtension(npc.ImagemArquivo ?? string.Empty), "npc");
        tex ??= TryResolveNormalized(npc.Nome, "npc");
        tex ??= TryResolveByKeywords(npc.Nome, npc.ImagemArquivo, "npc");

        if (tex == null)
        {
            GD.PushWarning($"[AssetResolver3D] Sprite de NPC não encontrado para '{npc.Nome}' (ImagemArquivo='{npc.ImagemArquivo}').");
            tex = GetOrCreateFallbackSilhouette(npc.Nome);
        }

        _textureCache[key] = tex;
        return tex;
    }

    public static Texture2D? ResolveItemTexture(ItemBase? item)
    {
        if (item == null) return null;
        EnsureIndexed();

        string key = $"item|{item.ImagemArquivo}|{item.Nome}";
        if (_textureCache.TryGetValue(key, out var cached)) return cached;

        string defaultSub = item.Tipo == TipoItem.Arma ? "Armas" : (item.Tipo == TipoItem.Armadura ? "Armaduras" : "Itens");
        var tex = TryResolveDirectPath(item.ImagemArquivo, defaultSub);
        tex ??= TryResolveNormalized(System.IO.Path.GetFileNameWithoutExtension(item.ImagemArquivo ?? string.Empty), "armas");
        tex ??= TryResolveNormalized(System.IO.Path.GetFileNameWithoutExtension(item.ImagemArquivo ?? string.Empty), "itens");
        tex ??= TryResolveByKeywords(item.Nome, item.ImagemArquivo, item.Tipo == TipoItem.Arma ? "armas" : "itens");

        if (tex == null && item.Tipo == TipoItem.Pocao)
            tex = TryResolveDirectPath("Pocao-Vida.png", "Itens");

        if (tex != null) _textureCache[key] = tex;
        return tex;
    }

    public static Texture2D? ResolveByPathOrName(string? pathOrName, string category = "all")
    {
        if (string.IsNullOrWhiteSpace(pathOrName)) return null;
        EnsureIndexed();

        var tex = TryResolveDirectPath(pathOrName, string.Empty);
        tex ??= TryResolveNormalized(System.IO.Path.GetFileNameWithoutExtension(pathOrName), category);
        tex ??= TryResolveByKeywords(pathOrName, pathOrName, category);
        return tex;
    }

    public static string ResolveCutsceneVideoPath(string? videoCutscene)
    {
        if (string.IsNullOrWhiteSpace(videoCutscene)) return string.Empty;

        string fileName = System.IO.Path.GetFileName(videoCutscene.Replace('\\', '/'));
        string stem = System.IO.Path.GetFileNameWithoutExtension(fileName);

        // Godot VideoStreamTheora (.ogv) nativo tem prioridade
        string[] ogvCandidates =
        {
            $"res://Assets/Videos/{stem}.ogv",
            $"res://Assets/img/mapas/Cenas/{stem}.ogv"
        };
        foreach (var path in ogvCandidates)
        {
            if (ResourceLoader.Exists(path) || Godot.FileAccess.FileExists(path))
                return path;
        }

        // Mantém referência do .mp4 caso plugin/codec esteja presente
        string[] mp4Candidates =
        {
            $"res://Assets/img/mapas/Cenas/{fileName}",
            $"res://Assets/Videos/{fileName}"
        };
        foreach (var path in mp4Candidates)
        {
            if (ResourceLoader.Exists(path) || Godot.FileAccess.FileExists(path))
                return path;
        }

        return string.Empty;
    }

    // ── Nível 1: Caminho Direto ───────────────────────────────────────────────

    private static Texture2D? TryResolveDirectPath(string? rawPath, string defaultImgSubfolder)
    {
        if (string.IsNullOrWhiteSpace(rawPath)) return null;

        string clean = rawPath.Trim().Replace('\\', '/');
        if (clean.StartsWith("res://", StringComparison.OrdinalIgnoreCase))
        {
            var direct = LoadTextureSafe(clean);
            if (direct != null) return direct;
        }

        string trimmed = clean.TrimStart('/');
        string fileName = System.IO.Path.GetFileName(trimmed);

        var candidates = new List<string>();
        if (trimmed.StartsWith("img/", StringComparison.OrdinalIgnoreCase))
        {
            candidates.Add($"res://Assets/{trimmed}");
        }
        else
        {
            candidates.Add($"res://Assets/img/{trimmed}");
        }

        if (!string.IsNullOrWhiteSpace(defaultImgSubfolder) && !string.IsNullOrWhiteSpace(fileName))
        {
            candidates.Add($"res://Assets/img/{defaultImgSubfolder}/{fileName}");
        }

        // Compatibilidade com as pastas da Fase 2/3
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            candidates.Add($"res://Assets/Sprites/Monstros/{fileName}");
            candidates.Add($"res://Assets/Mapas/{fileName}");
            candidates.Add($"res://Assets/Sprites/NPC/{fileName}");
            candidates.Add($"res://Assets/Sprites/Herois/{fileName}");
            candidates.Add($"res://Assets/Armas/{fileName}");
            candidates.Add($"res://Assets/Itens/{fileName}");
        }

        foreach (var c in candidates)
        {
            var tex = LoadTextureSafe(c);
            if (tex != null) return tex;
        }

        return null;
    }

    // ── Nível 2: Índice Normalizado ───────────────────────────────────────────

    private static Texture2D? TryResolveNormalized(string? label, string preferredCategory)
    {
        string norm = NormalizeKey(label);
        if (string.IsNullOrEmpty(norm)) return null;

        // Prioriza a categoria desejada
        var inCat = _index.FirstOrDefault(a =>
            (preferredCategory == "all" || a.Category == preferredCategory)
            && a.NormalizedStem == norm);
        if (inCat != null)
        {
            return LoadTextureSafe(inCat.ResPath);
        }

        if (_exactNormalized.TryGetValue(norm, out var anyPath))
        {
            return LoadTextureSafe(anyPath);
        }

        return null;
    }

    // ── Nível 3: Match Parcial por Palavras-Chave ─────────────────────────────

    private static Texture2D? TryResolveByKeywords(string? displayName, string? rawPath, string category)
    {
        var queryTokens = Tokenize($"{displayName} {System.IO.Path.GetFileNameWithoutExtension(rawPath ?? string.Empty)}");
        if (queryTokens.Length == 0) return null;

        // Expande sinônimos conhecidos (ex: alado -> voador, caranguejo -> carangueijo)
        var expanded = new HashSet<string>(queryTokens, StringComparer.Ordinal);
        foreach (var tok in queryTokens)
        {
            if (_synonyms.TryGetValue(tok, out var syns))
            {
                foreach (var s in syns) expanded.Add(s);
            }
        }

        IndexedAsset? best = null;
        int bestScore = 0;

        foreach (var asset in _index)
        {
            if (category != "all" && asset.Category != category)
                continue;

            int score = 0;
            foreach (var q in expanded)
            {
                if (q.Length < 3) continue;
                if (asset.Tokens.Contains(q))
                {
                    score += 14;
                }
                else if (asset.NormalizedStem.Contains(q, StringComparison.Ordinal))
                {
                    score += 9;
                }
                else if (asset.Tokens.Any(t => t.Length >= 4 && (t.StartsWith(q, StringComparison.Ordinal) || q.StartsWith(t, StringComparison.Ordinal))))
                {
                    score += 6;
                }
            }

            // Bônus leve para arquivos dentro de Assets/img/ (árvore canônica do Blazor)
            if (score > 0 && asset.ResPath.StartsWith("res://Assets/img/", StringComparison.OrdinalIgnoreCase))
                score += 1;

            if (score > bestScore)
            {
                bestScore = score;
                best = asset;
            }
        }

        return (best != null && bestScore >= 9) ? LoadTextureSafe(best.ResPath) : null;
    }

    // ── Indexação de res://Assets/ ────────────────────────────────────────────

    public static void EnsureIndexed()
    {
        if (_indexed) return;
        _indexed = true;
        _index.Clear();
        _exactNormalized.Clear();

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. Varredura via DirAccess (funciona tanto no Editor quanto em build .pck exportado)
        ScanDirAccess("res://Assets", seen);

        // 2. Complemento via filesystem físico (pega PNGs recém-copiados antes da reimportação da Godot)
        string globalRoot = ProjectSettings.GlobalizePath("res://Assets");
        if (System.IO.Directory.Exists(globalRoot))
        {
            foreach (string file in System.IO.Directory.EnumerateFiles(globalRoot, "*.*", System.IO.SearchOption.AllDirectories))
            {
                string ext = System.IO.Path.GetExtension(file).ToLowerInvariant();
                if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp")) continue;

                string rel = file.Substring(globalRoot.Length).TrimStart('\\', '/').Replace('\\', '/');
                string resPath = $"res://Assets/{rel}";
                RegisterIndexedFile(resPath, seen);
            }
        }
    }

    private static void ScanDirAccess(string resDir, HashSet<string> seen)
    {
        using var dir = DirAccess.Open(resDir);
        if (dir == null) return;

        dir.ListDirBegin();
        while (true)
        {
            string entry = dir.GetNext();
            if (string.IsNullOrEmpty(entry)) break;
            if (entry.StartsWith('.')) continue;

            string full = $"{resDir}/{entry}";
            if (dir.CurrentIsDir())
            {
                ScanDirAccess(full, seen);
            }
            else
            {
                string lower = entry.ToLowerInvariant();
                if (lower.EndsWith(".png") || lower.EndsWith(".jpg") || lower.EndsWith(".jpeg") || lower.EndsWith(".webp"))
                {
                    RegisterIndexedFile(full, seen);
                }
            }
        }
        dir.ListDirEnd();
    }

    private static void RegisterIndexedFile(string resPath, HashSet<string> seen)
    {
        if (!seen.Add(resPath)) return;

        string stem = System.IO.Path.GetFileNameWithoutExtension(resPath);
        string norm = NormalizeKey(stem);
        if (string.IsNullOrEmpty(norm)) return;

        string lower = resPath.ToLowerInvariant();
        string category = lower.Contains("/monstros/") ? "monstros"
                        : lower.Contains("/mapas/")    ? "mapas"
                        : lower.Contains("/npc/")      ? "npc"
                        : lower.Contains("/armas/")    ? "armas"
                        : lower.Contains("/itens/") || lower.Contains("/armaduras/") ? "itens"
                        : lower.Contains("/herois/")   ? "herois"
                        : "outros";

        var tokens = Tokenize(stem);
        _index.Add(new IndexedAsset(resPath, norm, tokens, category));

        // Mantém preferência pela pasta canônica Assets/img/
        if (!_exactNormalized.ContainsKey(norm) || resPath.StartsWith("res://Assets/img/", StringComparison.OrdinalIgnoreCase))
        {
            _exactNormalized[norm] = resPath;
        }
    }

    // ── Carregamento Seguro (ResourceLoader + Fallback direto de disco) ───────

    public static Texture2D? LoadTextureSafe(string resPath)
    {
        if (string.IsNullOrWhiteSpace(resPath)) return null;
        if (_textureCache.TryGetValue(resPath, out var cached)) return cached;

        if (ResourceLoader.Exists(resPath))
        {
            var loaded = ResourceLoader.Load<Texture2D>(resPath);
            if (loaded != null)
            {
                _textureCache[resPath] = loaded;
                return loaded;
            }
        }

        string globalPath = ProjectSettings.GlobalizePath(resPath);
        if (System.IO.File.Exists(globalPath))
        {
            var img = new Image();
            if (img.Load(globalPath) == Error.Ok)
            {
                var tex = ImageTexture.CreateFromImage(img);
                _textureCache[resPath] = tex;
                return tex;
            }
        }

        return null;
    }

    // ── Nível 4: Fallbacks Limpos (Zero Caixas Magenta!) ──────────────────────

    private static Texture2D GetOrCreateFallbackSilhouette(string label)
    {
        string key = "__fallback_silhouette__";
        if (_textureCache.TryGetValue(key, out var cached)) return cached;

        const int W = 32, H = 40;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int dx = x - 16;
                int dyHead = y - 11;
                int dyBody = y - 25;

                bool head = dx * dx + dyHead * dyHead <= 42;
                bool body = (dx * dx * 1.4f + dyBody * dyBody * 0.65f) <= 95 && y < 38;
                bool feet = y is >= 35 and <= 39 && (Math.Abs(dx + 5) <= 2 || Math.Abs(dx - 5) <= 2);

                if (head || body || feet)
                {
                    bool rim = (dx * dx + dyHead * dyHead >= 30 && head) || (Math.Abs(dx) >= 8 && body);
                    Color c = rim ? new Color(0.18f, 0.72f, 0.76f, 0.96f) : new Color(0.10f, 0.06f, 0.20f, 0.96f);
                    // Olhos cianos brilhantes na silhueta espectral
                    if (y is >= 10 and <= 12 && (Math.Abs(dx + 3) <= 1 || Math.Abs(dx - 3) <= 1))
                        c = new Color(0.0f, 0.96f, 0.86f, 1.0f);
                    img.SetPixel(x, y, c);
                }
                else
                {
                    img.SetPixel(x, y, new Color(0, 0, 0, 0));
                }
            }
        }

        var tex = ImageTexture.CreateFromImage(img);
        _textureCache[key] = tex;
        return tex;
    }

    private static Texture2D GetOrCreateFallbackMapBackdrop(string seedLabel)
    {
        string key = $"__fallback_map_{NormalizeKey(seedLabel)}__";
        if (_textureCache.TryGetValue(key, out var cached)) return cached;

        const int W = 128, H = 72;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        for (int y = 0; y < H; y++)
        {
            float t = y / (float)H;
            Color sky = new Color(0.08f, 0.02f, 0.18f).Lerp(new Color(0.04f, 0.16f, 0.24f), t);
            for (int x = 0; x < W; x++)
            {
                bool ground = y > 52;
                img.SetPixel(x, y, ground ? new Color(0.05f, 0.06f, 0.11f) : sky);
            }
        }

        var tex = ImageTexture.CreateFromImage(img);
        _textureCache[key] = tex;
        return tex;
    }

    // ── Normalização & Tokenização (NormalizationForm.FormD) ──────────────────

    public static string NormalizeKey(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        string decomposed = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (char ch in decomposed)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.NonSpacingMark) continue;

            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
        }
        return sb.ToString();
    }

    private static string[] Tokenize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Array.Empty<string>();

        // Insere espaço antes de letras maiúsculas em CamelCase (ex: "MuricocaDengue" -> "Muricoca Dengue")
        var spaced = new StringBuilder(text.Length * 2);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (i > 0 && char.IsUpper(c) && char.IsLower(text[i - 1]))
            {
                spaced.Append(' ');
            }
            spaced.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }

        var parts = spaced.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var tokens = new List<string>();
        foreach (var raw in parts)
        {
            string norm = NormalizeKey(raw);
            if (norm.Length >= 2 && !_stopWords.Contains(norm))
            {
                tokens.Add(norm);
            }
        }
        return tokens.Distinct(StringComparer.Ordinal).ToArray();
    }
}
