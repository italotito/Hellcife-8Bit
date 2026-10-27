namespace DungeonVTT.Core.Services;

/// <summary>
/// Motor central de dados do VTT.
/// Uma única instância deve ser compartilhada pela aplicação (Singleton no DI).
/// Mantém histórico de rolagens e expõe evento para a UI reagir.
/// </summary>
public class MotorRpg
{
    private readonly Random _rng;
    private readonly List<ResultadoRolagem> _historico = new();

    /// <summary>Disparado a cada rolagem — a UI pode logar ou animar.</summary>
    public event Action<ResultadoRolagem>? AoRolar;

    public IReadOnlyList<ResultadoRolagem> Historico => _historico.AsReadOnly();

    /// <param name="seed">Seed opcional — útil para testes determinísticos.</param>
    public MotorRpg(int? seed = null)
    {
        _rng = seed.HasValue ? new Random(seed.Value) : new Random();
    }

    // ── Rolagens Básicas ──────────────────────────────────────────────────────

    /// <summary>Rola N dados de F faces e soma um modificador.</summary>
    public ResultadoRolagem Rolar(int faces, int quantidade = 1, int modificador = 0, string? rotulo = null)
    {
        if (faces < 2) throw new ArgumentException("Um dado precisa ter pelo menos 2 faces.", nameof(faces));
        if (quantidade < 1) throw new ArgumentException("Quantidade mínima é 1.", nameof(quantidade));

        var individuais = new List<int>(quantidade);
        for (int i = 0; i < quantidade; i++)
            individuais.Add(_rng.Next(1, faces + 1));

        var resultado = new ResultadoRolagem
        {
            Faces       = faces,
            Quantidade  = quantidade,
            Modificador = modificador,
            Individuais = individuais,
            Total       = individuais.Sum() + modificador,
            Rotulo      = rotulo ?? $"{quantidade}d{faces}",
            Timestamp   = DateTime.Now
        };

        Registrar(resultado);
        return resultado;
    }

    /// <summary>Atalho para o d20 mais usado no sistema.</summary>
    public ResultadoRolagem RolarD20(int modificador = 0, string? rotulo = null)
        => Rolar(20, 1, modificador, rotulo);

    /// <summary>Rola 2d20 e pega o maior (vantagem).</summary>
    public ResultadoRolagem RolarComVantagem(int modificador = 0, string? rotulo = null)
    {
        int d1 = _rng.Next(1, 21);
        int d2 = _rng.Next(1, 21);
        int escolhido = Math.Max(d1, d2);

        var resultado = new ResultadoRolagem
        {
            Faces       = 20,
            Quantidade  = 2,
            Modificador = modificador,
            Individuais = [d1, d2],
            Total       = escolhido + modificador,
            Rotulo      = rotulo ?? "2d20 (vantagem)",
            Timestamp   = DateTime.Now,
            TipoVantagem = TipoVantagem.Vantagem
        };

        Registrar(resultado);
        return resultado;
    }

    /// <summary>Rola 2d20 e pega o menor (desvantagem).</summary>
    public ResultadoRolagem RolarComDesvantagem(int modificador = 0, string? rotulo = null)
    {
        int d1 = _rng.Next(1, 21);
        int d2 = _rng.Next(1, 21);
        int escolhido = Math.Min(d1, d2);

        var resultado = new ResultadoRolagem
        {
            Faces       = 20,
            Quantidade  = 2,
            Modificador = modificador,
            Individuais = [d1, d2],
            Total       = escolhido + modificador,
            Rotulo      = rotulo ?? "2d20 (desvantagem)",
            Timestamp   = DateTime.Now,
            TipoVantagem = TipoVantagem.Desvantagem
        };

        Registrar(resultado);
        return resultado;
    }

    // ── Expressões de Dados ───────────────────────────────────────────────────

