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

    // ── ITENS DO SISTEMA DE LOOT (DROPS) ────────────────────────────────────

    // --- Venda / Materiais ---
    public static ItemBase CriarFioDeCobre() => new ItemBase { Nome = "Pedaço de Fio de Cobre", Descricao = "Um fio de cobre queimado, vale alguns trocados.", Tipo = TipoItem.Tesouro, Peso = 0.1m, Preco = 5 };
    public static ItemBase CriarDenteToxico() => new ItemBase { Nome = "Dente Tóxico de Rato", Descricao = "Dente sujo que exala veneno.", Tipo = TipoItem.Misc, Peso = 0.1m, Preco = 10 };
    public static ItemBase CriarAsaCouroPodre() => new ItemBase { Nome = "Asa de Couro Podre", Descricao = "Pedaço de asa de um gabiru mutante.", Tipo = TipoItem.Misc, Peso = 0.2m, Preco = 10 };
    public static ItemBase CriarTrombaSanguessuga() => new ItemBase { Nome = "Tromba Sanguessuga", Descricao = "Parte de uma muriçoca gigante.", Tipo = TipoItem.Tesouro, Peso = 0.2m, Preco = 15 };
    public static ItemBase CriarIsqueiroQuebrado() => new ItemBase { Nome = "Isqueiro Quebrado", Descricao = "Ainda dá faísca.", Tipo = TipoItem.Tesouro, Peso = 0.1m, Preco = 5 };
    public static ItemBase CriarSprayVazio() => new ItemBase { Nome = "Spray de Pimenta Vazio", Descricao = "Lata amassada.", Tipo = TipoItem.Tesouro, Peso = 0.1m, Preco = 2 };
    public static ItemBase CriarRelogioFalsificado() => new ItemBase { Nome = "Relógio Falsificado", Descricao = "Parou às 3 da manhã.", Tipo = TipoItem.Tesouro, Peso = 0.2m, Preco = 20 };
    public static ItemBase CriarPedacoCamisa() => new ItemBase { Nome = "Pedaço de Camisa de Time", Descricao = "Pano rasgado do Santa Cruz.", Tipo = TipoItem.Misc, Peso = 0.1m, Preco = 5 };
    public static ItemBase CriarPedacoCarapaca() => new ItemBase { Nome = "Pedaço de Carapaça", Descricao = "Pedaço resistente de um crustáceo.", Tipo = TipoItem.Misc, Peso = 0.5m, Preco = 15 };
    public static ItemBase CriarGosmaFluorescente() => new ItemBase { Nome = "Gosma Fluorescente", Descricao = "Brilha no escuro.", Tipo = TipoItem.Tesouro, Peso = 0.5m, Preco = 25 };
    public static ItemBase CriarLascaMadeira() => new ItemBase { Nome = "Lasca de Madeira Podre", Descricao = "Inútil na maioria das vezes.", Tipo = TipoItem.Tesouro, Peso = 0.2m, Preco = 3 };
    public static ItemBase CriarLodoNecrotico() => new ItemBase { Nome = "Lodo Necrótico", Descricao = "Pedaço de lama solidificada que ainda pulsa.", Tipo = TipoItem.Misc, Peso = 0.5m, Preco = 15 };
    public static ItemBase CriarBorrachaDerretida() => new ItemBase { Nome = "Borracha Derretida", Descricao = "Cheira a asfalto quente.", Tipo = TipoItem.Misc, Peso = 0.5m, Preco = 10 };
    public static ItemBase CriarVelaIgnicao() => new ItemBase { Nome = "Vela de Ignição Velha", Descricao = "Peça enferrujada.", Tipo = TipoItem.Tesouro, Peso = 0.2m, Preco = 10 };
    public static ItemBase CriarGarraMutante() => new ItemBase { Nome = "Garra Mutante", Descricao = "Afiada e perigosa.", Tipo = TipoItem.Misc, Peso = 0.3m, Preco = 20 };
    public static ItemBase CriarPedacoTentaculo() => new ItemBase { Nome = "Pedaço de Tentáculo", Descricao = "Ainda se mexe.", Tipo = TipoItem.Misc, Peso = 0.5m, Preco = 30 };
    public static ItemBase CriarMoedaPrata() => new ItemBase { Nome = "Moeda de Prata Amassada", Descricao = "Dinheiro é dinheiro.", Tipo = TipoItem.Tesouro, Peso = 0.1m, Preco = 10 };
    public static ItemBase CriarOssoCalcinado() => new ItemBase { Nome = "Osso Calcinado", Descricao = "Resto de um esqueleto.", Tipo = TipoItem.Misc, Peso = 0.2m, Preco = 5 };
    public static ItemBase CriarDenteOuroFalso() => new ItemBase { Nome = "Dente de Ouro Falso", Descricao = "Parece valer mais do que realmente vale.", Tipo = TipoItem.Tesouro, Peso = 0.1m, Preco = 20 };

    // --- Raros / Equipamentos / Consumíveis ---
    public static ItemBase CriarGlandulaVeneno() => new ItemBase { Nome = "Glândula de Veneno", Descricao = "Pode ser arremessada para causar dano venenoso.", Tipo = TipoItem.Pocao, Peso = 0.2m, Preco = 50 };
    public static ItemBase CriarOlhoLaser() => new ItemBase { Nome = "Olho Laser Quebrado", Descricao = "Pode ter algum uso arcano.", Tipo = TipoItem.Misc, Peso = 0.2m, Preco = 60 };
    public static ItemBase CriarSangueMutante() => new ItemBase { Nome = "Frasco de Sangue Mutante", Descricao = "Recupera 10 HP, mas pode causar enjoo.", Tipo = TipoItem.Pocao, Peso = 0.3m, Preco = 30 };
    public static ItemBase CriarPocaoCuraPequena() => new ItemBase { Nome = "Poção de Cura Pequena", Descricao = "Restaura 1d4+1 HP.", Tipo = TipoItem.Pocao, Peso = 0.3m, Preco = 25 };
    public static ItemBase CriarFacaSerra() => new ItemBase { Nome = "Faca de Serra Enferrujada", Descricao = "Arma precária.", Tipo = TipoItem.Arma, DadoDano = "1d4", TipoDanoArma = TipoDano.Cortante, Peso = 0.5m, Preco = 15 };
    public static ItemBase CriarSapatoConga() => new ItemBase { Nome = "Sapato Conga Rasgado", Descricao = "+1 em testes de Fuga.", Tipo = TipoItem.Misc, Peso = 0.5m, Preco = 30 };
    public static ItemBase CriarMucoPantano() => new ItemBase { Nome = "Muco do Pântano", Descricao = "Pomada asquerosa que cura queimaduras.", Tipo = TipoItem.Pocao, Peso = 0.2m, Preco = 40 };
    public static ItemBase CriarPincaEsmagadora() => new ItemBase { Nome = "Pinça Esmagadora", Descricao = "Arma improvisada potente.", Tipo = TipoItem.Arma, DadoDano = "1d6", TipoDanoArma = TipoDano.Concussao, Peso = 3.0m, Preco = 60 };
    public static ItemBase CriarOlhoCosmico() => new ItemBase { Nome = "Olho Cósmico", Descricao = "Acessório: +1 RAC.", Tipo = TipoItem.Misc, Peso = 0.1m, Preco = 80 };
    public static ItemBase CriarConchaProtetora() => new ItemBase { Nome = "Concha Espiral Protetora", Descricao = "Escudo natural.", Tipo = TipoItem.Escudo, BonusCA = 2, Peso = 4.0m, Preco = 70 };
    public static ItemBase CriarCipoEstrangulador() => new ItemBase { Nome = "Cipó Estrangulador", Descricao = "Pode imobilizar alvos temporariamente.", Tipo = TipoItem.Misc, Peso = 0.5m, Preco = 40 };
    public static ItemBase CriarLamaSolidificada() => new ItemBase { Nome = "Lama Solidificada", Descricao = "Arma de arremesso.", Tipo = TipoItem.Arma, DadoDano = "1d4", TipoDanoArma = TipoDano.Concussao, AlcanceCurto = 20, AlcanceLongo = 60, EhArmaDeDistancia = true, Peso = 0.5m, Preco = 20 };
    public static ItemBase CriarCalotaCortante() => new ItemBase { Nome = "Calota Cortante", Descricao = "Usada como chakram.", Tipo = TipoItem.Arma, DadoDano = "1d6", TipoDanoArma = TipoDano.Cortante, AlcanceCurto = 20, AlcanceLongo = 60, EhArmaDeDistancia = true, Peso = 1.0m, Preco = 30 };
    public static ItemBase CriarOleoToxico() => new ItemBase { Nome = "Óleo Tóxico", Descricao = "Consumível: pode ser ateado fogo.", Tipo = TipoItem.Pocao, Peso = 0.5m, Preco = 50 };
    public static ItemBase CriarFragmentoRealidade() => new ItemBase { Nome = "Fragmento de Realidade", Descricao = "Item estranho e muito valioso.", Tipo = TipoItem.Tesouro, Peso = 0.1m, Preco = 200 };
    public static ItemBase CriarCerebroSombrio() => new ItemBase { Nome = "Cérebro Sombrio", Descricao = "Restaura usos de habilidades arcanas.", Tipo = TipoItem.Pocao, Peso = 0.5m, Preco = 150 };
    public static ItemBase CriarCaniveteCego() => new ItemBase { Nome = "Canivete Cego", Descricao = "Mal corta pão.", Tipo = TipoItem.Arma, DadoDano = "1d3", TipoDanoArma = TipoDano.Cortante, Peso = 0.2m, Preco = 5 };

    // --- Boss Drops (Épicos) ---
    public static ItemBase CriarSacoVazio() => new ItemBase { Nome = "Saco do Vazio", Descricao = "Material mágico essencial para rituais.", Tipo = TipoItem.Misc, Peso = 0.5m, Preco = 300 };
    public static ItemBase CriarAmuletoTentaculos() => new ItemBase { Nome = "Amuleto dos Tentáculos", Descricao = "+2 em rolagens de Ataque.", Tipo = TipoItem.Misc, Peso = 0.2m, Preco = 400 };
    public static ItemBase CriarRaizApocalipse() => new ItemBase { Nome = "Raiz do Apocalipse", Descricao = "Arma Nível 4.", Tipo = TipoItem.Arma, DadoDano = "1d12", TipoDanoArma = TipoDano.Concussao, Peso = 5.0m, Preco = 500 };
    public static ItemBase CriarCascaOgroide() => new ItemBase { Nome = "Casca Ogroide", Descricao = "Concede +3 HP Máximo.", Tipo = TipoItem.Misc, Peso = 1.0m, Preco = 350 };
    public static ItemBase CriarChaveQG() => new ItemBase { Nome = "Chave do Quartel-General", Descricao = "Abre portas seladas do Museu de Arte do Nordeste.", Tipo = TipoItem.Misc, Peso = 0.1m, Preco = 1000 };

    // ── ITENS MAPA 2 (IBURA) ────────────────────────────────────────────────
    
    public static ItemBase CriarCaldoCanaMutante() => new ItemBase
    {
        Nome = "Caldo de Cana Mutante",
        Descricao = "Recupera 50 HP instantaneamente e cura envenenamento.",
        Tipo = TipoItem.Pocao,
        Peso = 1.0m,
        Preco = 150,
        ImagemArquivo = "CaldoCana.png"
    };

    public static ItemBase CriarOculosManguebeat() => new ItemBase
    {
        Nome = "Óculos Escuros do Manguebeat",
        Descricao = "Concede +2 em RAC (Sabedoria/Inteligência) e resistência a ilusões.",
        Tipo = TipoItem.Acessorio,
        BonusCA = 0,
        Peso = 0.2m,
        Preco = 300,
        ImagemArquivo = "OculosManguebeat.png"
    };

    public static ItemBase CriarFlechaSangrenta() => new ItemBase { Nome = "Flecha Sangrenta", Descricao = "Munição de Ranger. Aplica o status Sangrando no alvo.", Tipo = TipoItem.Municao, Peso = 0.05m, Preco = 10, ImagemArquivo = "Mochila.png" };
    public static ItemBase CriarFlechaVenenosa() => new ItemBase { Nome = "Flecha Venenosa", Descricao = "Munição de Ranger. Aplica o status Envenenado no alvo.", Tipo = TipoItem.Municao, Peso = 0.05m, Preco = 10, ImagemArquivo = "Mochila.png" };
    public static ItemBase CriarFlechaLetargica() => new ItemBase { Nome = "Flecha Letárgica", Descricao = "Munição de Ranger. Aplica letargia (Atordoado).", Tipo = TipoItem.Municao, Peso = 0.05m, Preco = 15, ImagemArquivo = "Mochila.png" };

    // ── Itens e Loots da Lagoa do Araçá (A Floresta Sombria) ─────────────────
    public static ItemBase CriarDenteEsverdeado() => new ItemBase { Nome = "Dente Esverdeado", Descricao = "Dente afiado e corrompido pela névoa da Lagoa.", Tipo = TipoItem.Tesouro, Peso = 0.1m, Preco = 12 };
    public static ItemBase CriarPedacoPauAfiado() => new ItemBase { Nome = "Pedaço de Pau Afiado", Descricao = "Arma tosca de madeira podre usada pelos goblins.", Tipo = TipoItem.Arma, DadoDano = "1d4", TipoDanoArma = TipoDano.Perfurante, Peso = 1.0m, Preco = 5 };
    public static ItemBase CriarMachadoEnferrujadoMangue() => new ItemBase { Nome = "Machado Enferrujado do Mangue", Descricao = "Arma pesada Nível 2 impregnada de lama corrosiva.", Tipo = TipoItem.Arma, DadoDano = "1d10", TipoDanoArma = TipoDano.Cortante, Peso = 6.0m, Preco = 80 };
    public static ItemBase CriarBulboToxico() => new ItemBase { Nome = "Bulbo Tóxico", Descricao = "Glândula vegetal pulsante que exala vapor roxo.", Tipo = TipoItem.Misc, Peso = 0.3m, Preco = 25 };
    public static ItemBase CriarSeivaCorrompida() => new ItemBase { Nome = "Frasco de Seiva Corrompida", Descricao = "Consumível: pode ser esfregada na arma para conceder dano venenoso.", Tipo = TipoItem.Pocao, Peso = 0.2m, Preco = 45 };
    public static ItemBase CriarPedregulhoMusgo() => new ItemBase { Nome = "Pedregulho com Musgo Cósmico", Descricao = "Fragmento de rocha fluorescente do labirinto.", Tipo = TipoItem.Tesouro, Peso = 1.5m, Preco = 35 };
    public static ItemBase CriarCoracaoPedraPulsante() => new ItemBase { Nome = "Coração de Pedra Pulsante", Descricao = "Acessório lendário do Golem: concede +5 de HP Máximo.", Tipo = TipoItem.Acessorio, Peso = 2.0m, Preco = 250 };
    public static ItemBase CriarEspadaLongaLodo() => new ItemBase { Nome = "Espada Longa Coberta de Lodo", Descricao = "Arma Nível 3 que pertenceu a um cavaleiro errante da Lagoa.", Tipo = TipoItem.Arma, DadoDano = "1d8", TipoDanoArma = TipoDano.Cortante, Peso = 3.5m, Preco = 180 };
    public static ItemBase CriarEssenciaNevoa() => new ItemBase { Nome = "Essência da Névoa Engarrafada", Descricao = "Gás condensado ciano e roxo. Muito valioso para alquimistas.", Tipo = TipoItem.Tesouro, Peso = 0.2m, Preco = 90 };
    public static ItemBase CriarFragmentoMemoria() => new ItemBase { Nome = "Fragmento de Memória", Descricao = "Cristal que sussurra lembranças antigas. Concede +1 em Salvaguardas Mentais.", Tipo = TipoItem.Acessorio, Peso = 0.1m, Preco = 200 };
    public static ItemBase CriarPincaEnvenenada() => new ItemBase { Nome = "Pinça Envenenada", Descricao = "Garra de caranguejo abissal transformada em arma de punho Nível 2.", Tipo = TipoItem.Arma, DadoDano = "1d6", TipoDanoArma = TipoDano.Veneno, Peso = 2.5m, Preco = 95 };
    public static ItemBase CriarGarraRetorcidaPulsante() => new ItemBase { Nome = "Garra Retorcida e Pulsante", Descricao = "Galho vivo de mangue corrompido que ainda se retorce. Material alquímico valioso.", Tipo = TipoItem.Misc, Peso = 0.8m, Preco = 55 };
    public static ItemBase CriarMalhaAcoDerretida() => new ItemBase { Nome = "Malha de Aço Derretida", Descricao = "Placa de armadura corroída por ácido da névoa. Excelente matéria-prima para forjas.", Tipo = TipoItem.Misc, Peso = 2.5m, Preco = 85 };
    public static ItemBase CriarPocaoPurificacao() => new ItemBase { Nome = "Poção de Purificação do Araçá", Descricao = "Elixir sagrado do Irmão Folha-Seca: remove condições venenosas e alucinações.", Tipo = TipoItem.Pocao, Peso = 0.3m, Preco = 40 };

    // ── Itens e Loots da Inundação em Afogados ─────────────────────────────────
    public static ItemBase CriarEspinhaPeixeMutante() => new ItemBase { Nome = "Espinha de Peixe Mutante", Descricao = "Adaga afiada forjada com espinha de bagre do Tejipió.", Tipo = TipoItem.Arma, DadoDano = "1d4", TipoDanoArma = TipoDano.Perfurante, Peso = 0.3m, Preco = 18 };
    public static ItemBase CriarEscamaLeviata() => new ItemBase { Nome = "Escama de Leviatã do Tejipió", Descricao = "Carapaça hidrodinâmica escura. Material valioso de armadura.", Tipo = TipoItem.Misc, Peso = 1.0m, Preco = 120 };
    public static ItemBase CriarFitaK7Afogados() => new ItemBase { Nome = "Fita K7 Secreta do Galo da Madrugada", Descricao = "A lendária Fita K7 buscada pelo Mago Rossi. Contém o frevo proibido que sela o portal.", Tipo = TipoItem.Tesouro, Peso = 0.1m, Preco = 1000 };
    public static ItemBase CriarBanhoDescarregoDonaMocinha() => new ItemBase { Nome = "Banho de Descarrego da Dona Mocinha", Descricao = "Água de cheiro com arruda, manjericão e guiné de Afogados. Recupera 30 HP e afasta corrupção.", Tipo = TipoItem.Pocao, Peso = 0.5m, Preco = 75 };
    public static ItemBase CriarAguaBentaTerreiroXango() => new ItemBase { Nome = "Água Benta de Xangô do Terreiro", Descricao = "Bálsamo sagrado consagrado por Pai Tobias: concede imunidade ao próximo ataque necrótico e cura 40 HP.", Tipo = TipoItem.Pocao, Peso = 0.5m, Preco = 110 };
    public static ItemBase CriarTurbinaComportaTejipio() => new ItemBase { Nome = "Núcleo de Turbina da Comporta", Descricao = "Engrenagem colossal biomecânica resgatada do Hidro-Colosso. Pulsa com a energia das cheias.", Tipo = TipoItem.Tesouro, Peso = 4.0m, Preco = 500 };

    // ── Itens e Loots do Mapa 5: Cais José Estelita ───────────────────────────
    public static ItemBase CriarPeDeCabraBiu() => new ItemBase { Nome = "Pé-de-Cabra Reforçado do Biu", Descricao = "Arma Nível 2 forjada na oficina da RFFSA. +2 para arrombar trancas.", Tipo = TipoItem.Arma, DadoDano = "1d6", TipoDanoArma = TipoDano.Concussao, Peso = 2.0m, Preco = 110 };
    public static ItemBase CriarCaboP10Dourado() => new ItemBase { Nome = "Cabo P10 Dourado de Zé Corisco", Descricao = "Acessório: condutor acústico que concede +1 em testes de concentração mágica e salvaguardas contra atordoamento.", Tipo = TipoItem.Acessorio, Peso = 0.3m, Preco = 220 };
    public static ItemBase CriarGanchoAcoPorto() => new ItemBase { Nome = "Gancho de Aço Forjado a Fogo", Descricao = "Arma pesada Nível 3 retirada do guindaste do Cais. Permite puxar alvos médios.", Tipo = TipoItem.Arma, DadoDano = "1d8", TipoDanoArma = TipoDano.Perfurante, Peso = 4.5m, Preco = 280 };
    public static ItemBase CriarMicrofoneCromoAbissal() => new ItemBase { Nome = "Microfone de Cromo Abissal", Descricao = "Foco Arcano/Cajado Nível 3 de Vampiro Valança: concede +2 em ataques mágicos e +1d6 de dano de Trovão.", Tipo = TipoItem.Arma, DadoDano = "1d8", TipoDanoArma = TipoDano.Trovao, Peso = 1.8m, Preco = 650 };
    public static ItemBase CriarPaletoSedaVampiro() => new ItemBase { Nome = "Paletó de Seda do Vampiro", Descricao = "Armadura Leve Nível 3: CA 13 + Modificador de Destreza. Concede resistência a dano Psíquico.", Tipo = TipoItem.Armadura, BonusCA = 13, LimiteDestreza = null, Peso = 2.0m, Preco = 500 };
    public static ItemBase CriarFitaK7CaisLadoB() => new ItemBase { Nome = "Fita K7 do Cais (Lado B Proibido)", Descricao = "Fita de cromo gravada com a frequência de transmissão pirata de Vampiro Valança.", Tipo = TipoItem.Tesouro, Peso = 0.1m, Preco = 800 };
    public static ItemBase CriarBobinaFioCobre() => new ItemBase { Nome = "Bobina de Fio de Cobre", Descricao = "Material eletrotécnico raro retirado dos transformadores do cais.", Tipo = TipoItem.Misc, Peso = 0.8m, Preco = 45 };
    public static ItemBase CriarChapaAco() => new ItemBase { Nome = "Chapa de Aço Naval", Descricao = "Placa espessa de blindagem dos containers.", Tipo = TipoItem.Misc, Peso = 3.0m, Preco = 60 };
    public static ItemBase CriarEngrenagemBronze() => new ItemBase { Nome = "Engrenagem de Bronze Pesada", Descricao = "Peça mecânica dos guindastes elétricos.", Tipo = TipoItem.Tesouro, Peso = 1.2m, Preco = 50 };

    // ── Itens e Loots do Mapa 6: Museu de Arte do Nordeste ───────────────────
    public static ItemBase CriarEspatulaMestreVitalino() => new ItemBase { Nome = "Espátula de Modelar do Mestre", Descricao = "Ferramenta sagrada do Mestre Vitalino: permite reparar armaduras e escudos em descansos curtos.", Tipo = TipoItem.Ferramenta, Peso = 0.2m, Preco = 350 };
    public static ItemBase CriarSombrinhaAcoPassista() => new ItemBase { Nome = "Sombrinha de Aço do Passista", Descricao = "Arma Nível 3 ágil: 1d6 perfurante com ponta de agulha. Concede +1 na CA quando empunhada com uma mão livre.", Tipo = TipoItem.Arma, DadoDano = "1d6", TipoDanoArma = TipoDano.Perfurante, Peso = 1.2m, Preco = 320 };
    public static ItemBase CriarMatrizXilogravura() => new ItemBase { Nome = "Matriz de Xilogravura Protetora", Descricao = "Amuleto entalhado em cedro sagrado: concede resistência a dano cortante e perfurante 1 vez por combate.", Tipo = TipoItem.Acessorio, Peso = 0.4m, Preco = 400 };
    public static ItemBase CriarFitaMasterCromoCosmico() => new ItemBase { Nome = "Fita Master de Cromo Cósmico", Descricao = "A relíquia sonora primordial resgatada do Toca-Fitas do Juízo. É a chave que abre a fenda do Marco Zero!", Tipo = TipoItem.Tesouro, Peso = 0.1m, Preco = 2000 };
    public static ItemBase CriarPedacoArgilaCozida() => new ItemBase { Nome = "Pedaço de Argila Sagrada", Descricao = "Material puro de Caruaru abençoado pelas rezadeiras.", Tipo = TipoItem.Misc, Peso = 0.5m, Preco = 40 };
    public static ItemBase CriarSedaColoridaRasgada() => new ItemBase { Nome = "Seda Colorida Rasgada", Descricao = "Tecido encantado que flutuava nas galerias do frevo.", Tipo = TipoItem.Misc, Peso = 0.1m, Preco = 30 };
    public static ItemBase CriarTintaNegraEncantada() => new ItemBase { Nome = "Frasco de Tinta Negra de Cordel", Descricao = "Nanquim alquímico usado nos rituais de manifestação gráfica.", Tipo = TipoItem.Misc, Peso = 0.3m, Preco = 85 };

    public static ItemBase CriarArmaNivel4(ClassePersonagem classe)
    {
        string nomeArma = "Arma Nível 4";
        string imagemArma = "../Armas/Espada-nivel-4.png";
        string dadoDano = "1d12";
        TipoDano tipo = TipoDano.Cortante;

        switch (classe)
        {
            case ClassePersonagem.Guerreiro:
            case ClassePersonagem.Paladino:
                nomeArma = "Montante Abissal";
                dadoDano = "2d6";
                tipo = TipoDano.Cortante;
                break;
            case ClassePersonagem.Mago:
            case ClassePersonagem.Feiticeiro:
                nomeArma = "Cajado das Marés de Lodo";
                dadoDano = "1d10";
                tipo = TipoDano.Concussao;
                break;
            case ClassePersonagem.Ladino:
                nomeArma = "Adaga Dente de Gabiru";
                dadoDano = "1d8";
                tipo = TipoDano.Perfurante;
                break;
            case ClassePersonagem.Clerigo:
                nomeArma = "Maça Esmagadora de Carapaças";
                dadoDano = "1d10";
                tipo = TipoDano.Concussao;
                break;
            case ClassePersonagem.Druida:
                nomeArma = "Bordão da Raiz Parasita";
                dadoDano = "1d10";
                tipo = TipoDano.Concussao;
                break;
            case ClassePersonagem.Bardo:
                nomeArma = "Flauta do Eco Sombrio";
                dadoDano = "1d10";
                tipo = TipoDano.Concussao;
                break;
            case ClassePersonagem.Monge:
                nomeArma = "Soqueiras de Quitina";
                dadoDano = "1d10";
                tipo = TipoDano.Concussao;
                break;
            case ClassePersonagem.Ranger:
                nomeArma = "Arco do Caçador de Mangue";
                dadoDano = "1d12";
                tipo = TipoDano.Perfurante;
                break;
        }

        return new ItemBase
        {
            Nome = nomeArma,
            Descricao = "Uma arma lendária esculpida nas ladeiras do Ibura.",
            Tipo = TipoItem.Arma,
            Peso = 4.0m,
            Preco = 500,
            DadoDano = dadoDano,
            TipoDanoArma = tipo,
            AlcanceCurto = 5,
            AlcanceLongo = 5,
            ImagemArquivo = imagemArma
        };
    }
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
