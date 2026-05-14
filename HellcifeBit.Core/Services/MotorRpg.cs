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

    // ── Internos ──────────────────────────────────────────────────────────────

    private void Registrar(ResultadoRolagem resultado)
    {
        _historico.Add(resultado);
        if (_historico.Count > 200) _historico.RemoveAt(0); // evita vazamento
        AoRolar?.Invoke(resultado);
    }
}

// ── Value Objects ─────────────────────────────────────────────────────────────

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

    public bool EhCritico  => Faces == 20 && Individuais.Max() == 20;
    public bool EhFumble   => Faces == 20 && Individuais.Min() == 1;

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