    /// <summary>
    /// Interpreta uma expressão como "2d6+3" ou "1d8-1".
    /// Suporta: NdF, NdF+M, NdF-M.
    /// </summary>
    public ResultadoRolagem RolarExpressao(string expressao)
    {
        expressao = expressao.Trim().ToLowerInvariant().Replace(" ", "");

        int modificador = 0;
        int sinal = 1;

        // Extrai modificador (+/-)
        int posOp = expressao.IndexOfAny(['+', '-'], 1); // ignora possível '-' no início
        if (posOp > 0)
        {
            sinal = expressao[posOp] == '+' ? 1 : -1;
            modificador = sinal * int.Parse(expressao[(posOp + 1)..]);
            expressao = expressao[..posOp];
        }

        // Separa NdF
        int posd = expressao.IndexOf('d');
        if (posd < 0)
        {
            // Número fixo, sem dados
            int fixo = int.Parse(expressao);
            var fixoResult = new ResultadoRolagem
            {
                Faces = 0, Quantidade = 0, Modificador = modificador,
                Individuais = [], Total = fixo + modificador,
                Rotulo = expressao, Timestamp = DateTime.Now
            };
            Registrar(fixoResult);
            return fixoResult;
        }

        int qtd   = posd > 0 ? int.Parse(expressao[..posd]) : 1;
        int faces = int.Parse(expressao[(posd + 1)..]);

        return Rolar(faces, qtd, modificador, $"{qtd}d{faces}{(modificador != 0 ? (sinal > 0 ? $"+{modificador}" : $"{modificador}") : "")}");
    }

    /// <summary>
    /// Interpreta uma expressão como "2d6+3" ou "1d8-1" retornando o valor MÁXIMO possível de cada dado.
    /// Utilizado pelo Necromancer (personagem de teste onde o dano é sempre máximo).
    /// </summary>
    public ResultadoRolagem RolarExpressaoMaxima(string expressao)
    {
        expressao = expressao.Trim().ToLowerInvariant().Replace(" ", "");

        int modificador = 0;
        int sinal = 1;

        int posOp = expressao.IndexOfAny(['+', '-'], 1);
        if (posOp > 0)
        {
            sinal = expressao[posOp] == '+' ? 1 : -1;
            modificador = sinal * int.Parse(expressao[(posOp + 1)..]);
            expressao = expressao[..posOp];
        }

        int posd = expressao.IndexOf('d');
        if (posd < 0)
        {
            int fixo = int.Parse(expressao);
            var fixoResult = new ResultadoRolagem
            {
                Faces = 0, Quantidade = 0, Modificador = modificador,
                Individuais = [], Total = fixo + modificador,
                Rotulo = expressao, Timestamp = DateTime.Now
            };
            Registrar(fixoResult);
            return fixoResult;
        }

        int qtd   = posd > 0 ? int.Parse(expressao[..posd]) : 1;
        int faces = int.Parse(expressao[(posd + 1)..]);

        var individuais = Enumerable.Repeat(faces, qtd).ToList();
        var resultado = new ResultadoRolagem
        {
            Faces = faces,
            Quantidade = qtd,
            Modificador = modificador,
            Individuais = individuais,
            Total = individuais.Sum() + modificador,
            Rotulo = $"{qtd}d{faces}{(modificador != 0 ? (sinal > 0 ? $"+{modificador}" : $"{modificador}") : "")} (MAX)",
            Timestamp = DateTime.Now
        };

        Registrar(resultado);
        return resultado;
    }

    // ── Conjunto de Atributos (criação de personagem) ─────────────────────────

    /// <summary>
    /// Método 4d6 drop lowest: rola 4d6, descarta o menor.
    /// Retorna array de 6 valores prontos para distribuir nos atributos.
    /// </summary>
    public int[] GerarAtributos()
    {
        var resultados = new int[6];
        for (int i = 0; i < 6; i++)
        {
            var dados = Enumerable.Range(0, 4).Select(_ => _rng.Next(1, 7)).ToList();
            dados.Sort();
            resultados[i] = dados.Skip(1).Sum(); // descarta o menor
        }
        return resultados;
    }

    // ── Animação e Efeitos Visuais ───────────────────────────────────────────

