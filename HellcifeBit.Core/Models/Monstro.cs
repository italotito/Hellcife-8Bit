using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Interfaces;

namespace DungeonVTT.Core.Models;

/// <summary>
/// Representa um monstro ou NPC controlado pelo Mestre.
/// Não precisa de INotifyPropertyChanged pois não tem ficha editável na UI.
/// </summary>
public class Monstro : ICriatura, ITemAtributos
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Nome { get; set; }
    public string Tipo { get; set; } = "Monstro";    // ex: "Morto-Vivo", "Besta"
    public int CR { get; set; }                        // Challenge Rating

    // ── Atributos ─────────────────────────────────────────────────────────────

    public int Forca { get; set; } = 10;
    public int Destreza { get; set; } = 10;
    public int Constituicao { get; set; } = 10;
    public int Inteligencia { get; set; } = 10;
    public int Sabedoria { get; set; } = 10;
    public int Carisma { get; set; } = 10;

    public int ModForca        => Calcular.Modificador(Forca);
    public int ModDestreza     => Calcular.Modificador(Destreza);
    public int ModConstituicao => Calcular.Modificador(Constituicao);
    public int ModInteligencia => Calcular.Modificador(Inteligencia);
    public int ModSabedoria    => Calcular.Modificador(Sabedoria);
    public int ModCarisma      => Calcular.Modificador(Carisma);

    public int GetModificador(Atributo atributo) => atributo switch
    {
        Atributo.Forca         => ModForca,
        Atributo.Destreza      => ModDestreza,
        Atributo.Constituicao  => ModConstituicao,
        Atributo.Inteligencia  => ModInteligencia,
        Atributo.Sabedoria     => ModSabedoria,
        Atributo.Carisma       => ModCarisma,
        _ => 0
    };

    public int GetSalvaguarda(Atributo atributo)
    {
        var mod = GetModificador(atributo);
        // FIX: monstros com proficiência usam bônus de proficiência por CR
        return ProficienciasSalvaguarda.Contains(atributo)
            ? mod + BonusProficiencia
            : mod;
    }

    // ── Vida & Combate ────────────────────────────────────────────────────────

    public int VidaAtual { get; set; }
    public int VidaMaxima { get; set; }
    public int ClasseArmadura { get; set; } = 10;
    public int Iniciativa => ModDestreza;
    public int Movimento { get; set; } = 30;
    public bool EstaVivo => VidaAtual > 0;

    /// <summary>Expressão do dado de vida, ex: "2d8+4".</summary>
    public string DadosDeVida { get; set; } = "1d8";

    // ── Ações ─────────────────────────────────────────────────────────────────

    public List<AcaoMonstro> Acoes { get; set; } = new();
    public List<AcaoMonstro> AcoesBonus { get; set; } = new();  // ações bônus
    public List<AcaoMonstro> Reacoes   { get; set; } = new();   // reações
    public List<string> HabilidadesEspeciais { get; set; } = new();
    public List<TipoDano> Imunidades      { get; set; } = new();
    public List<TipoDano> Resistencias    { get; set; } = new();
    public List<TipoDano> Vulnerabilidades { get; set; } = new();

    // ── Proficiências em Salvaguardas ────────────────────────────────────────────

    /// <summary>Atributos com proficiência em salvaguarda (ex: Dragão: FOR, CON, SAB, CAR).</summary>
    public HashSet<Atributo> ProficienciasSalvaguarda { get; set; } = new();

    /// <summary>Bônus de proficiência calculado pelo CR (igual à tabela de PCs mas por CR).</summary>
    public int BonusProficiencia => Calcular.BonusProficienciaPorCR(CR);

    // ── Condições ─────────────────────────────────────────────────────────────

    private readonly List<CondicaoStatus> _condicoes = new();
    public IReadOnlyList<CondicaoStatus> Condicoes => _condicoes.AsReadOnly();

    public void AdicionarCondicao(CondicaoStatus c) { if (!_condicoes.Contains(c)) _condicoes.Add(c); }
    public void RemoverCondicao(CondicaoStatus c) => _condicoes.Remove(c);
    public bool TemCondicao(CondicaoStatus c) => _condicoes.Contains(c);

    // ── ICriatura ─────────────────────────────────────────────────────────────

    public void ReceberDano(int quantidade, TipoDano tipo)
    {
        if (Imunidades.Contains(tipo)) return;

        if (Vulnerabilidades.Contains(tipo)) quantidade *= 2;
        else if (Resistencias.Contains(tipo)) quantidade = quantidade / 2;

        VidaAtual = Math.Max(0, VidaAtual - quantidade);
        if (!EstaVivo) AdicionarCondicao(CondicaoStatus.Inconsciente);
    }

    public void Curar(int quantidade)
    {
        VidaAtual = Math.Min(VidaAtual + quantidade, VidaMaxima);
        RemoverCondicao(CondicaoStatus.Inconsciente);
    }

    // ── Factory ───────────────────────────────────────────────────────────────

    /// <summary>Cria um Goblin pré-configurado (bom para testes).</summary>
    public static Monstro CriarGoblin() => new()
    {
        Nome = "Goblin",
        Tipo = "Humanoide",
        CR = 0,
        Forca = 8, Destreza = 14, Constituicao = 10,
        Inteligencia = 10, Sabedoria = 8, Carisma = 8,
        VidaMaxima = 7, VidaAtual = 7,
        ClasseArmadura = 15,
        DadosDeVida = "2d6",
        Acoes = new()
        {
            new AcaoMonstro
            {
                Nome = "Cimitarra",
                BonusAtaque = 4,
                DadoDano = "1d6",
                TipoDano = TipoDano.Cortante,
                ModificadorDano = 2
            }
        }
    };

    public static Monstro CriarEsqueleto() => new()
    {
        Nome = "Esqueleto",
        Tipo = "Morto-Vivo",
        CR = 0,
        Forca = 10, Destreza = 14, Constituicao = 15,
        Inteligencia = 6, Sabedoria = 8, Carisma = 5,
        VidaMaxima = 13, VidaAtual = 13,
        ClasseArmadura = 13,
        DadosDeVida = "2d8+4",
        Vulnerabilidades = new() { TipoDano.Concussao },
        Imunidades = new() { TipoDano.Veneno },
        Acoes = new()
        {
            new AcaoMonstro
            {
                Nome = "Espada Curta",
                BonusAtaque = 4,
                DadoDano = "1d6",
                TipoDano = TipoDano.Perfurante,
                ModificadorDano = 2
            }
        }
    };
}

public class AcaoMonstro
{
    public required string Nome { get; set; }
    public int BonusAtaque { get; set; }
    public required string DadoDano { get; set; }
    public TipoDano TipoDano { get; set; }
    public int ModificadorDano { get; set; }
    public string Descricao { get; set; } = string.Empty;
    /// <summary>Principal = ação normal, Bonus = ação bônus, Reacao = reação.</summary>
    public TipoAcao TipoAcao { get; set; } = TipoAcao.Principal;
}
