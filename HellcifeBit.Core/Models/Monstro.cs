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

    public static Monstro CriarRatoDoCanal() => new()
    {
        Nome = "Rato do Canal",
        Tipo = "Besta",
        ImagemArquivo = "sprites/Monstros/RatodoCanal.png",
        VidaMaxima = 10, VidaAtual = 10, CR = 1,
        ClasseArmadura = 10, DadosDeVida = "1d8",
        Acoes = new() { new AcaoMonstro { Nome = "Mordida Tóxica", DadoDano = "1d4", ModificadorDano = 0, TipoDano = TipoDano.Veneno, BonusAtaque = 3 } }
    };


    public static Monstro CriarGabiruAlado() => new()
    {
        Nome = "Gabirus Alado",
        Tipo = "Besta",
        ImagemArquivo = "sprites/Monstros/GabiruAlado.png",
        VidaMaxima = 18, VidaAtual = 18, CR = 1,
        ClasseArmadura = 8, DadosDeVida = "1d8",
        Acoes = new() { new AcaoMonstro { Nome = "Mordida Tóxica", DadoDano = "1d4", ModificadorDano = 0, TipoDano = TipoDano.Veneno, BonusAtaque = 3 } }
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
        }
    };

    public static Monstro CriarMoradorZumbi() => new()
    {
        Nome = "Moradores Zumbi",
        Tipo = "Morto-Vivo",
        ImagemArquivo = "sprites/Monstros/MoradorZumbi.png",
        VidaMaxima = 30, VidaAtual = 30, CR = 3,
        ClasseArmadura = 9, DadosDeVida = "3d8",
        Acoes = new() { new AcaoMonstro { Nome = "Mordida Tóxica", DadoDano = "1d8", ModificadorDano = 1, TipoDano = TipoDano.Veneno, BonusAtaque = 3 } }
    };

    public static Monstro CriarMoradorZumbi2() => new()
    {
        Nome = "Moradores Zumbi",
        Tipo = "Morto-Vivo",
        ImagemArquivo = "sprites/Monstros/MoradorZumbi2.png",
        VidaMaxima = 30, VidaAtual = 30, CR = 3,
        ClasseArmadura = 9, DadosDeVida = "3d8",
        Acoes = new() { new AcaoMonstro { Nome = "Mordida Tóxica", DadoDano = "1d8", ModificadorDano = 1, TipoDano = TipoDano.Veneno, BonusAtaque = 3 } }
    };

    public static Monstro CriarPneuAmaldicoado() => new()
    {
        Nome = "Pneu Amaldiçoado",
        Tipo = "Constructo",
        ImagemArquivo = "sprites/Monstros/PneuAmaldicoado.png",
        VidaMaxima = 15, VidaAtual = 15, CR = 1,
        ClasseArmadura = 12, DadosDeVida = "2d8",
        Acoes = new() { new AcaoMonstro { Nome = "Atropelamento", DadoDano = "1d6", ModificadorDano = 1, TipoDano = TipoDano.Concussao, BonusAtaque = 4 } }
    };

    public static Monstro CriarMotorAmaldicoado() => new()
    {
        Nome = "Motor Assombrado",
        Tipo = "Constructo",
        ImagemArquivo = "sprites/Monstros/MotorAmaldicoado.png",
        VidaMaxima = 15, VidaAtual = 15, CR = 1,
        ClasseArmadura = 14, DadosDeVida = "3d8",
        Acoes = new() { new AcaoMonstro { Nome = "Fumaça Tóxica", DadoDano = "1d8", ModificadorDano = 0, TipoDano = TipoDano.Fogo, BonusAtaque = 3 } }
    };

    public static Monstro CriarCarangueijoInvertido() => new()
    {
        Nome = "Carangueijo Invertido",
        Tipo = "Aquatico",
        ImagemArquivo = "sprites/Monstros/CarangueijoInvertido.png",
        VidaMaxima = 50, VidaAtual = 50, CR = 4,
        ClasseArmadura = 20, DadosDeVida = "6d10",
        Acoes = new() { new AcaoMonstro { Nome = "Atropelamento", DadoDano = "1d6", ModificadorDano = 1, TipoDano = TipoDano.Concussao, BonusAtaque = 4 } }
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
        }
    };

    // ── Monstros do Ibura ──────────────────────────────────────────────────

    public static Monstro CriarCachorroSelvagem() => new()
    {
        Nome = "Cachorro Selvagem",
        Tipo = "Besta",
        ImagemArquivo = "sprites/Monstros/CachorroSelvagem.png",
        VidaMaxima = 12, VidaAtual = 12, CR = 1,
        Forca = 12, Destreza = 14, Constituicao = 10,
        ClasseArmadura = 11, DadosDeVida = "2d6",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Mordida Raivosa", DadoDano = "1d6", ModificadorDano = 1, TipoDano = TipoDano.Perfurante, BonusAtaque = 4 }
        }
    };

    public static Monstro CriarMaquinaMusculacaoPossuida() => new()
    {
        Nome = "Máquina de Musculação Possuída",
        Tipo = "Constructo",
        ImagemArquivo = "sprites/Monstros/MaquinaPossuida.png",
        VidaMaxima = 20, VidaAtual = 20, CR = 2,
        Forca = 16, Destreza = 6, Constituicao = 14,
        ClasseArmadura = 15, DadosDeVida = "3d8",
        Imunidades = new() { TipoDano.Veneno, TipoDano.Psiquico },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Esmagamento de Peso", DadoDano = "1d10", ModificadorDano = 2, TipoDano = TipoDano.Concussao, BonusAtaque = 5 },
            new AcaoMonstro { Nome = "Cabo de Aço Chicote", DadoDano = "1d6", ModificadorDano = 1, TipoDano = TipoDano.Cortante, BonusAtaque = 4 }
        }
    };

    public static Monstro CriarMoradorZumbiIbura() => new()
    {
        Nome = "Zumbi do Ibura",
        Tipo = "Morto-Vivo",
        ImagemArquivo = "sprites/Monstros/MoradorZumbi3.png",
        VidaMaxima = 22, VidaAtual = 22, CR = 2,
        Forca = 13, Destreza = 6, Constituicao = 14,
        ClasseArmadura = 8, DadosDeVida = "3d8",
        Imunidades = new() { TipoDano.Veneno },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Garras Podres", DadoDano = "1d8", ModificadorDano = 1, TipoDano = TipoDano.Necrotico, BonusAtaque = 3 }
        }
    };

    public static Monstro CriarNoiaDaLadeira() => new()
    {
        Nome = "Nóia da Ladeira",
        Tipo = "Humanoide",
        ImagemArquivo = "sprites/Monstros/NoiaDaLadeira.png",
        VidaMaxima = 16, VidaAtual = 16, CR = 2,
        Forca = 10, Destreza = 16, Constituicao = 10,
        ClasseArmadura = 13, DadosDeVida = "2d8",
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Navalhada", DadoDano = "1d6", ModificadorDano = 2, TipoDano = TipoDano.Cortante, BonusAtaque = 5 },
            new AcaoMonstro { Nome = "Pedrada Certeira", DadoDano = "1d4", ModificadorDano = 1, TipoDano = TipoDano.Concussao, BonusAtaque = 4, Descricao = "Ataque à distância." }
        }
    };

    public static Monstro CriarSombraHomemDePreto() => new()
    {
        Nome = "Sombra do Homem de Preto",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/HomemDePreto_NPC.png",
        VidaMaxima = 80, VidaAtual = 80, CR = 4,
        Forca = 14, Destreza = 16, Constituicao = 14,
        Inteligencia = 16, Sabedoria = 14, Carisma = 18,
        ClasseArmadura = 16, DadosDeVida = "6d10",
        Resistencias = new() { TipoDano.Necrotico, TipoDano.Psiquico },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Ilusão Sombria", DadoDano = "1d12", ModificadorDano = 3, TipoDano = TipoDano.Psiquico, BonusAtaque = 6, Descricao = "Manipula a mente do alvo com visões do Mangue." },
            new AcaoMonstro { Nome = "Toque Gélido", DadoDano = "1d8", ModificadorDano = 2, TipoDano = TipoDano.Necrotico, BonusAtaque = 5 }
        }
    };

    public static Monstro CriarHomemDePretoFormaInvertida() => new()
    {
        Nome = "Homem de Preto — Forma Invertida",
        Tipo = "Aberração",
        ImagemArquivo = "sprites/Monstros/HomemDePreto_Boss.png",
        VidaMaxima = 200, VidaAtual = 200, CR = 7,
        Forca = 18, Destreza = 14, Constituicao = 18,
        Inteligencia = 18, Sabedoria = 16, Carisma = 20,
        ClasseArmadura = 18, DadosDeVida = "12d10",
        Resistencias = new() { TipoDano.Fogo, TipoDano.Gelo, TipoDano.Raio },
        Imunidades = new() { TipoDano.Necrotico, TipoDano.Veneno },
        ProficienciasSalvaguarda = new() { Atributo.Sabedoria, Atributo.Carisma, Atributo.Constituicao },
        Acoes = new()
        {
            new AcaoMonstro { Nome = "Mangue Invertido", DadoDano = "2d12", ModificadorDano = 4, TipoDano = TipoDano.Necrotico, BonusAtaque = 8, Descricao = "Invoca a energia do Mangue para atacar todos." },
            new AcaoMonstro { Nome = "Pacto Sombrio", DadoDano = "1d10", ModificadorDano = 3, TipoDano = TipoDano.Psiquico, BonusAtaque = 7, Descricao = "Drena a vontade do alvo." },
            new AcaoMonstro { Nome = "Garras do Abismo", DadoDano = "1d15", ModificadorDano = 5, TipoDano = TipoDano.Cortante, BonusAtaque = 7 }
        },
        AcoesBonus = new()
        {
            new AcaoMonstro { Nome = "Regeneração Sombria", DadoDano = "1d8", ModificadorDano = 0, TipoDano = TipoDano.Necrotico, BonusAtaque = 0, Descricao = "Recupera HP a cada rodada." }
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