    /// <summary>
    /// Rola dados com simulação de animação/suspense visual.
    /// Executa callbacks intermediários com valores aleatórios antes de entregar o resultado final.
    /// </summary>
    public async Task<ResultadoRolagem> RolarComAnimacaoAsync(
        int faces,
        int quantidade = 1,
        int modificador = 0,
        string? rotulo = null,
        Func<int[], Task>? onFrameAsync = null,
        Action<int[]>? onFrame = null,
        int frames = 3,
        int delayMs = 50)
    {
        if ((onFrame != null || onFrameAsync != null) && frames > 0)
        {
            for (int f = 0; f < frames; f++)
            {
                var frameVals = new int[quantidade];
                for (int i = 0; i < quantidade; i++)
                    frameVals[i] = _rng.Next(1, faces + 1);

                onFrame?.Invoke(frameVals);
                if (onFrameAsync != null) await onFrameAsync(frameVals);
                if (delayMs > 0) await Task.Delay(delayMs);
            }
        }

        return Rolar(faces, quantidade, modificador, rotulo);
    }

    /// <summary>
    /// Versão síncrona mantida para compatibilidade retroativa.
    /// Em ambientes WebAssembly/UI, prefira RolarComAnimacaoAsync para não bloquear a thread.
    /// </summary>
    public ResultadoRolagem RolarComAnimacao(
        int faces,
        int quantidade = 1,
        int modificador = 0,
        string? rotulo = null,
        Action<int[]>? onFrame = null,
        int frames = 3,
        int delayMs = 50)
    {
        if (onFrame != null && frames > 0)
        {
            for (int f = 0; f < frames; f++)
            {
                var frameVals = new int[quantidade];
                for (int i = 0; i < quantidade; i++)
                    frameVals[i] = _rng.Next(1, faces + 1);
                onFrame(frameVals);
                if (delayMs > 0)
                {
                    // Não usa Thread.Sleep em ambientes mono-thread para evitar travamento total da UI
                    Task.Delay(delayMs).GetAwaiter().GetResult();
                }
            }
        }

        return Rolar(faces, quantidade, modificador, rotulo);
    }

    // ── Internos ──────────────────────────────────────────────────────────────

    private void Registrar(ResultadoRolagem resultado)
    {
        _historico.Add(resultado);
        if (_historico.Count > 200) _historico.RemoveAt(0); // evita vazamento
        AoRolar?.Invoke(resultado);
    }
}

// ── Value Objects e Renderização Visual 8-Bit ─────────────────────────────────

public record ResultadoRolagem
{
    public required int Faces { get; init; }
    public required int Quantidade { get; init; }
    public required int Modificador { get; init; }
    public required List<int> Individuais { get; init; }
    public required int Total { get; init; }
    public required string Rotulo { get; init; }
    public required DateTime Timestamp { get; init; }
    public TipoVantagem TipoVantagem { get; init; } = TipoVantagem.Normal;

    /// <summary>
    /// O dado "escolhido" (maior com vantagem, menor com desvantagem, único no normal).
    /// Para verificar crítico/fumble, sempre use o dado escolhido — não Max() nem Min() da lista.
    /// </summary>
    public int DadoEscolhido => TipoVantagem switch
    {
        TipoVantagem.Vantagem    => Individuais.Count > 0 ? Individuais.Max() : 0,
        TipoVantagem.Desvantagem => Individuais.Count > 0 ? Individuais.Min() : 0,
        _                        => Individuais.Count > 0 ? Individuais[0] : 0
    };

    /// <summary>
    /// Crítico apenas se o dado ESCOLHIDO resultou em 20.
    /// Corrige o bug de vantagem [20, 1] que antes reportava crítico E fumble.
    /// </summary>
    public bool EhCritico => Faces == 20 && DadoEscolhido == 20;

    /// <summary>
    /// Fumble apenas se o dado ESCOLHIDO resultou em 1.
    /// </summary>
    public bool EhFumble => Faces == 20 && DadoEscolhido == 1;

    // ── Lógica Analítica D&D ──────────────────────────────────────────────────

    /// <summary>Diferença entre o total rolado e a Classe de Dificuldade (CD).</summary>
    public int MargemSucesso(int cd) => Total - cd;

