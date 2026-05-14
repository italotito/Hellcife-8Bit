using DungeonVTT.Core.Enums;

namespace DungeonVTT.Core;

/// <summary>
/// Definição "template" de um item. Fica salva no banco como biblioteca.
/// Ex.: "Espada Longa" é um ItemBase. Cada vez que um personagem carrega
/// uma, é criada uma ItemInstancia referenciando este base.
/// </summary>
public class ItemBase
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Nome { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public TipoItem Tipo { get; set; }
    public decimal Peso { get; set; }       // em libras (padrão D&D)
    public int Preco { get; set; }          // em peças de prata
    public bool Requer2Maos { get; set; }

    // Propriedades de arma
    public string? DadoDano { get; set; }   // ex: "1d8", "2d6"
    public TipoDano? TipoDanoArma { get; set; }
    public int AlcanceCurto { get; set; }
    public int AlcanceLongo { get; set; }
    public bool EhArmaDeDistancia { get; set; }

    // Propriedades de armadura
    public int BonusCA { get; set; }
    public int? LimiteDestreza { get; set; } // null = sem limite
    public int ForcaMinima { get; set; }
    public bool ImpoePenalidade { get; set; }

    public override string ToString() => Nome;
}

/// <summary>
/// Uma cópia específica de um ItemBase no inventário de um personagem.
/// Pode ter nome customizado, condição de desgaste, etc.
/// </summary>
public class ItemInstancia
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required ItemBase Base { get; set; }
    public int Quantidade { get; set; } = 1;
    public string? NomeCustomizado { get; set; }
    public bool Equipado { get; set; }
    public int BonusMagico { get; set; }  // +1, +2, +3 para itens mágicos

    public string NomeExibicao => NomeCustomizado ?? Base.Nome;
    public decimal PesoTotal => Base.Peso * Quantidade;

    public override string ToString() =>
        Quantidade > 1 ? $"{NomeExibicao} (x{Quantidade})" : NomeExibicao;
}
