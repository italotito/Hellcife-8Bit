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
    public int XP => CalcularXpPorCR();
    
    private int CalcularXpPorCR() => CR switch
    {
        0 => 10,
        1 => 50,
        2 => 100,
        3 => 200,
        4 => 400,
        5 => 600,
        _ => 800
    };
    public string ImagemArquivo { get; set; } = string.Empty;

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

    // ── Loot ──────────────────────────────────────────────────────────────────
    public List<LootDrop> TabelaLoot { get; set; } = new();
    public List<ItemInstancia> LootGerado { get; set; } = new();
    public bool FoiSaqueado { get; set; } = false;

    public List<ItemInstancia> GerarLoot()
    {
        var itensGerados = new List<ItemInstancia>();
        foreach (var drop in TabelaLoot)
        {
            if (Random.Shared.Next(1, 101) <= drop.ChanceDrop)
            {
                itensGerados.Add(new ItemInstancia { Base = drop.ItemFactory() });
            }
        }
        return itensGerados;
    }

    // ── ICriatura ─────────────────────────────────────────────────────────────

    public void ReceberDano(int quantidade, TipoDano tipo)
    {
        if (Imunidades.Contains(tipo)) return;

        if (Vulnerabilidades.Contains(tipo)) quantidade *= 2;
        else if (Resistencias.Contains(tipo)) quantidade = quantidade / 2;

        VidaAtual = Math.Max(0, VidaAtual - quantidade);
        if (!EstaVivo) 
        {
            AdicionarCondicao(CondicaoStatus.Inconsciente);
            if (!FoiSaqueado && LootGerado.Count == 0)
            {
                LootGerado = GerarLoot();
            }
        }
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
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarMoedaPrata, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarCaniveteCego, ChanceDrop = 20 }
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
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarOssoCalcinado, ChanceDrop = 80 },
            new LootDrop { ItemFactory = ItemBase.CriarDenteOuroFalso, ChanceDrop = 15 }
        }
    };

    public static Monstro CriarRatoDoCanal() => new()
    {
        Nome = "Rato do Canal",
        Tipo = "Besta",
        ImagemArquivo = "sprites/Monstros/RatodoCanal.png",
        VidaMaxima = 10, VidaAtual = 10, CR = 1,
        ClasseArmadura = 10, DadosDeVida = "1d8",
        Acoes = new() { new AcaoMonstro { Nome = "Mordida Tóxica", DadoDano = "1d4", ModificadorDano = 0, TipoDano = TipoDano.Veneno, BonusAtaque = 3 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarFioDeCobre, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarDenteToxico, ChanceDrop = 25 }
        }
    };


    public static Monstro CriarGabiruAlado() => new()
    {
        Nome = "Gabirus Alado",
        Tipo = "Besta",
        ImagemArquivo = "sprites/Monstros/GabiruAlado.png",
        VidaMaxima = 18, VidaAtual = 18, CR = 1,
        ClasseArmadura = 8, DadosDeVida = "1d8",
        Acoes = new() { new AcaoMonstro { Nome = "Mordida Tóxica", DadoDano = "1d4", ModificadorDano = 0, TipoDano = TipoDano.Veneno, BonusAtaque = 3 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarAsaCouroPodre, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarGlandulaVeneno, ChanceDrop = 20 }
        }
    };    

    public static Monstro CriarLaranjinha() => new()
    {
        Nome = "Laranjinha",
        Tipo = "Humano",
        ImagemArquivo = "sprites/Monstros/Laranjinha.png",
        VidaMaxima = 25, VidaAtual = 25, CR = 3,
        ClasseArmadura = 10, DadosDeVida = "2d8",
        Acoes = new() { 
            new AcaoMonstro { Nome = "Golpe de Cacetete", DadoDano = "1d10", ModificadorDano = 1, TipoDano = TipoDano.Concussao, BonusAtaque = 4 },
            new AcaoMonstro { Nome = "Spray de Pimenta", DadoDano = "1d1", ModificadorDano = 0, TipoDano = TipoDano.Acido, BonusAtaque = 3, Descricao = "Efeito: Pode atordoar/imobilizar o alvo temporariamente." }
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarSprayVazio, ChanceDrop = 80 },
            new LootDrop { ItemFactory = ItemBase.CriarFacaSerra, ChanceDrop = 20 }
        }
    };

    public static Monstro CriarMiniBossPirinho() => new()
    {
        Nome = "Pirinho - O Senhor dos Tentáculos",
        Tipo = "Monstruosidade",
        ImagemArquivo = "sprites/Monstros/Pirinho-MiniBoss.png",
        VidaMaxima = 100, VidaAtual = 100, CR = 5,
        ClasseArmadura = 14, DadosDeVida = "5d10",
        Acoes = new() { 
            new AcaoMonstro { Nome = "Tentáculos Abissais", DadoDano = "1d15", ModificadorDano = 2, TipoDano = TipoDano.Concussao, BonusAtaque = 5 },
            new AcaoMonstro { Nome = "Saco do Vazio", DadoDano = "1d8", ModificadorDano = 0, TipoDano = TipoDano.Necrotico, BonusAtaque = 4 }
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarSacoVazio, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarAmuletoTentaculos, ChanceDrop = 100 }
        }
    };

    public static Monstro CriarNoiaDoXie() => new()
    {
        Nome = "Nóia do Xie",
        Tipo = "Humanoide",
        ImagemArquivo = "sprites/Monstros/NoiaDoXie.png",
        VidaMaxima = 15, VidaAtual = 15, CR = 2,
        ClasseArmadura = 11, DadosDeVida = "2d6",
        Acoes = new() { 
            new AcaoMonstro { Nome = "Golpe Furtivo", DadoDano = "1d6", ModificadorDano = 0, TipoDano = TipoDano.Perfurante, BonusAtaque = 4, Descricao = "Efeito: Tenta roubar o turno ou itens do alvo." },
            new AcaoMonstro { Nome = "Ataque Corpo a Corpo", DadoDano = "1d3", ModificadorDano = 0, TipoDano = TipoDano.Concussao, BonusAtaque = 3 }
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarIsqueiroQuebrado, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarPocaoCuraPequena, ChanceDrop = 25 }
        }
    };

    public static Monstro CriarMoradorZumbi() => new()
    {
        Nome = "Moradores Zumbi",
        Tipo = "Morto-Vivo",
        ImagemArquivo = "sprites/Monstros/MoradorZumbi.png",
        VidaMaxima = 30, VidaAtual = 30, CR = 3,
        ClasseArmadura = 9, DadosDeVida = "3d8",
        Acoes = new() { new AcaoMonstro { Nome = "Mordida Tóxica", DadoDano = "1d8", ModificadorDano = 1, TipoDano = TipoDano.Veneno, BonusAtaque = 3 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarRelogioFalsificado, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarSapatoConga, ChanceDrop = 20 }
        }
    };

    public static Monstro CriarMoradorZumbi2() => new()
    {
        Nome = "Moradores Zumbi",
        Tipo = "Morto-Vivo",
        ImagemArquivo = "sprites/Monstros/MoradorZumbi2.png",
        VidaMaxima = 30, VidaAtual = 30, CR = 3,
        ClasseArmadura = 9, DadosDeVida = "3d8",
        Acoes = new() { new AcaoMonstro { Nome = "Mordida Tóxica", DadoDano = "1d8", ModificadorDano = 1, TipoDano = TipoDano.Veneno, BonusAtaque = 3 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarRelogioFalsificado, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarSapatoConga, ChanceDrop = 20 }
        }
    };

    public static Monstro CriarPneuAmaldicoado() => new()
    {
        Nome = "Pneu Amaldiçoado",
        Tipo = "Constructo",
        ImagemArquivo = "sprites/Monstros/PneuAmaldicoado.png",
        VidaMaxima = 15, VidaAtual = 15, CR = 1,
        ClasseArmadura = 12, DadosDeVida = "2d8",
        Acoes = new() { new AcaoMonstro { Nome = "Atropelamento", DadoDano = "1d6", ModificadorDano = 1, TipoDano = TipoDano.Concussao, BonusAtaque = 4 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarBorrachaDerretida, ChanceDrop = 75 },
            new LootDrop { ItemFactory = ItemBase.CriarCalotaCortante, ChanceDrop = 25 }
        }
    };

    public static Monstro CriarMotorAmaldicoado() => new()
    {
        Nome = "Motor Assombrado",
        Tipo = "Constructo",
        ImagemArquivo = "sprites/Monstros/MotorAmaldicoado.png",
        VidaMaxima = 15, VidaAtual = 15, CR = 1,
        ClasseArmadura = 14, DadosDeVida = "3d8",
        Acoes = new() { new AcaoMonstro { Nome = "Fumaça Tóxica", DadoDano = "1d8", ModificadorDano = 0, TipoDano = TipoDano.Fogo, BonusAtaque = 3 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarVelaIgnicao, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarOleoToxico, ChanceDrop = 20 }
        }
    };

    public static Monstro CriarCarangueijoInvertido() => new()
    {
        Nome = "Carangueijo Invertido",
        Tipo = "Aquatico",
        ImagemArquivo = "sprites/Monstros/CarangueijoInvertido.png",
        VidaMaxima = 50, VidaAtual = 50, CR = 4,
        ClasseArmadura = 20, DadosDeVida = "6d10",
        Acoes = new() { new AcaoMonstro { Nome = "Atropelamento", DadoDano = "1d6", ModificadorDano = 1, TipoDano = TipoDano.Concussao, BonusAtaque = 4 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarPedacoCarapaca, ChanceDrop = 80 },
            new LootDrop { ItemFactory = ItemBase.CriarPincaEsmagadora, ChanceDrop = 30 }
        }
    };

    public static Monstro CriarMutanteTentaculoso() => new()
    {
        Nome = "Mutante Tentaculoso",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/MonstroTentaculoso.png",
        VidaMaxima = 150, VidaAtual = 150, CR = 6,
        ClasseArmadura = 14, DadosDeVida = "10d10",
        Acoes = new() { 
            new AcaoMonstro { Nome = "Tentáculos Abissais", DadoDano = "1d15", ModificadorDano = 3, TipoDano = TipoDano.Acido, BonusAtaque = 6 },
            new AcaoMonstro { Nome = "Aperto Sufocante", DadoDano = "1d20", ModificadorDano = 0, TipoDano = TipoDano.Concussao, BonusAtaque = 5, Descricao = "Efeito: Asfixia o jogador temporariamente." }
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarPedacoTentaculo, ChanceDrop = 90 },
            new LootDrop { ItemFactory = ItemBase.CriarCerebroSombrio, ChanceDrop = 35 }
        }
    };

    // ── MONSTROS MAPA 2 (IBURA) ────────────────────────────────────────────────
    
    // Área 1: Sesi
    public static Monstro CriarMoradorInfectado() => new()
    {
        Nome = "Morador Infectado",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/MoradorInfectado.png",
        VidaMaxima = 20, VidaAtual = 20, CR = 3,
        ClasseArmadura = 11, DadosDeVida = "3d8",
        Acoes = new() { new AcaoMonstro { Nome = "Arranhão Infeccioso", DadoDano = "1d6", ModificadorDano = 1, TipoDano = TipoDano.Veneno, BonusAtaque = 4 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarPedacoCamisa, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarMucoPantano, ChanceDrop = 25 }
        }
    };

    public static Monstro CriarMuricocaDengueMutante() => new()
    {
        Nome = "Muriçoca da Dengue Mutante",
        Tipo = "Besta",
        ImagemArquivo = "sprites/Monstros/MuricocaDengue.png",
        VidaMaxima = 20, VidaAtual = 20, CR = 3,
        ClasseArmadura = 15, DadosDeVida = "3d6",
        Vulnerabilidades = new() { TipoDano.Fogo, TipoDano.Frio, TipoDano.Radiante, TipoDano.Necrotico, TipoDano.Acido, TipoDano.Forca, TipoDano.Psiquico, TipoDano.Trovejante, TipoDano.Eletrico },
        Acoes = new() { new AcaoMonstro { Nome = "Picada Venenosa", DadoDano = "1d6", ModificadorDano = 2, TipoDano = TipoDano.Veneno, BonusAtaque = 6 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarTrombaSanguessuga, ChanceDrop = 75 },
            new LootDrop { ItemFactory = ItemBase.CriarSangueMutante, ChanceDrop = 30 }
        }
    };

    public static Monstro CriarCaramujoAbissal() => new()
    {
        Nome = "Caramujo Abissal",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/CaramujoAbissal.png",
        VidaMaxima = 25, VidaAtual = 25, CR = 4,
        ClasseArmadura = 16, DadosDeVida = "4d8",
        Acoes = new() { new AcaoMonstro { Nome = "Chicotada de Tentáculo", DadoDano = "1d5", ModificadorDano = 2, TipoDano = TipoDano.Veneno, BonusAtaque = 5 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarGosmaFluorescente, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarConchaProtetora, ChanceDrop = 20 }
        }
    };

    public static Monstro CriarCaranguejoMangueAbissal() => new()
    {
        Nome = "Caranguejo do Mangue Abissal",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/CaranguejoMangue.png",
        VidaMaxima = 35, VidaAtual = 35, CR = 3,
        ClasseArmadura = 17, DadosDeVida = "4d10",
        Acoes = new() { 
            new AcaoMonstro { Nome = "Pinça Blindada", DadoDano = "1d8", ModificadorDano = 3, TipoDano = TipoDano.Concussao, BonusAtaque = 5 },
            new AcaoMonstro { Nome = "Olhar do Abismo", DadoDano = "1d10", ModificadorDano = 0, TipoDano = TipoDano.Psiquico, BonusAtaque = 4, Descricao = "Efeito: Exige teste de RAC." }
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarPedacoCarapaca, ChanceDrop = 80 },
            new LootDrop { ItemFactory = ItemBase.CriarOlhoCosmico, ChanceDrop = 20 }
        }
    };

    // Área 2: Ladeira
    public static Monstro CriarGabiruMutanteVoador() => new()
    {
        Nome = "Gabiru Mutante Voador",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/GabiruMutanteVoador.png",
        VidaMaxima = 25, VidaAtual = 25, CR = 4,
        ClasseArmadura = 14, DadosDeVida = "4d6",
        Acoes = new() { 
            new AcaoMonstro { Nome = "Mordida Venenosa", DadoDano = "1d4", ModificadorDano = 1, TipoDano = TipoDano.Veneno, BonusAtaque = 5 },
            new AcaoMonstro { Nome = "Raio Laser do Vazio", DadoDano = "1d6", ModificadorDano = 2, TipoDano = TipoDano.Radiante, BonusAtaque = 6 }
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarFioDeCobre, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarOlhoLaser, ChanceDrop = 25 }
        }
    };

    public static Monstro CriarAberracaoDoVazio() => new()
    {
        Nome = "Aberração do Vazio",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/AberracaoVazio.png",
        VidaMaxima = 35, VidaAtual = 35, CR = 4,
        ClasseArmadura = 12, DadosDeVida = "4d10",
        Acoes = new() { 
            new AcaoMonstro { Nome = "Mordida Voraz", DadoDano = "1d5", ModificadorDano = 2, TipoDano = TipoDano.Perfurante, BonusAtaque = 5 },
            new AcaoMonstro { Nome = "Ataque com Garras", DadoDano = "1d8", ModificadorDano = 3, TipoDano = TipoDano.Cortante, BonusAtaque = 6 }
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarGarraMutante, ChanceDrop = 75 },
            new LootDrop { ItemFactory = ItemBase.CriarFragmentoRealidade, ChanceDrop = 15 }
        }
    };

    public static Monstro CriarColossoDoVazio() => new()
    {
        Nome = "Colosso do Vazio",
        Tipo = "Monstruosidade",
        ImagemArquivo = "sprites/Monstros/ColossoVazio.png",
        VidaMaxima = 100, VidaAtual = 100, CR = 5,
        ClasseArmadura = 15, DadosDeVida = "10d10",
        Acoes = new() { 
            new AcaoMonstro { Nome = "Esmagamento Enraizado", DadoDano = "1d10", ModificadorDano = 4, TipoDano = TipoDano.Concussao, BonusAtaque = 7 },
            new AcaoMonstro { Nome = "Chicote do Vazio", DadoDano = "1d6", ModificadorDano = 0, TipoDano = TipoDano.Necrotico, BonusAtaque = 6, Descricao = "AoE: Exige teste de FUGA. Falha aplica status Enraizado." },
            new AcaoMonstro { Nome = "Onda do Vazio", DadoDano = "1d10", ModificadorDano = 0, TipoDano = TipoDano.Psiquico, BonusAtaque = 6, Descricao = "Dano psíquico que atravessa defesas físicas." }
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarRaizApocalipse, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarCascaOgroide, ChanceDrop = 100 }
        }
    };

    // Área 5: Boss
    public static Monstro CriarEcoDeLama() => new()
    {
        Nome = "Eco de Lama",
        Tipo = "Constructo",
        ImagemArquivo = "sprites/Monstros/EcoDeLama.png",
        VidaMaxima = 25, VidaAtual = 25, CR = 3,
        ClasseArmadura = 11, DadosDeVida = "3d8",
        Acoes = new() { new AcaoMonstro { Nome = "Toque Necrótico", DadoDano = "1d6", ModificadorDano = 2, TipoDano = TipoDano.Necrotico, BonusAtaque = 5 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarLodoNecrotico, ChanceDrop = 80 },
            new LootDrop { ItemFactory = ItemBase.CriarLamaSolidificada, ChanceDrop = 25 }
        }
    };

    public static Monstro CriarRaizParasita() => new()
    {
        Nome = "Raiz Parasita",
        Tipo = "Planta",
        ImagemArquivo = "sprites/Monstros/RaizParasita.png",
        VidaMaxima = 30, VidaAtual = 30, CR = 3,
        ClasseArmadura = 13, DadosDeVida = "4d6",
        Acoes = new() { new AcaoMonstro { Nome = "Prisão Terrestre", DadoDano = "1d4", ModificadorDano = 1, TipoDano = TipoDano.Concussao, BonusAtaque = 4, Descricao = "Exige teste de RAC." } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarLascaMadeira, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarCipoEstrangulador, ChanceDrop = 20 }
        }
    };

    public static Monstro CriarHomemDePreto() => new()
    {
        Nome = "Homem de Preto",
        Tipo = "Mago",
        ImagemArquivo = "sprites/Monstros/HomemDePreto.png",
        VidaMaxima = 150, VidaAtual = 150, CR = 6,
        ClasseArmadura = 16, DadosDeVida = "15d8",
        Imunidades = new() { TipoDano.Acido, TipoDano.Concussao, TipoDano.Cortante, TipoDano.Eletrico, TipoDano.Fogo, TipoDano.Forca, TipoDano.Frio, TipoDano.Necrotico, TipoDano.Perfurante, TipoDano.Psiquico, TipoDano.Radiante, TipoDano.Trovejante, TipoDano.Veneno },
        Acoes = new() { 
            new AcaoMonstro { Nome = "Raio do Vazio", DadoDano = "1d8", ModificadorDano = 0, TipoDano = TipoDano.Necrotico, BonusAtaque = 7, Descricao = "AoE: Onda de choque arcana. Teste de FUGA p/ metade do dano." },
            new AcaoMonstro { Nome = "Raio de Pura Malícia", DadoDano = "1d15", ModificadorDano = 3, TipoDano = TipoDano.Radiante, BonusAtaque = 8, Descricao = "Foca no jogador com maior HP." }
        },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarChaveQG, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarOculosManguebeat, ChanceDrop = 100 }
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

public class LootDrop
{
    public required Func<ItemBase> ItemFactory { get; set; }
    public int ChanceDrop { get; set; } // 0 a 100
}