    /// <summary>Retorna true se o total atingiu ou superou a CD.</summary>
    public bool Passou(int cd) => Total >= cd;

    /// <summary>Superou a CD por 5 ou mais pontos (sucesso excepcional).</summary>
    public bool EhSucessoDecisivo(int cd) => Total >= cd + 5;

    /// <summary>Falhou na CD por 5 ou mais pontos (falha crítica/grave).</summary>
    public bool EhFalhaGrave(int cd) => Total <= cd - 5;

    /// <summary>Fórmula formatada: ex "18 (+3) = 21" ou "2d6 [4, 5] (+2) = 11".</summary>
    public string FormulaFormatada
    {
        get
        {
            string dados = Individuais.Count > 1
                ? $"[{string.Join(", ", Individuais)}]"
                : $"{DadoEscolhido}";
            string mod = Modificador != 0 ? $" ({(Modificador > 0 ? "+" : "")}{Modificador})" : "";
            return $"{dados}{mod} = {Total}";
        }
    }

    // ── Visual 8-Bit / Retrô ASCII ───────────────────────────────────────────

    /// <summary>
    /// Renderiza uma representação gráfica em estilo pixel art / 8-bit box do resultado do dado.
    /// </summary>
    public string RenderizarArteDado()
    {
        string header = Faces == 20 ? (EhCritico ? "★ CRÍTICO! ★" : EhFumble ? "☠ FUMBLE! ☠" : $"✦ D{Faces} ✦") : $"■ D{Faces} ■";
        string valorStr = DadoEscolhido.ToString().PadLeft(2);

        if (Faces == 20)
        {
            return
$@"  ┌─────────────┐
  │ {header,-11} │
  │   [ {valorStr} ]   │
  └─────────────┘";
        }

        return
$@"  ┌─────────┐
  │ {header,-7} │
  │  [ {valorStr} ] │
  └─────────┘";
    }

    /// <summary>
    /// Gera um card 8-bit formatado com moldura, fórmula e barra visual de impacto.
    /// </summary>
    public string RenderizarCard8Bit()
    {
        string badge = EhCritico ? " ★ NATURAL 20 ★" :
                       EhFumble  ? " ✗ FALHA CRÍTICA ✗" : "";
        string modStr = Modificador != 0 ? $"{(Modificador > 0 ? "+" : "")}{Modificador}" : "0";
        string barra = RenderizarBarraImpacto();

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("  ╔══════════════════════════════════════════╗");
        sb.AppendLine($"  ║ 🎲 {Rotulo,-30}{badge,6} ║");
        sb.AppendLine("  ╠══════════════════════════════════════════╣");
        sb.AppendLine($"  ║ Dados: {string.Join(", ", Individuais),-12} │ Mod: {modStr,-5} │ Total: {Total,3} ║");
        sb.AppendLine($"  ║ Força: {barra,-33} ║");
        sb.AppendLine("  ╚══════════════════════════════════════════╝");
        return sb.ToString();
    }

    private string RenderizarBarraImpacto(int largura = 16)
    {
        if (Faces <= 0) return "[N/A]";
        int maxPossivel = (Quantidade * Faces) + Math.Max(0, Modificador);
        if (maxPossivel <= 0) maxPossivel = 1;
        double ratio = Math.Clamp((double)Total / maxPossivel, 0.0, 1.0);
        int filled = (int)Math.Round(ratio * largura);
        return $"[{new string('█', filled)}{new string('░', largura - filled)}] {(int)(ratio * 100)}%";
    }

    public override string ToString()
    {
        string base_ = $"{Rotulo}: {Total}";
        if (Individuais.Count > 1)
            base_ += $" [{string.Join(", ", Individuais)}]";
        if (Modificador != 0)
            base_ += $" (mod {(Modificador > 0 ? "+" : "")}{Modificador})";
        if (EhCritico) base_ += " ★ CRÍTICO!";
        if (EhFumble)  base_ += " ✗ FUMBLE!";
        return base_;
    }
}

public enum TipoVantagem { Normal, Vantagem, Desvantagem }

