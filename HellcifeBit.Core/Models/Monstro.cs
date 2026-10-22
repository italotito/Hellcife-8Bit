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
    public string Nome { get; set; } = string.Empty;
    public string Tipo { get; set; } = "Monstro";    // ex: "Morto-Vivo", "Besta"
    public int CR { get; set; }                        // Challenge Rating
    /// <summary>
    /// XP concedido ao derrotar o monstro.
    /// Calibrado para suportar leveling mais rápido e satisfatório aos heróis.
    /// </summary>
    public int XP => CalcularXpPorCR();
    
    private int CalcularXpPorCR() => CR switch
    {
        0 => 25,
        1 => 200,
        2 => 450,
        3 => 750,
        4 => 1200,
        5 => 1800,
        6 => 2400,
        7 => 3100,
        8 => 3900,
        _ => 5000 + Math.Max(0, CR - 8) * 1000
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
        FoiSaqueado = true;
        var itensGerados = new List<ItemInstancia>();
        foreach (var drop in TabelaLoot)
        {
            if (Random.Shared.Next(1, 101) <= drop.ChanceDrop)
            {
                if (drop.ItemFactory != null) itensGerados.Add(new ItemInstancia { Base = drop.ItemFactory() });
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
        if (quantidade <= 0) return;
        VidaAtual = Math.Min(VidaAtual + quantidade, VidaMaxima);
        if (VidaAtual > 0)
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
        Nome = "Gabiru Alado",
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

    public static Monstro CriarCaranguejoInvertido() => new()
    {
        Nome = "Caranguejo Invertido",
        Tipo = "Aquático",
        ImagemArquivo = "sprites/Monstros/CarangueijoInvertido.png",
        VidaMaxima = 50, VidaAtual = 50, CR = 4,
        ClasseArmadura = 20, DadosDeVida = "6d10",
        Acoes = new() { new AcaoMonstro { Nome = "Atropelamento", DadoDano = "1d6", ModificadorDano = 1, TipoDano = TipoDano.Concussao, BonusAtaque = 4 } },
        TabelaLoot = new() {
            new LootDrop { ItemFactory = ItemBase.CriarPedacoCarapaca, ChanceDrop = 80 },
            new LootDrop { ItemFactory = ItemBase.CriarPincaEsmagadora, ChanceDrop = 30 }
        }
    };

    /// <summary>Alias para compatibilidade retroativa com código existente.</summary>
    public static Monstro CriarCarangueijoInvertido() => CriarCaranguejoInvertido();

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
            new AcaoMonstro { Nome = "Mordida Voraz", DadoDano = "1d6", ModificadorDano = 2, TipoDano = TipoDano.Perfurante, BonusAtaque = 5 },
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

    // ── MONSTROS MAPA 3 (LAGOA DO ARAÇÁ - A FLORESTA SOMBRIA) ─────────────────

    public static Monstro CriarGoblinSaqueador() => new()
    {
        Nome = "Goblin Saqueador da Lagoa",
        Tipo = "Humanoide",
        ImagemArquivo = "sprites/Monstros/Goblin.png",
        VidaMaxima = 12, VidaAtual = 12, CR = 1,
        ClasseArmadura = 13, DadosDeVida = "2d6",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Navalhada Furtiva", DadoDano = "1d6", ModificadorDano = 2, TipoDano = TipoDano.Cortante, BonusAtaque = 4, Descricao = "Aplica sangramento e tenta surrupiar poções." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarDenteEsverdeado, ChanceDrop = 75 },
            new LootDrop { ItemFactory = ItemBase.CriarPedacoPauAfiado, ChanceDrop = 30 }
        }
    };

    public static Monstro CriarOrcGuerreiro() => new()
    {
        Nome = "Orc Guerreiro do Mangue",
        Tipo = "Humanoide",
        ImagemArquivo = "sprites/Monstros/MoradorZumbi.png",
        VidaMaxima = 24, VidaAtual = 24, CR = 2,
        ClasseArmadura = 14, DadosDeVida = "3d8",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Golpe de Machado Enferrujado", DadoDano = "1d10", ModificadorDano = 3, TipoDano = TipoDano.Cortante, BonusAtaque = 5 }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarMachadoEnferrujadoMangue, ChanceDrop = 35 },
            new LootDrop { ItemFactory = ItemBase.CriarLamaSolidificada, ChanceDrop = 60 }
        }
    };

    public static Monstro CriarEspiritoDaFloresta() => new()
    {
        Nome = "Espírito da Floresta Maligno",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/EspiritoDaFloresta.png",
        VidaMaxima = 22, VidaAtual = 22, CR = 2,
        ClasseArmadura = 13, DadosDeVida = "3d8",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Garra de Raiz Retorcida", DadoDano = "1d8", ModificadorDano = 2, TipoDano = TipoDano.Perfurante, BonusAtaque = 4 },
            new AcaoMonstro { Nome = "Esporo Alucinógeno", DadoDano = "1d4", ModificadorDano = 0, TipoDano = TipoDano.Veneno, BonusAtaque = 4, Descricao = "Névoa que desorienta o alvo." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarBulboToxico, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarGarraRetorcidaPulsante, ChanceDrop = 60 },
            new LootDrop { ItemFactory = ItemBase.CriarSeivaCorrompida, ChanceDrop = 30 }
        }
    };

    public static Monstro CriarSapoBoiCosmico() => new()
    {
        Nome = "Sapo-Boi Cósmico",
        Tipo = "Besta",
        ImagemArquivo = "sprites/Monstros/SapoBoiCosmico.png",
        VidaMaxima = 28, VidaAtual = 28, CR = 3,
        ClasseArmadura = 13, DadosDeVida = "4d8",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Língua Ácida de Longo Alcance", DadoDano = "1d8", ModificadorDano = 2, TipoDano = TipoDano.Acido, BonusAtaque = 5, Descricao = "Puxa a presa e causa queimadura ácida." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarMucoPantano, ChanceDrop = 75 },
            new LootDrop { ItemFactory = ItemBase.CriarGlandulaVeneno, ChanceDrop = 35 }
        }
    };

    public static Monstro CriarEcoAlucinogeno() => new()
    {
        Nome = "Eco Alucinógeno da Névoa",
        Tipo = "Espectro",
        ImagemArquivo = "sprites/Monstros/EcoDeLama.png",
        VidaMaxima = 15, VidaAtual = 15, CR = 2,
        ClasseArmadura = 12, DadosDeVida = "2d8",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Sussurro do Delírio", DadoDano = "1d8", ModificadorDano = 2, TipoDano = TipoDano.Psiquico, BonusAtaque = 4, Descricao = "Dano psíquico dobrado se o alvo estiver sob alucinação." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarEssenciaNevoa, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarFragmentoMemoria, ChanceDrop = 25 }
        }
    };

    public static Monstro CriarCaranguejoAbissal() => new()
    {
        Nome = "Caranguejo-Abissal da Lagoa",
        Tipo = "Aquático",
        ImagemArquivo = "sprites/Monstros/CarangueijoInvertido.png",
        VidaMaxima = 35, VidaAtual = 35, CR = 3,
        ClasseArmadura = 17, DadosDeVida = "5d8",
        Resistencias = new() { TipoDano.Cortante, TipoDano.Concussao },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Beliscão Infeccioso", DadoDano = "1d8", ModificadorDano = 3, TipoDano = TipoDano.Veneno, BonusAtaque = 5 }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarPedacoCarapaca, ChanceDrop = 80 },
            new LootDrop { ItemFactory = ItemBase.CriarPincaEnvenenada, ChanceDrop = 35 }
        }
    };

    public static Monstro CriarGolemDePedra() => new()
    {
        Nome = "Golem de Pedra da Lagoa",
        Tipo = "Constructo",
        ImagemArquivo = "sprites/Monstros/GolemDePedra.png",
        VidaMaxima = 45, VidaAtual = 45, CR = 4,
        ClasseArmadura = 16, DadosDeVida = "6d8",
        Imunidades = new() { TipoDano.Veneno, TipoDano.Psiquico },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Esmagamento Rochoso", DadoDano = "2d8", ModificadorDano = 4, TipoDano = TipoDano.Concussao, BonusAtaque = 6 }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarPedregulhoMusgo, ChanceDrop = 80 },
            new LootDrop { ItemFactory = ItemBase.CriarCoracaoPedraPulsante, ChanceDrop = 30 }
        }
    };

    public static Monstro CriarCavaleiroAmaldicoado() => new()
    {
        Nome = "Cavaleiro Amaldiçoado da Floresta",
        Tipo = "Morto-Vivo",
        ImagemArquivo = "sprites/Monstros/CavaleiroAmaldicoado.png",
        VidaMaxima = 40, VidaAtual = 40, CR = 4,
        ClasseArmadura = 16, DadosDeVida = "5d10",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Golpe de Espada do Lodo", DadoDano = "1d8", ModificadorDano = 3, TipoDano = TipoDano.Cortante, BonusAtaque = 6 }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarEspadaLongaLodo, ChanceDrop = 40 },
            new LootDrop { ItemFactory = ItemBase.CriarMalhaAcoDerretida, ChanceDrop = 50 },
            new LootDrop { ItemFactory = ItemBase.CriarMoedaPrata, ChanceDrop = 70 }
        }
    };

    public static Monstro CriarGuardiaoCoracaoDeLodo() => new()
    {
        Nome = "Guardião do Coração de Lodo",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/ColossoDoVazio.png",
        VidaMaxima = 120, VidaAtual = 120, CR = 6,
        ClasseArmadura = 15, DadosDeVida = "12d10",
        Vulnerabilidades = new() { TipoDano.Radiante, TipoDano.Fogo },
        Resistencias = new() { TipoDano.Necrotico, TipoDano.Acido },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Tentáculos da Névoa", DadoDano = "1d12", ModificadorDano = 3, TipoDano = TipoDano.Acido, BonusAtaque = 7 },
            new AcaoMonstro { Nome = "Pulsação do Mangue Invertido", DadoDano = "1d8", ModificadorDano = 2, TipoDano = TipoDano.Necrotico, BonusAtaque = 6, Descricao = "AoE: Onda de lodo pútrido em toda a arena." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarFragmentoRealidade, ChanceDrop = 60 },
            new LootDrop { ItemFactory = ItemBase.CriarEssenciaNevoa, ChanceDrop = 100 }
        }
    };

    // ── MONSTROS MAPA 4 (INUNDAÇÃO EM AFOGADOS) ────────────────────────────────

    public static Monstro CriarPeixeiroMutante() => new()
    {
        Nome = "Peixeiro Mutante do Mercado",
        Tipo = "Humanoide",
        ImagemArquivo = "sprites/Monstros/PeixeiroMutante.png",
        VidaMaxima = 26, VidaAtual = 26, CR = 2,
        ClasseArmadura = 13, DadosDeVida = "3d8",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Golpe de Facão de Peixe", DadoDano = "1d8", ModificadorDano = 2, TipoDano = TipoDano.Cortante, BonusAtaque = 5 },
            new AcaoMonstro { Nome = "Arremesso de Espinha", DadoDano = "1d4", ModificadorDano = 1, TipoDano = TipoDano.Perfurante, BonusAtaque = 4 }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarEspinhaPeixeMutante, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarMoedaPrata, ChanceDrop = 40 }
        }
    };

    public static Monstro CriarLeviataDoTejipio() => new()
    {
        Nome = "Leviatã do Rio Tejipió",
        Tipo = "Besta",
        ImagemArquivo = "sprites/Monstros/LeviataTejipio.png",
        VidaMaxima = 85, VidaAtual = 85, CR = 5,
        ClasseArmadura = 15, DadosDeVida = "9d10",
        Resistencias = new() { TipoDano.Frio, TipoDano.Acido },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Bote Hidrodinâmico", DadoDano = "2d8", ModificadorDano = 4, TipoDano = TipoDano.Perfurante, BonusAtaque = 7 },
            new AcaoMonstro { Nome = "Jato de Lama Tóxica", DadoDano = "1d10", ModificadorDano = 2, TipoDano = TipoDano.Veneno, BonusAtaque = 6, Descricao = "Cone de esgoto alagado." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarEscamaLeviata, ChanceDrop = 90 },
            new LootDrop { ItemFactory = ItemBase.CriarOlhoCosmico, ChanceDrop = 40 }
        }
    };

    public static Monstro CriarHidroColossoTejipio() => new()
    {
        Nome = "Hidro-Colosso de Afogados",
        Tipo = "Constructo",
        ImagemArquivo = "sprites/Monstros/HidroColossoTejipio.png",
        VidaMaxima = 160, VidaAtual = 160, CR = 7,
        ClasseArmadura = 16, DadosDeVida = "15d10",
        Resistencias = new() { TipoDano.Concussao, TipoDano.Cortante, TipoDano.Perfurante },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Esmagamento de Comporta de Ferro", DadoDano = "2d10", ModificadorDano = 5, TipoDano = TipoDano.Concussao, BonusAtaque = 8 },
            new AcaoMonstro { Nome = "Onda de Toró Invertido", DadoDano = "1d12", ModificadorDano = 3, TipoDano = TipoDano.Trovao, BonusAtaque = 7, Descricao = "Atinge todos os heróis com a força de uma cheia recifense." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarFitaK7Afogados, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarTurbinaComportaTejipio, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarChaveQG, ChanceDrop = 100 }
        }
    };

    // ── MONSTROS MAPA 5 (CAIS JOSÉ ESTELITA) ──────────────────────────────────

    public static Monstro CriarVigiaRffsa() => new()
    {
        Nome = "Vigia Corrompido da RFFSA",
        Tipo = "Morto-Vivo",
        ImagemArquivo = "sprites/Monstros/VigiaRffsa.png",
        VidaMaxima = 28, VidaAtual = 28, CR = 2,
        ClasseArmadura = 14, DadosDeVida = "4d8",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Cacetete Eletrificado", DadoDano = "1d8", ModificadorDano = 2, TipoDano = TipoDano.Raio, BonusAtaque = 5 }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarBobinaFioCobre, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarPeDeCabraBiu, ChanceDrop = 25 }
        }
    };

    public static Monstro CriarGabiruFibraOptica() => new()
    {
        Nome = "Gabiru de Fibra Óptica",
        Tipo = "Besta",
        ImagemArquivo = "sprites/Monstros/GabiruFibraOptica.png",
        VidaMaxima = 20, VidaAtual = 20, CR = 2,
        ClasseArmadura = 13, DadosDeVida = "3d8",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Mordida com Descarga Estática", DadoDano = "1d6", ModificadorDano = 2, TipoDano = TipoDano.Raio, BonusAtaque = 4 }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarFioDeCobre, ChanceDrop = 80 },
            new LootDrop { ItemFactory = ItemBase.CriarDenteToxico, ChanceDrop = 30 }
        }
    };

    public static Monstro CriarCaranguejoBlindadoContainers() => new()
    {
        Nome = "Caranguejo Blindado dos Containers",
        Tipo = "Aquático",
        ImagemArquivo = "sprites/Monstros/CaranguejoBlindadoContainers.png",
        VidaMaxima = 55, VidaAtual = 55, CR = 4,
        ClasseArmadura = 18, DadosDeVida = "7d10",
        Resistencias = new() { TipoDano.Cortante, TipoDano.Perfurante },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Pinça Hidráulica", DadoDano = "1d10", ModificadorDano = 3, TipoDano = TipoDano.Concussao, BonusAtaque = 6, Descricao = "Esmaga blindagens e armaduras." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarChapaAco, ChanceDrop = 85 },
            new LootDrop { ItemFactory = ItemBase.CriarCaboP10Dourado, ChanceDrop = 30 }
        }
    };

    public static Monstro CriarSupervisorSoares() => new()
    {
        Nome = "Supervisor Soares - O Autômato do Cais",
        Tipo = "Constructo",
        ImagemArquivo = "sprites/Monstros/SupervisorSoares.png",
        VidaMaxima = 75, VidaAtual = 75, CR = 5,
        ClasseArmadura = 16, DadosDeVida = "8d10",
        Imunidades = new() { TipoDano.Raio, TipoDano.Veneno },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Golpe de Cabo de Alta Tensão", DadoDano = "1d10", ModificadorDano = 3, TipoDano = TipoDano.Raio, BonusAtaque = 6 },
            new AcaoMonstro { Nome = "Chamado dos Guindastes", DadoDano = "2d8", ModificadorDano = 2, TipoDano = TipoDano.Concussao, BonusAtaque = 6, Descricao = "Gancho esmagador despenca sobre o alvo." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarGanchoAcoPorto, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarEngrenagemBronze, ChanceDrop = 80 }
        }
    };

    public static Monstro CriarVampiroValancaTransmissor() => new()
    {
        Nome = "Vampiro Valança - Forma Transmissora",
        Tipo = "Morto-Vivo",
        ImagemArquivo = "sprites/Monstros/VampiroValanca.png",
        VidaMaxima = 140, VidaAtual = 140, CR = 7,
        ClasseArmadura = 16, DadosDeVida = "14d8",
        Resistencias = new() { TipoDano.Necrotico, TipoDano.Frio, TipoDano.Psiquico },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Palhetada de Som Cortante", DadoDano = "2d8", ModificadorDano = 3, TipoDano = TipoDano.Trovao, BonusAtaque = 7 },
            new AcaoMonstro { Nome = "Drenagem Melódica", DadoDano = "1d10", ModificadorDano = 2, TipoDano = TipoDano.Necrotico, BonusAtaque = 7, Descricao = "Drena a vitalidade do alvo e regenera o Vampiro." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarMicrofoneCromoAbissal, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarPaletoSedaVampiro, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarFitaK7CaisLadoB, ChanceDrop = 100 }
        }
    };

    // ── MONSTROS MAPA 6 (MUSEU DE ARTE DO NORDESTE) ───────────────────────────

    public static Monstro CriarBacamarteiroBarro() => new()
    {
        Nome = "Bacamarteiro de Barro Possuído",
        Tipo = "Constructo",
        ImagemArquivo = "sprites/Monstros/BacamarteiroBarro.png",
        VidaMaxima = 26, VidaAtual = 26, CR = 2,
        ClasseArmadura = 15, DadosDeVida = "4d8",
        Vulnerabilidades = new() { TipoDano.Concussao },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Tiro de Estilhaços de Cerâmica", DadoDano = "1d8", ModificadorDano = 2, TipoDano = TipoDano.Perfurante, BonusAtaque = 5 }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarPedacoArgilaCozida, ChanceDrop = 80 },
            new LootDrop { ItemFactory = ItemBase.CriarEspatulaMestreVitalino, ChanceDrop = 25 }
        }
    };

    public static Monstro CriarTrioForroSombras() => new()
    {
        Nome = "Trio de Forró das Sombras",
        Tipo = "Espectro",
        ImagemArquivo = "sprites/Monstros/EcoDeLama.png",
        VidaMaxima = 22, VidaAtual = 22, CR = 2,
        ClasseArmadura = 12, DadosDeVida = "3d8",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Melodia Hipnótica do Fole", DadoDano = "1d6", ModificadorDano = 2, TipoDano = TipoDano.Psiquico, BonusAtaque = 4, Descricao = "Ondas sônicas que desorientam o alvo." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarSedaColoridaRasgada, ChanceDrop = 70 },
            new LootDrop { ItemFactory = ItemBase.CriarMoedaPrata, ChanceDrop = 50 }
        }
    };

    public static Monstro CriarPassistaFrevoEspectral() => new()
    {
        Nome = "Passista Espectral de Frevo",
        Tipo = "Morto-Vivo",
        ImagemArquivo = "sprites/Monstros/PassistaFrevoEspectral.png",
        VidaMaxima = 30, VidaAtual = 30, CR = 3,
        ClasseArmadura = 16, DadosDeVida = "5d8",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Golpe com Sombrinha Pontiaguda", DadoDano = "1d8", ModificadorDano = 3, TipoDano = TipoDano.Perfurante, BonusAtaque = 6, Descricao = "Ataque rápido com salto acrobático." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarSombrinhaAcoPassista, ChanceDrop = 40 },
            new LootDrop { ItemFactory = ItemBase.CriarSedaColoridaRasgada, ChanceDrop = 80 }
        }
    };

    public static Monstro CriarQuimeraNanquimCordel() => new()
    {
        Nome = "A Quimera de Nanquim e Cordel",
        Tipo = "Monstruosidade",
        ImagemArquivo = "sprites/Monstros/QuimeraNanquimCordel.png",
        VidaMaxima = 95, VidaAtual = 95, CR = 6,
        ClasseArmadura = 16, DadosDeVida = "10d10",
        Vulnerabilidades = new() { TipoDano.Fogo },
        Resistencias = new() { TipoDano.Cortante, TipoDano.Perfurante },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Garra de Tinta Ácida", DadoDano = "2d6", ModificadorDano = 3, TipoDano = TipoDano.Acido, BonusAtaque = 7 },
            new AcaoMonstro { Nome = "Rajada de Páginas Cortantes", DadoDano = "2d8", ModificadorDano = 2, TipoDano = TipoDano.Cortante, BonusAtaque = 6, Descricao = "Lâminas de papel afiado de cordel." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarMatrizXilogravura, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarTintaNegraEncantada, ChanceDrop = 90 }
        }
    };

    public static Monstro CriarCaranguejoCosmicoPrimordial() => new()
    {
        Nome = "O Caranguejo Cósmico Primordial",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/CarangueijoInvertidoBoss.png",
        VidaMaxima = 190, VidaAtual = 190, CR = 8,
        ClasseArmadura = 17, DadosDeVida = "18d10",
        Resistencias = new() { TipoDano.Concussao, TipoDano.Cortante, TipoDano.Perfurante, TipoDano.Frio },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Pinça Esmagadora de Muralhas", DadoDano = "2d10", ModificadorDano = 4, TipoDano = TipoDano.Concussao, BonusAtaque = 8 },
            new AcaoMonstro { Nome = "Cuspe de Lodo Temporal", DadoDano = "2d8", ModificadorDano = 3, TipoDano = TipoDano.Acido, BonusAtaque = 7, Descricao = "Reduz o movimento do alvo." },
            new AcaoMonstro { Nome = "Olhar do Vazio do Mangue", DadoDano = "3d8", ModificadorDano = 0, TipoDano = TipoDano.Psiquico, BonusAtaque = 7, Descricao = "Onda psíquica primordial do Toca-Fitas do Juízo." }
        },
        TabelaLoot = new()
        {
            new LootDrop { ItemFactory = ItemBase.CriarFitaMasterCromoCosmico, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarFragmentoRealidade, ChanceDrop = 100 },
            new LootDrop { ItemFactory = ItemBase.CriarRaizApocalipse, ChanceDrop = 100 }
        }
    };
}

public class AcaoMonstro
{
    public string Nome { get; set; } = string.Empty;
    public int BonusAtaque { get; set; }
    public string DadoDano { get; set; } = string.Empty;
    public TipoDano TipoDano { get; set; }
    public int ModificadorDano { get; set; }
    public string Descricao { get; set; } = string.Empty;
    /// <summary>Principal = ação normal, Bonus = ação bônus, Reacao = reação.</summary>
    public TipoAcao TipoAcao { get; set; } = TipoAcao.Principal;
}

public class LootDrop
{
    [System.Text.Json.Serialization.JsonIgnore]
    public Func<ItemBase>? ItemFactory { get; set; }
    public int ChanceDrop { get; set; } // 0 a 100
}
