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
    public string ImagemArquivo { get; set; } = string.Empty;

    public override string ToString() => Nome;

    // Factories básicas
    public static ItemBase CriarArmaInicial(ClassePersonagem classe)
    {
        string nomeArma = "Arma Inicial";
        string imagemArma = "../Armas/Espada-nivel-1.png"; // Fallback
        
        switch (classe)
        {
            case ClassePersonagem.Guerreiro:
                nomeArma = "Espada Nível 1";
                imagemArma = "../Armas/EspadaGuerreiro-nivel-1.png";
                break;
            case ClassePersonagem.Mago:
                nomeArma = "Cajado Nível 1";
                imagemArma = "../Armas/CajadoMago-nivel-1.png";
                break;
            case ClassePersonagem.Ladino:
                nomeArma = "Adaga Nível 1";
                imagemArma = "../Armas/Adaga-nivel-1.png";
                break;
            case ClassePersonagem.Clerigo:
                nomeArma = "Maça Nível 1";
                imagemArma = "../Armas/Maca-nivel-1.png";
                break;
            case ClassePersonagem.Paladino:
                nomeArma = "Espada Nível 1";
                imagemArma = "../Armas/EspadaPaladino-nivel-1.png";
                break;
            case ClassePersonagem.Druida:
                nomeArma = "Cajado Druida Nível 1";
                imagemArma = "../Armas/CajadoDruida-nivel-1.png";
                break;
            case ClassePersonagem.Bardo:
                nomeArma = "Flauta Nível 1";
                imagemArma = "../Armas/Flauta-nivel-1.png";
                break;
            case ClassePersonagem.Monge:
                nomeArma = "Bastão Nível 1";
                imagemArma = "../Armas/Bastao-nivel-1.png";
                break;
            case ClassePersonagem.Ranger:
                nomeArma = "Arco Nível 1";
                imagemArma = "../Armas/Arco-nivel-1.png";
                break;
            case ClassePersonagem.Feiticeiro:
                nomeArma = "Tomo Arcano Nível 1";
                imagemArma = "../Armas/TomoArcano-nivel-1.png";
                break;
        }

        return new ItemBase
        {
            Nome = nomeArma,
            Descricao = "Sua arma de estimação.",
            Tipo = TipoItem.Arma,
            Peso = 3.0m,
            Preco = 10,
            DadoDano = "1d8",
            TipoDanoArma = TipoDano.Cortante,
            AlcanceCurto = 5,
            AlcanceLongo = 5,
            ImagemArquivo = imagemArma
        };
    }

    public static ItemBase CriarPocaoCura() => new ItemBase
    {
        Nome = "Poção de Vida",
        Descricao = "Restaura 2d4+2 pontos de vida.",
        Tipo = TipoItem.Pocao,
        Peso = 0.5m,
        Preco = 50,
        ImagemArquivo = "Pocao-Vida.png"
    };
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
