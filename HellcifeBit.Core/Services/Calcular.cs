using DungeonVTT.Core.Enums;

namespace DungeonVTT.Core;

/// <summary>
/// Centraliza TODAS as fórmulas matemáticas do D&D 5e.
/// Sendo estática e pura (sem estado), é facilmente testável com xUnit.
/// </summary>
public static class Calcular
{
    // ── Atributos ─────────────────────────────────────────────────────────────

    /// <summary>Fórmula oficial: ⌊(valor - 10) / 2⌋</summary>
    public static int Modificador(int valorAtributo)
        => (int)Math.Floor((valorAtributo - 10) / 2.0);

    /// <summary>Formata o modificador com sinal: "+3" ou "-1".</summary>
    public static string ModificadorFormatado(int valorAtributo)
    {
        int mod = Modificador(valorAtributo);
        return mod >= 0 ? $"+{mod}" : $"{mod}";
    }

    // ── Proficiência ──────────────────────────────────────────────────────────

    /// <summary>
    /// Tabela D&D 5e PHB p.15:
    /// Nv 1-4 = +2 | 5-8 = +3 | 9-12 = +4 | 13-16 = +5 | 17-20 = +6
    /// </summary>
    public static int BonusProficiencia(int nivel) => nivel switch
    {
        <= 4  => 2,
        <= 8  => 3,
        <= 12 => 4,
        <= 16 => 5,
        _     => 6
    };

    /// <summary>
    /// Bônus de proficiência pelo CR do monstro (DMG p.274).
    /// CR 0-4 = +2 | 5-8 = +3 | 9-12 = +4 | 13-16 = +5 | 17-20 = +6 | 21+ = +7
    /// </summary>
    public static int BonusProficienciaPorCR(int cr) => cr switch
    {
        <= 4  => 2,
        <= 8  => 3,
        <= 12 => 4,
        <= 16 => 5,
        <= 20 => 6,
        _     => 7
    };

    // ── Mapeamento de Perícias ────────────────────────────────────────────────

    public static Atributo AtributoDePericia(TipoPericia pericia) => pericia switch
    {
        TipoPericia.Acrobacia      => Atributo.Destreza,
        TipoPericia.AdestrarAnimais => Atributo.Sabedoria,
        TipoPericia.Arcanismo      => Atributo.Inteligencia,
        TipoPericia.Atletismo      => Atributo.Forca,
        TipoPericia.Enganacao      => Atributo.Carisma,
        TipoPericia.Furtividade    => Atributo.Destreza,
        TipoPericia.Historia       => Atributo.Inteligencia,
        TipoPericia.Insight        => Atributo.Sabedoria,
        TipoPericia.Intimidacao    => Atributo.Carisma,
        TipoPericia.Investigacao   => Atributo.Inteligencia,
        TipoPericia.Medicina       => Atributo.Sabedoria,
        TipoPericia.Natureza       => Atributo.Inteligencia,
        TipoPericia.Percepcao      => Atributo.Sabedoria,
        TipoPericia.Performance    => Atributo.Carisma,
        TipoPericia.Persuasao      => Atributo.Carisma,
        TipoPericia.Prestidigitacao => Atributo.Destreza,
        TipoPericia.Religiao       => Atributo.Inteligencia,
        TipoPericia.Sobrevivencia  => Atributo.Sabedoria,
        _ => throw new ArgumentOutOfRangeException(nameof(pericia))
    };

    // ── XP por Nível ─────────────────────────────────────────────────────────

    // _xpPorNivel[i] = XP mínimo para estar no nível (i+1)
    // Índice 0 = nível 1 (0 XP), índice 1 = nível 2 (300 XP), ..., índice 19 = nível 20 (355000 XP)
    private static readonly int[] _xpPorNivel =
        [0, 300, 900, 2700, 6500, 14000, 23000, 34000,
         48000, 64000, 85000, 100000, 120000, 140000, 165000,
         195000, 225000, 265000, 305000, 355000];

    public static int XpParaProximoNivel(int nivelAtual)
    {
        if (nivelAtual <= 0) return _xpPorNivel[0]; // guard: nível inválido retorna threshold do nível 1
        if (nivelAtual >= 20) return int.MaxValue;
        return _xpPorNivel[nivelAtual];
    }

    /// <summary>
    /// Retorna o nível correspondente ao XP total acumulado.
    /// A tabela _xpPorNivel[0] = 0 (nível 1), _xpPorNivel[1] = 300 (nível 2), etc.
    /// </summary>
    public static int NivelParaXP(int xp)
    {
        if (xp < 0) return 1;
        for (int i = _xpPorNivel.Length - 1; i >= 0; i--)
            if (xp >= _xpPorNivel[i]) return i + 1; // índice 0 = nível 1, índice 1 = nível 2...
        return 1;
    }

    // ── Slots de Magia ────────────────────────────────────────────────────────

    /// <summary>
    /// Tabela de slots por nível do conjurador (PHB p.114).
    /// Retorna array onde índice = círculo (1-9).
    /// </summary>
    public static int[] SlotsDeConjurador(int nivel)
    {
        // [nível conjurador][círculo 1-9]
        int[][] tabela =
        [
            [2,0,0,0,0,0,0,0,0],
            [3,0,0,0,0,0,0,0,0],
            [4,2,0,0,0,0,0,0,0],
            [4,3,0,0,0,0,0,0,0],
            [4,3,2,0,0,0,0,0,0],
            [4,3,3,0,0,0,0,0,0],
            [4,3,3,1,0,0,0,0,0],
            [4,3,3,2,0,0,0,0,0],
            [4,3,3,3,1,0,0,0,0],
            [4,3,3,3,2,0,0,0,0],
            [4,3,3,3,2,1,0,0,0],
            [4,3,3,3,2,1,0,0,0],
            [4,3,3,3,2,1,1,0,0],
            [4,3,3,3,2,1,1,0,0],
            [4,3,3,3,2,1,1,1,0],
            [4,3,3,3,2,1,1,1,0],
            [4,3,3,3,2,1,1,1,1],
            [4,3,3,3,3,1,1,1,1],
            [4,3,3,3,3,2,1,1,1],
            [4,3,3,3,3,2,2,1,1],
        ];

        int idx = Math.Clamp(nivel - 1, 0, 19);
        return tabela[idx];
    }

    // ── Dificuldade (CD) ──────────────────────────────────────────────────────

    public static bool PassouNaTeste(int resultado, int classesDificuldade)
        => resultado >= classesDificuldade;

    /// <summary>CD recomendada para um monstro de dado CR.</summary>
    public static int CDPorCR(int cr) => cr switch
    {
        <= 3  => 13,
        <= 7  => 15,
        <= 10 => 17,
        <= 15 => 19,
        _     => 21
    };
}
