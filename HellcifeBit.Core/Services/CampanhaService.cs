using System.Collections.Generic;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Enums;

namespace DungeonVTT.Core.Services;

public class CampanhaService
{
    public static Campanha CriarCampanhaHellcife()
    {
        var campanha = new Campanha
        {
            Nome = "Hellcife: Mangue Invertido"
        };

        var mapaIpsep = new Mapa
        {
            Nome = "Mapa 1: Caos do Ipsep",
            Descricao = "O bairro do Ipsep foi a primeira vítima do Mangue Invertido. As ruas normais viraram labirintos sob a influência de ondas sonoras e esgoto tóxico."
        };

        // FIX: usar Random.Shared (thread-safe) em vez de new Random()
        var rnd = Random.Shared;

        // Estágio 1: Oficina do Marquinhos
        var estagio1 = new Estagio
        {
            Nome = "Área 1: Oficina do Marquinhos",
            Descricao = "Você encontra Marquinhos Mecânico e Magão tentando sobreviver aos motores e pneus Amaldiçoados.",
            ImagemFundo = "/img/mapas/Mapa_Oficina_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/Borracharia-Monstros.mp4",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Marquinhos Mecânico", Descricao = "Mecânico desesperado.", Dialogo = "Socorro, Magão me ajuda aqui!! Sai daí, Têca!! E cadê Siro pelo amor de Deus???", ImagemArquivo = "img/sprites/NPC/MarquinhosMecanico.png" },
                new Npc { Nome = "Magão", Descricao = "Auxiliar assustado.", Dialogo = "E eu sei lá onde ta Siro, Marquinho.Eu vou fazer uma reza braba aqui pra a gente não morrer!", ImagemArquivo = "img/sprites/NPC/Magao.png" }
            },
            Inimigos = GerarInimigosAleatorios(rnd, new Func<Monstro>[] { CriarPneuAmaldicoado, CriarMotorAmaldicoado })
        };

        // Estágio 2: Praça do Boqueirão
        var estagio2 = new Estagio
        {
            Nome = "Área 2: Praça do Boqueirão",
            Descricao = "A aventura continua nos bairros residenciais do Ipsep. O que antes eram ruas tranquilas, agora são labirintos onde os carros de som transmitem interferências enlouquecedoras Os Laranjinhas tentam manter a ordem mas está tudo confuso.",
            ImagemFundo = "/img/mapas/Mapa_Boqueirao_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/Boqueirao-Monstros.mp4",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Psica", Descricao = "Psica observando a loucura como se nada acontecesse.", Dialogo = "Eita miséria... isso tá pior do que eu pensava. Oh tamanho daquele Gabiru ali!", ImagemArquivo = "img/sprites/NPC/Psica.png" }
            },
            Inimigos = GerarInimigosAleatorios(rnd, new Func<Monstro>[] { CriarGabiruDoCanal, CriarLaranjinha })
        };

        // Estágio 3: Praça da Sudene (Mini-Boss)
        var estagio3 = new Estagio
        {
            Nome = "Área 3: Praça da Sudene",
            Descricao = "A praça está lotada de pessoas fugindo do Caos. Entre a multidão desorientada, uma verdadeira ameaça surge: Pirinho, o Senhor dos Tatos!",
            ImagemFundo = "/img/mapas/Mapa_Sudene_Invertido.png",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Shiro", Descricao = "Um mendigo piadista bem peculiar.", Dialogo = "E ai galerinha!!Dizem que lá no Ibura existe um Oráculo... Mas olha o tamanho desse bicho dos tentáculos saindo do ralo!", ImagemArquivo = "img/sprites/NPC/Shiro.png" }
            },
            Inimigos = new List<Monstro>
            {
                CriarMiniBossPirinho()
            }
        };

        // Estágio 4: Avenida Recife (Chefe)
        var estagio4 = new Estagio
        {
            Nome = "Área 4: Avenida Recife",
            Descricao = "O estágio do Chefe! Da avenida alagada surge uma aberração monstruosa que se fundiu ao mangue.",
            ImagemFundo = "/img/mapas/Mapa_AvenidaRecife_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/AvenidaRecife-Boss.mp4",
            Npcs = new List<Npc>(),
            Inimigos = new List<Monstro>
            {
                CriarMonstroMutanteTentaculoso()
            }
        };

        mapaIpsep.Estagios.Add(estagio1);
        mapaIpsep.Estagios.Add(estagio2);
        mapaIpsep.Estagios.Add(estagio3);
        mapaIpsep.Estagios.Add(estagio4);

        campanha.Mapas.Add(mapaIpsep);

        AdicionarMapaIbura(campanha);
        AdicionarMapaLagoaDoAraca(campanha);
        AdicionarMapaInundacaoAfogados(campanha);
        AdicionarMapaCaisEstelita(campanha);
        AdicionarMapaMuseuNordeste(campanha);

        return campanha;
    }

    private static void AdicionarMapaIbura(Campanha campanha)
    {
        var rnd = Random.Shared;
        var mapaIbura = new Mapa
        {
            Nome = "Mapa 2: As Ladeiras do Pesadelo (Ibura)",
            Descricao = "O Ibura se transformou num pesadelo vertical. A área alagada e as ladeiras escondem os segredos da origem do Mangue Invertido."
        };

        // Estágio 1: Ibura de Baixo (Sesi)
        var estagio1 = new Estagio
        {
            Nome = "Área 1: Ibura de Baixo (Sesi)",
            Descricao = "As antigas instalações do Sesi agora são um enorme pântano de água barrenta e salobra repleta de corrupção cósmica.",
            ImagemFundo = "/img/mapas/Mapa_Sesi_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/Sesi-Monstros.mp4",
            Npcs = new List<Npc>(),
            Inimigos = GerarInimigosAleatorios(rnd, new Func<Monstro>[] { Monstro.CriarMoradorInfectado, Monstro.CriarMuricocaDengueMutante, Monstro.CriarCaramujoAbissal, Monstro.CriarCaranguejoMangueAbissal })
        };

        // Estágio 2.1: Ladeira da Cohab (Fase 1)
        var estagio2_1 = new Estagio
        {
            Nome = "Área 2: Ladeira da Cohab (Fase 1)",
            Descricao = "A subida íngreme da UR-1 coberta por raízes distorcidas. Um mendigo estranho aparece das sombras e avisa que o segredo está no topo, antes de sumir...",
            ImagemFundo = "/img/mapas/Mapa_Ladeira_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/Ibura-Ladeira.mp4",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Mendigo Misterioso", Descricao = "Figura encapuzada e encardida de lama.", Dialogo = "O segredo do Mangue Invertido está lá em cima... subam se tiverem coragem!", ImagemArquivo = "img/sprites/NPC/MendigoMisterioso.png" }
            },
            Inimigos = GerarInimigosAleatorios(rnd, new Func<Monstro>[] { Monstro.CriarGabiruMutanteVoador })
        };

        // Estágio 2.2: Ladeira da Cohab (Fase 2)
        var estagio2_2 = new Estagio
        {
            Nome = "Área 2: Ladeira da Cohab (Fase 2)",
            Descricao = "Metade da ladeira superada, mas as aberrações do vazio estão por toda parte. Shiro aparece clamando por ajuda!",
            ImagemFundo = "/img/mapas/Mapa_Ladeira_Invertido.png",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Shiro", Descricao = "Ele sobreviveu até aqui!", Dialogo = "Socorro! Eu não sei como vim parar aqui, essas feras tão malucas!", ImagemArquivo = "img/sprites/NPC/Shiro.png" }
            },
            Inimigos = GerarInimigosAleatorios(rnd, new Func<Monstro>[] { Monstro.CriarAberracaoDoVazio })
        };

        // Estágio 2.3: Ladeira da Cohab (Fase 3 - Colosso)
        var estagio2_3 = new Estagio
        {
            Nome = "Área 2: Ladeira da Cohab (Fase 3)",
            Descricao = "O Mendigo se revela como o Homem de Preto, invoca o Colosso do Vazio e foge por um portal arcano!",
            ImagemFundo = "/img/mapas/Mapa_Ladeira_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/bit_videogif.mp4",
            Npcs = new List<Npc>(),
            Inimigos = new List<Monstro> { Monstro.CriarColossoDoVazio() }
        };

        // Estágio 3: Casa do Flyer (Checkpoint)
        var estagio3 = new Estagio
        {
            Nome = "Área 3: A Casa do Flyer",
            Descricao = "Um refúgio seguro abençoado com luzes neon e o som do Manguebeat. O grupo pode recuperar as forças aqui e desafiar Seu Aderbal numa partida Mano a Mano de Dominó.",
            ImagemFundo = "/img/mapas/Mapa_CasaFlyer.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome = "Seu Aderbal",
                    TituloOcupacao = "Mestre do Dominó do Ibura & Avô do Flyer",
                    Descricao = "Avô do Flyer, lenda invicta do dominó de praça e guardião do arsenal secreto da família.",
                    Dialogo = "Eita que vocês tão só a carcaça depois de subir essa ladeira! Sentem aí no sofá, aumentem o som do Chico Science e puxem as pedras: se o líder de vocês me ganhar de 6 quedas no dominó Mano a Mano, eu abro meu baú de relíquias!",
                    ImagemArquivo = "img/sprites/NPC/SeuAderbal.png",
                    OpcoesDialogo = new List<OpcaoDialogo>
                    {
                        new OpcaoDialogo
                        {
                            Texto = "🎲 Aceito o desafio! Bora bater um Dominó Mano a Mano (6 Vitórias / Buchuda)!",
                            RespostaNpc = "Aí eu dei valor! Mano a Mano, 7 pedras pra cada e 14 no dorme. Quem fizer 6 quedas primeiro leva a partida e meu estoque de armas, armaduras de nível alto e garrafadas raras! Mexe as pedras!",
                            TipoRecompensa = TipoRecompensaDialogo.IniciarDomino,
                            RecompensaTexto = "Mesa de Dominó aberta! Vença 6 quedas para ganhar equipamentos de Nível Alto e Consumíveis Raros!"
                        },
                        new OpcaoDialogo
                        {
                            Texto = "Como esta casa continua segura no meio do pesadelo do Ibura?",
                            RespostaNpc = "Meu neto Flyer blindou as paredes com fitas K7 de Nação Zumbi e Mundo Livre S/A! A frequência do Manguebeat repele a sintonia podre do Homem de Preto. Mas lá na frente, na Gruta do Mangue e no Topo do Ibura, o bicho tá pegando!",
                            TipoRecompensa = TipoRecompensaDialogo.XP,
                            ValorRecompensa = 50,
                            RecompensaTexto = "+50 XP obtido pelos segredos de Seu Aderbal!"
                        },
                        new OpcaoDialogo
                        {
                            Texto = "Podemos descansar um pouco e tomar um café antes de seguir?",
                            RespostaNpc = "Mas é claro, meus filhos! Tomem esse caldo reforçado e ajeitem as mochilas. Na Casa do Flyer ninguém sai de barriga vazia nem de vida baixa!",
                            TipoRecompensa = TipoRecompensaDialogo.CuraHP,
                            ValorRecompensa = 999,
                            RecompensaTexto = "Descanso na Casa do Flyer: Todos os heróis recuperaram 100% de HP!"
                        }
                    }
                }
            },
            Inimigos = new List<Monstro>() // Checkpoint seguro
        };

        // Estágio 4: Gruta do Mangue (entre o Checkpoint e o Boss)
        // FIX: estágio que faltava — narrativa ia de Área 3 direto para Área 5 (boss)
        var estagio4 = new Estagio
        {
            Nome = "Área 4: Gruta do Mangue",
            Descricao = "Uma caverna formada pelas raízes do mangue invertido. Criaturas das profundezas do Capibaribe corrompido guardam o caminho para o topo. O cheiro de esgoto místico é sufocante.",
            ImagemFundo = "/img/mapas/Mapa_IburadeBaixo_Invertido1.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome = "Carocinha",
                    Descricao = "Uma vendedora de tapioca que conhece todos os segredos da gruta.",
                    Dialogo = "Ei, psiu! Aqui, debaixo da barraca! Aquele homem de preto passou por aqui ontem de madrugada. Ele carregava umas fitas K7 velhas e murmurava palavras estranhas. Cuidado com os Caranguejos lá na frente!",
                    ImagemArquivo = "img/sprites/NPC/Carocinha.png"
                }
            },
            Inimigos = GerarInimigosAleatorios(
                Random.Shared,
                new Func<Monstro>[] { Monstro.CriarCaranguejoInvertido, Monstro.CriarGabiruAlado })
        };

        // Estágio 5 (Boss): Area do Boss (Homem de Preto)
        var estagio5 = new Estagio
        {
            Nome = "Área 5: O Topo do Ibura",
            Descricao = "O Homem de Preto flutua no ponto mais alto, envolto em um escudo arcano. O embate final do mapa começa!",
            ImagemFundo = "/img/mapas/Mapa_TopoIbura.png",
            VideoCutscene = "img/mapas/Cenas/MarcoZero-Invertido-Spawn.mp4",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Mago Rossi", Descricao = "Sábio arcano.", Dialogo = "Aquele era apenas um peão de Vampiro Valança. O epicentro é o Museu de Arte do Nordeste. Encontrem as fitas K7!", ImagemArquivo = "img/sprites/NPC/MagoRossi.png" }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarHomemDePreto(),
                Monstro.CriarEcoDeLama(),
                Monstro.CriarRaizParasita()
            }
        };

        mapaIbura.Estagios.Add(estagio1);
        mapaIbura.Estagios.Add(estagio2_1);
        mapaIbura.Estagios.Add(estagio2_2);
        mapaIbura.Estagios.Add(estagio2_3);
        mapaIbura.Estagios.Add(estagio3);
        mapaIbura.Estagios.Add(estagio4); // FIX: estágio 4 adicionado
        mapaIbura.Estagios.Add(estagio5);

        campanha.Mapas.Add(mapaIbura);
    }

    private static List<Monstro> GerarInimigosAleatorios(Random rnd, Func<Monstro>[] poolInimigos)
    {
        int qtd = rnd.Next(2, 5); // FIX: aumentado para 2-4 inimigos (antes era 1-2, muito fácil)
        var inimigos = new List<Monstro>();
        for (int i = 0; i < qtd; i++)
        {
            inimigos.Add(poolInimigos[rnd.Next(poolInimigos.Length)]());
        }
        return inimigos;
    }

    // ── Mapa 3: Lagoa do Araçá - A Floresta Sombria ─────────────────────────

    /// <summary>
    /// Mapa 3: Lagoa do Araçá - A Floresta Sombria.
    /// Baseado integralmente no documento "Expansão de Lore_ Mapa Lagoa do Araçá.odt".
    /// A lagoa foi corrompida por lodo cósmico e névoa alucinógena ciano/roxo.
    /// Contém o labirinto vivo, o resgate de Lyra, o Oásis dos Druidas e o Coração de Lodo.
    /// </summary>
    private static void AdicionarMapaLagoaDoAraca(Campanha campanha)
    {
        var rnd = Random.Shared;

        var mapaAraca = new Mapa
        {
            Nome      = "Mapa 3: Lagoa do Araçá - A Floresta Sombria",
            Descricao = "O que antes era um refúgio natural da Zona Sul foi tragado pelo delírio cósmico. " +
                        "As águas da Lagoa do Araçá borbulham com lodo alienígena e exalam uma névoa espessa e alucinógena em tons de ciano e roxo. " +
                        "As raízes dos manguezais se ergueram formando uma floresta labiríntica opressiva cujas árvores pulsam como veias doentes. " +
                        "Uma rede neural fúngica conecta a Lagoa ao Marco Zero - e no seu coração, o pesadelo aguarda."
        };

        // Estágio 1: O Labirinto da Névoa Alucinógena
        var estAraca1 = new Estagio
        {
            Nome        = "Área 1: O Labirinto da Névoa Alucinógena",
            Descricao   = "A névoa tóxica ciano e roxa obscurece o caminho e confunde a percepção da party. " +
                          "As árvores de mangue parecem se mover quando ninguém está olhando e sussurros desorientadores ecoam entre as raízes.",
            ImagemFundo = "/img/mapas/Mapa_LagoaAraca_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/mp_.mp4",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Pescador Assombrado",
                    Descricao     = "Um antigo frequentador da lagoa, agora vendo vultos e temendo a névoa.",
                    Dialogo       = "Não olhem para as luzes roxas no meio dos arbustos! A névoa sussurra seu nome e quando você percebe... seus pés já viraram raízes!",
                    ImagemArquivo = "img/sprites/NPC/PescadorAssombrado.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarEspiritoDaFloresta(),
                Monstro.CriarEcoAlucinogeno(),
                Monstro.CriarRatoDoCanal()
            }
        };

        // Estágio 2: A Encruzilhada - O Resgate da Elfa Lyra
        var estAraca2 = new Estagio
        {
            Nome        = "Área 2: A Encruzilhada - O Resgate de Lyra",
            Descricao   = "Após navegar pelas curvas do labirinto vivo, a névoa se dissipa por um breve instante. " +
                          "Lyra, uma Elfa da Floresta com vestes de folhas luminescentes, está cercada por saqueadores corrompidos pela lama!",
            ImagemFundo = "/img/mapas/Mapa_LagoaAraca_Invertido.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Lyra, Elfa da Floresta",
                    Descricao     = "Guerreira e batedora com pinturas tribais fosforescentes.",
                    Dialogo       = "Pelos espíritos das marés, ajudem-me! Derrotem esses saqueadores e eu guiarei vocês até o nosso refúgio secreto: o Oásis dos Druidas!",
                    ImagemArquivo = "img/sprites/NPC/LyraElfa.png",
                    AjudaDisponivel = true
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarGoblinSaqueador(),
                Monstro.CriarOrcGuerreiro(),
                Monstro.CriarGoblin()
            }
        };

        // Estágio 3: O Oásis dos Druidas (Ponto Seguro)
        var estAraca3 = new Estagio
        {
            Nome        = "Área 3: O Oásis dos Druidas (Ponto Seguro)",
            Descricao   = "Um santuário livre do nevoeiro tóxico, iluminado por reflexos vibrantes de verde-esmeralda e azul-cristalino. " +
                          "Aqui os heróis podem descansar, purificar suas mentes e receber os ensinamentos dos mestres do mangue.",
            ImagemFundo = "/img/mapas/Mapa_LagoaAraca_Oasis.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Pajé Ubiratã",
                    Descricao     = "Shaman ancestral e líder do oásis, coberto de pinturas luminescentes.",
                    Dialogo       = "O Mangue Invertido não é um lugar: é uma infecção dimensional! As raízes são as veias negras invocadas por Vampiro Valança. Recebam a Bênção do Araçá e protejam suas almas contra o delírio psíquico!",
                    ImagemArquivo = "img/sprites/NPC/PajeUbirata.png",
                    AjudaDisponivel = true
                },
                new Npc
                {
                    Nome          = "Sheyla, a Dríade da Água",
                    Descricao     = "Espírito elemental límpido que resiste à poluição do lodo.",
                    Dialogo       = "As raízes formam uma rede neural que conecta toda a cidade ao Marco Zero. Para secar essa podridão, vocês devem ir ao centro do labirinto e destruir o 'Coração de Lodo'. Só então o caminho para Afogados se abrirá!",
                    ImagemArquivo = "img/sprites/NPC/SheylaDriade.png"
                },
                new Npc
                {
                    Nome          = "Irmão Folha-Seca",
                    Descricao     = "Druida curandeiro cego que prepara bálsamos com ervas raras.",
                    Dialogo       = "Bebam do elixir de purificação e descansem. A floresta além deste oásis abriga feras que não conhecem o medo.",
                    ImagemArquivo = "img/sprites/NPC/IrmaoFolhaSeca.png",
                    AjudaDisponivel = true
                },
                new Npc
                {
                    Nome          = "Lyra, Elfa da Floresta",
                    Descricao     = "Resgatada das garras dos saqueadores, vigia o santuário e auxilia o grupo.",
                    Dialogo       = "Vocês nos salvaram! Descansem no Oásis, heróis. Quando estiverem prontos, o Guia Fluvial os levará até o coração das trevas.",
                    ImagemArquivo = "img/sprites/NPC/LyraElfa.png",
                    AjudaDisponivel = true
                }
            },
            Inimigos = new List<Monstro>() // Checkpoint Seguro de Descanso
        };

        // Estágio 4: As Profundezas da Floresta de Mangue
        var estAraca4 = new Estagio
        {
            Nome        = "Área 4: As Profundezas da Floresta de Mangue",
            Descricao   = "As copas colossais das árvores mutantes cobrem completamente o céu. " +
                          "A terra estremece com os passos pesados de autômatos de pedra e sapos gigantescos que espreitam nos charcos venenosos.",
            ImagemFundo = "/img/mapas/Mapa_LagoaAraca_Invertido.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Guia Fluvial do Araçá",
                    Descricao     = "Um druida com capa de junco que indica a direção das pulsações arcanas.",
                    Dialogo       = "O chão está quente e o ar tem gosto de ferrugem... O Coração de Lodo está logo à frente. Cuidado com a língua ácida do Sapo-Boi!",
                    ImagemArquivo = "img/sprites/NPC/GuiaFluvialAraca.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarSapoBoiCosmico(),
                Monstro.CriarGolemDePedra(),
                Monstro.CriarCaranguejoAbissal()
            }
        };

        // Estágio 5: O Coração de Lodo (Chefe da Floresta)
        var estAraca5 = new Estagio
        {
            Nome          = "Área 5: O Coração de Lodo - O Núcleo do Delírio",
            Descricao     = "No centro da Lagoa, uma massa monumental de raízes negras e lama fluorescente pulsa como um coração enfermo. " +
                            "O Guardião do Coração de Lodo emerge da crosta salobra para defender a semente da infecção dimensional!",
            ImagemFundo   = "/img/mapas/Mapa_LagoaAraca_Coracao.png",
            VideoCutscene = "img/mapas/Cenas/AvenidaRecife-Boss.mp4",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Lyra, Elfa da Floresta",
                    Descricao     = "Lyra chega para assistir o grupo no momento decisivo.",
                    Dialogo       = "Destruam o núcleo! Quando o coração de lodo parar de bater, a névoa alucinógena cairá e poderemos avançar rumo à inundação em Afogados!",
                    ImagemArquivo = "img/sprites/NPC/LyraElfa.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarGuardiaoCoracaoDeLodo(),
                Monstro.CriarCavaleiroAmaldicoado(),
                Monstro.CriarEcoAlucinogeno()
            }
        };

        mapaAraca.Estagios.Add(estAraca1);
        mapaAraca.Estagios.Add(estAraca2);
        mapaAraca.Estagios.Add(estAraca3);
        mapaAraca.Estagios.Add(estAraca4);
        mapaAraca.Estagios.Add(estAraca5);

        campanha.Mapas.Add(mapaAraca);
    }

    // ── Mapa 4: Inundação em Afogados ─────────────────────────────────────────

    /// <summary>
    /// Mapa 4: Inundação em Afogados.
    /// Conforme as diretrizes profetizadas pelo Mago Rossi no final do Ibura:
    /// O grupo deve adentrar a enchente colossal da bacia de Afogados para resgatar
    /// a Fita K7 Secreta do Galo da Madrugada e evitar que o Galo Invertido desperte.
    /// </summary>
    private static void AdicionarMapaInundacaoAfogados(Campanha campanha)
    {
        var rnd = Random.Shared;

        var mapaAfogados = new Mapa
        {
            Nome      = "Mapa 4: Inundação em Afogados",
            Descricao = "O toró abissal anunciado pelo Mago Rossi desabou sobre o bairro de Afogados. " +
                        "As águas turvas do Rio Tejipió transbordaram, cobrindo os trilhos do metrô, o mercado e as pontes com uma torrente de esgoto cósmico. " +
                        "Navegando entre vagões submersos e bancas alagadas, os aventureiros devem recuperar a Fita K7 Secreta do Galo da Madrugada " +
                        "antes que Vampiro Valança conclua o ritual definitivo de inversão."
        };

        // Estágio 1: A Estação de Metrô Submersa (Linha Centro)
        var estAfogados1 = new Estagio
        {
            Nome        = "Área 1: A Estação de Metrô Submersa",
            Descricao   = "A Linha Centro do Metrô virou um canal subterrâneo de lama e detritos. " +
                          "Vagões enferrujados descarrilaram e passageiros infectados vagam pelos trilhos com água pela cintura.",
            ImagemFundo = "/img/mapas/Mapa_Afogados_MetroSubmerso.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Seu Vavá do Bilhete",
                    Descricao     = "Antigo operador da estação, segurando um rádio de pilha que emite estática e frevos antigos.",
                    Dialogo       = "Cuidado com os trilhos, pessoal! A água tá no peito e tem coisa com dente de serra nadando entre os dormentes. O Mago Rossi me avisou que vocês vinham atrás da Fita K7!",
                    ImagemArquivo = "img/sprites/NPC/SeuVavaBilhete.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarMoradorInfectado(),
                Monstro.CriarRatoDoCanal(),
                Monstro.CriarGabiruAlado()
            }
        };

        // Estágio 2: O Mercado Público de Afogados (Bancas Alagadas)
        var estAfogados2 = new Estagio
        {
            Nome        = "Área 2: O Mercado Público de Afogados",
            Descricao   = "As históricas bancas de vísceras, ervas e peixes estão debaixo d'água. " +
                          "Peixeiros mutantes brandem facões enferrujados e crustáceos vorazes emboscam quem tenta atravessar os corredores inundados.",
            ImagemFundo = "/img/mapas/Mapa_Afogados_Mercado_Invertido.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Dona Mocinha das Ervas",
                    TituloOcupacao = "Rezadeira e Erveira de Afogados",
                    Descricao     = "Famosa raizeira de Afogados, abrigada no topo de um balcão de madeira.",
                    Dialogo       = "Levem esse banho de descarrego e arruda, meus filhos! Esse cheiro de peixe podre não é deste mundo: o rio Tejipió virou a própria boca da escuridão!",
                    ImagemArquivo = "img/sprites/NPC/DonaMocinhaErvas.png",
                    AjudaDisponivel = true,
                    OpcoesDialogo = new List<OpcaoDialogo>
                    {
                        new OpcaoDialogo
                        {
                            Texto = "Dona Mocinha, que força maligna tomou conta da feira de Afogados?",
                            RespostaNpc = "O Mangue Invertido brotou dos esgotos quando a maré de Valança subiu! As raízes dos manguezais viraram tentáculos e os peixes agora têm dentes humanos. Tenham fé no meu São Salvador!",
                            TipoRecompensa = TipoRecompensaDialogo.Nenhuma
                        },
                        new OpcaoDialogo
                        {
                            Texto = "A senhora tem algo para purificar nosso corpo dessa podridão?",
                            RespostaNpc = "Tomem este Banho de Descarrego preparado com guiné colhida antes da meia-noite e arruda fresca! Vão com a bênção do povo d'água!",
                            TipoRecompensa = TipoRecompensaDialogo.Item,
                            ItemRecompensaNome = "Banho de Descarrego da Dona Mocinha",
                            RecompensaTexto = "Recebeu: Banho de Descarrego da Dona Mocinha (+30 HP e afasta corrupção)!"
                        },
                        new OpcaoDialogo
                        {
                            Texto = "Como enfrentar o terror aquático na ponte?",
                            RespostaNpc = "O bicho tem couro de cascudo, mas o bucho é mole! Foco nos olhos fluorescentes quando ele emergir do rio!",
                            TipoRecompensa = TipoRecompensaDialogo.XP,
                            ValorRecompensa = 45,
                            RecompensaTexto = "+45 XP por instrução mística e tática de combate!"
                        }
                    }
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarPeixeiroMutante(),
                Monstro.CriarCaranguejoInvertido(),
                Monstro.CriarNoiaDoXie()
            }
        };

        // Estágio 3: A Ponte de Ferro sobre o Rio Tejipió (Mini-Boss)
        var estAfogados3 = new Estagio
        {
            Nome          = "Área 3: A Ponte de Ferro do Rio Tejipió",
            Descricao     = "A antiga estrutura de ferro geme sob a pressão da cheia violenta. " +
                            "Das profundezas do rio barrento surge o Leviatã do Tejipió - uma serpente mutante colossal com dentes pontiagudos de arraia!",
            ImagemFundo   = "/img/mapas/Mapa_Afogados_PonteTejipio.png",
            VideoCutscene = "img/mapas/Cenas/f_b_c_d_e_f_e_c_bmp_.mp4",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Mestre Zezinho Barqueiro",
                    TituloOcupacao = "Pescador Veterano do Rio Tejipió",
                    Descricao     = "Pescador veterano guiando uma canoa de alumínio contra a correnteza.",
                    Dialogo       = "Essa serpente afundou três barcas hoje cedo! Se vocês não derrubarem o bicho agora, a ponte cai e Afogados é varrida do mapa!",
                    ImagemArquivo = "img/sprites/NPC/MestreZezinhoBarqueiro.png",
                    AjudaDisponivel = true,
                    OpcoesDialogo = new List<OpcaoDialogo>
                    {
                        new OpcaoDialogo
                        {
                            Texto = "Mestre Zezinho, o que é esse Leviatã no rio?",
                            RespostaNpc = "É uma enguia colossal do Mangue Invertido! Tem ferrão de arraia na cauda e solta um choque que ferve a água barrenta!",
                            TipoRecompensa = TipoRecompensaDialogo.Nenhuma
                        },
                        new OpcaoDialogo
                        {
                            Texto = "O senhor tem algum alimento de pesca para revigorar o grupo?",
                            RespostaNpc = "Comam desse pirão de sururu fresquinho com farinha de mandioca! Vai dar a sustança que vocês precisam pra quebrar esse monstro!",
                            TipoRecompensa = TipoRecompensaDialogo.CuraHP,
                            ValorRecompensa = 35,
                            RecompensaTexto = "O grupo saboreou o pirão de sururu e recuperou 35 HP!"
                        },
                        new OpcaoDialogo
                        {
                            Texto = "Como manobrar na ponte sem ser arrastado pela cheia?",
                            RespostaNpc = "Mantenham o centro de gravidade baixo e fiquem longe das grades enferrujadas! Usem o ritmo das ondas!",
                            TipoRecompensa = TipoRecompensaDialogo.XP,
                            ValorRecompensa = 40,
                            RecompensaTexto = "+40 XP por conhecimento hidrográfico do Tejipió!"
                        }
                    }
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarLeviataDoTejipio(),
                Monstro.CriarCaramujoAbissal()
            }
        };

        // Estágio 4: O Terreiro da Estação Velha (Checkpoint Seguro)
        var estAfogados4 = new Estagio
        {
            Nome        = "Área 4: O Terreiro da Estação Velha",
            Descricao   = "Uma elevação de terra firme preservada pelas tochas de azeite de dendê e o som firme dos atabaques. " +
                          "A água escura não consegue invadir este solo sagrado de acolhimento e refazimento.",
            ImagemFundo = "/img/mapas/Mapa_Afogados_Terreiro.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Pai Tobias de Xangô",
                    TituloOcupacao = "Babalorixá do Terreiro Ilê de Xangô",
                    Descricao     = "Sacerdote com guias coloridas que empunha o machado de justiça contra a corrupção do mangue.",
                    Dialogo       = "Kaô Kabecilê! A justiça e o fogo sagrado não permitirão que o lodo apague a nossa esperança. Bebam desta água benta e preparem seus corações: as comportas guardam o segredo do Galo da Madrugada!",
                    ImagemArquivo = "img/sprites/NPC/PaiTobiasXango.png",
                    AjudaDisponivel = true,
                    OpcoesDialogo = new List<OpcaoDialogo>
                    {
                        new OpcaoDialogo
                        {
                            Texto = "Pai Tobias, o que o oráculo revelou sobre o Hidro-Colosso?",
                            RespostaNpc = "O Colosso é sustentado pelo ritmo invertido de Valança! O tambor dele bate ao contrário. Se vocês sincronizarem o ataque com a batida do frevo sagrado, a armadura biomecânica dele racha!",
                            TipoRecompensa = TipoRecompensaDialogo.XP,
                            ValorRecompensa = 50,
                            RecompensaTexto = "+50 XP por revelação sagrada dos orixás!"
                        },
                        new OpcaoDialogo
                        {
                            Texto = "Pedimos o axé e a proteção de Xangô para a batalha decisiva!",
                            RespostaNpc = "Recebam esta Água Benta de Xangô do Terreiro! Ela queima o lodo das trevas e protege contra ataques necróticos!",
                            TipoRecompensa = TipoRecompensaDialogo.Item,
                            ItemRecompensaNome = "Água Benta de Xangô do Terreiro",
                            RecompensaTexto = "Recebeu: Água Benta de Xangô do Terreiro (+40 HP e bênção sagrada)!"
                        },
                        new OpcaoDialogo
                        {
                            Texto = "Como suportar a aura de medo das sombras de Hellcife?",
                            RespostaNpc = "O medo só existe onde a chama vacila. Levantem a cabeça: o povo do Recife não se curva diante de abismo nenhum!",
                            TipoRecompensa = TipoRecompensaDialogo.CuraHP,
                            ValorRecompensa = 35,
                            RecompensaTexto = "O grupo sentiu o calor do axé e recuperou 35 HP!"
                        }
                    }
                },
                new Npc
                {
                    Nome          = "DJ Tubarão",
                    TituloOcupacao = "Radialista Clandestino do Pina",
                    Descricao     = "Produtor musical que conseguiu interceptar a fita magnética com um walkman reforçado.",
                    Dialogo       = "Eu sintonizei a frequência! A Fita K7 que o Mago Rossi precisa tá trancada na casa de máquinas das comportas. Ela emite o ritmo que comanda as comportas!",
                    ImagemArquivo = "img/sprites/NPC/DJTubarao.png",
                    AjudaDisponivel = true,
                    OpcoesDialogo = new List<OpcaoDialogo>
                    {
                        new OpcaoDialogo
                        {
                            Texto = "DJ Tubarão, qual é a frequência dessa transmissão pirata?",
                            RespostaNpc = "Tá em 104.7 MHz da fita invertida! É um sinal que vem direto do Marco Zero, controlado pelo Vampiro Valança para hipnotizar as criaturas do canal!",
                            TipoRecompensa = TipoRecompensaDialogo.Nenhuma
                        },
                        new OpcaoDialogo
                        {
                            Texto = "Você tem suprimentos de áudio para nos ajudar contra os ruídos ensurdecedores?",
                            RespostaNpc = "Toma essas pilhas alcalinas novinhas e esse fone acolchoado! Vai ajudar a não ficar tonto com os graves mecânicos!",
                            TipoRecompensa = TipoRecompensaDialogo.CuraHP,
                            ValorRecompensa = 30,
                            RecompensaTexto = "O grupo descansou com o som do rádio e recuperou 30 HP!"
                        },
                        new OpcaoDialogo
                        {
                            Texto = "Como quebramos a sintonia da máquina do Hidro-Colosso?",
                            RespostaNpc = "O ponto fraco é o cabeçote magnético no peito do colosso! Quando as luzes piscarem em vermelho, ataquem com tudo!",
                            TipoRecompensa = TipoRecompensaDialogo.XP,
                            ValorRecompensa = 45,
                            RecompensaTexto = "+45 XP por instrução de áudio e engenharia acústica!"
                        }
                    }
                }
            },
            Inimigos = new List<Monstro>() // Checkpoint Seguro
        };

        // Estágio 5: As Comportas Abissais da Bacia do Tejipió (Grande Chefe)
        var estAfogados5 = new Estagio
        {
            Nome          = "Área 5: As Comportas Abissais da Bacia do Tejipió",
            Descricao     = "No paredão de concreto onde as águas da cheia encontram o vórtice do Mangue Invertido, " +
                            "o Hidro-Colosso de Afogados ruge com a força de cem marés. " +
                            "A Fita K7 Secreta do Galo da Madrugada pulsa no seu núcleo biomecânico!",
            ImagemFundo   = "/img/mapas/Mapa_Afogados_Comportas.png",
            VideoCutscene = "img/mapas/Cenas/Anime_essa_imagem_mantendo_o.mp4",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Mago Rossi (Projeção Espectral)",
                    Descricao     = "O mago manifesta-se através de estática e centelhas azuis.",
                    Dialogo       = "Vocês chegaram ao ápice da enchente! Destruam o Hidro-Colosso e peguem a Fita K7! É com essa melodia que impediremos o despertar do Galo Invertido no Marco Zero!",
                    ImagemArquivo = "img/sprites/NPC/MagoRossiEspectral.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarHidroColossoTejipio(),
                Monstro.CriarPeixeiroMutante(),
                Monstro.CriarRaizParasita()
            }
        };

        mapaAfogados.Estagios.Add(estAfogados1);
        mapaAfogados.Estagios.Add(estAfogados2);
        mapaAfogados.Estagios.Add(estAfogados3);
        mapaAfogados.Estagios.Add(estAfogados4);
        mapaAfogados.Estagios.Add(estAfogados5);

        campanha.Mapas.Add(mapaAfogados);
    }

    // ── Mapa 5: Cais José Estelita - A Frequência Eletromagnética do Mangue ───

    /// <summary>
    /// Mapa 5: Cais José Estelita - A Frequência Eletromagnética do Mangue.
    /// Mistura Cyberpunk Manguebeat com Stranger Things nos armazéns e ferrovias do porto.
    /// Os heróis enfrentam interferência de rádio, guindastes elétricos e Vampiro Valança.
    /// </summary>
    private static void AdicionarMapaCaisEstelita(Campanha campanha)
    {
        var mapaCais = new Mapa
        {
            Nome      = "Mapa 5: Cais José Estelita - A Frequência do Mangue",
            Descricao = "O antigo porto ferroviário da Bacia do Pina foi tomado pela faceta mais industrial do Mangue Invertido. " +
                        "Cabos de alta tensão estalam névoa ciano e roxa sobre os trilhos abandonados da RFFSA e os guindastes enferrujados se movem sozinhos. " +
                        "Vampiro Valança montou sua torre transmissora de rádio pirata no telhado do Armazém Principal, transmitindo o frevo da destruição."
        };

        // Estágio 1: Portão do Cais
        var estCais1 = new Estagio
        {
            Nome        = "Área 1: Portão da Ferrovia Portuária",
            Descricao   = "O imponente portão de ferro da antiga Rede Ferroviária está retorcido por lodo cristalizado. " +
                          "Lâmpadas de vapor de sódio piscam em código Morse enquanto vigias zumbificados patrulham os trilhos.",
            ImagemFundo = "/img/mapas/Mapa_CaisEstelita.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Biu do Portão",
                    Descricao     = "Ex-vigia noturno da RFFSA usando fones de ouvido gigantes com fita isolante para abafar a estática cósmica.",
                    Dialogo       = "Psiu! Abaixem a cabeça! O homem de capa preta tá na cabine do guindaste olhando tudo. Toda vez que aquela fita roda no gravador gigante, os trilhos tremem sozinhos... Peguem esse pé-de-cabra e forcem a tranca lateral!",
                    ImagemArquivo = "img/sprites/NPC/BiuPortao.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarVigiaRffsa(),
                Monstro.CriarGabiruFibraOptica(),
                Monstro.CriarLaranjinha()
            }
        };

        // Estágio 2: Labirinto dos Containers
        var estCais2 = new Estagio
        {
            Nome        = "Área 2: Labirinto dos Containers",
            Descricao   = "Containers marítimos empilhados em alturas impossíveis formam um labirinto opressivo de metal enferrujado. " +
                          "Um caranguejo titânico blindado com chapas de navio rasteja pelo topo das pilhas.",
            ImagemFundo = "/img/mapas/Mapa_CaisEstelita_Containers.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "DJ Zé Corisco",
                    Descricao     = "DJ recifense com jaqueta jeans e óculos neon, barricado com sua mesa de som em um container vermelho.",
                    Dialogo       = "Entrem rápido antes que aquela pata de siri amasse essa lata! Valança montou o transmissor mestre no Armazém 10! Se vocês me derem cobertura, eu ligo as caixas e solto um contra-baixo que estoura a blindagem do bicho!",
                    ImagemArquivo = "img/sprites/NPC/DJZeCorisco.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarCaranguejoBlindadoContainers(),
                Monstro.CriarNoiaDoXie(),
                Monstro.CriarMoradorInfectado()
            }
        };

        // Estágio 3: Praça dos Guindastes (Mini-Boss)
        var estCais3 = new Estagio
        {
            Nome          = "Área 3: Praça dos Guindastes Elétricos",
            Descricao     = "Três guindastes monumentais tiveram seus motores fundidos a massas orgânicas de lodo. " +
                            "O Supervisor Soares, agora transformado em um autômato de alta voltagem, comanda os ganchos esmagadores!",
            ImagemFundo   = "/img/mapas/Mapa_Sudene_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/mp_.mp4",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Engenheiro Parêa",
                    Descricao     = "Engenheiro elétrico ferido amarrado próximo a um transformador.",
                    Dialogo       = "O sistema sofreu uma possessão simbiótica! Soares virou um transformador vivo! Destruam os condutores de alta tensão antes que os ganchos moam vocês!",
                    ImagemArquivo = "img/sprites/NPC/EngenheiroParea.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarSupervisorSoares(),
                Monstro.CriarMotorAmaldicoado()
            }
        };

        // Estágio 4: Museu do Trem Abandonado (Checkpoint Seguro)
        var estCais4 = new Estagio
        {
            Nome        = "Área 4: Museu do Trem Abandonado",
            Descricao   = "Um velho vagão-restaurante de madeira da década de 40 transformado em santuário acolhedor. " +
                          "Candeeiros a querosene e o cheiro reconfortante de café passado e caldo de cana neutralizam o cheiro de ferrugem.",
            ImagemFundo = "/img/mapas/Mapa_Sudene_Dia.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Mestra Glorinha",
                    Descricao     = "Historiadora do porto que guarda os segredos das ferrovias e das fitas magnéticas.",
                    Dialogo       = "Vampiro Valança se alimenta da repetição - como uma fita K7 presa num rebobinador infinito. No telhado do armazém, rompam as torres de caixas acústicas antes de atacar a forma dele!",
                    ImagemArquivo = "img/sprites/NPC/MestraGlorinha.png"
                },
                new Npc
                {
                    Nome          = "Seu Zequinha",
                    Descricao     = "Vendedor veterano com seu moedor manual de cana de açúcar.",
                    Dialogo       = "Caldo de cana fresquinho com limão galego, heróis! Benzido com três gotas de cachaça pura e reza de São Jorge. Bebam para restaurar suas forças!",
                    ImagemArquivo = "img/sprites/NPC/SeuZequinhaCaldoCana.png"
                }
            },
            Inimigos = new List<Monstro>() // Checkpoint Seguro
        };

        // Estágio 5: Telhado do Armazém Principal (Grande Boss)
        var estCais5 = new Estagio
        {
            Nome          = "Área 5: Telhado do Armazém - O Concerto da Meia-Noite",
            Descricao     = "Uma muralha sônica de 15 metros com amplificadores valvulados e caixas de trio elétrico. " +
                            "Vampiro Valança flutua sob auroras púrpuras entoando a canção do apocalipse!",
            ImagemFundo   = "/img/mapas/Mapa_CaisEstelita.png",
            VideoCutscene = "img/mapas/Cenas/bit_videogif.mp4",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Vampiro Valança",
                    Descricao     = "O elegante antagonista em paletó roxo de seda e óculos de aviador, microfone com fio de serpente.",
                    Dialogo       = "Recife... minha linda Hellcife! Ouçam esse compasso! Vocês nadaram na lama e acharam que podiam me silenciar? Quem não souber o refrão dessa fita, vai dançar até virar pó de mangue!",
                    ImagemArquivo = "img/sprites/NPC/VampiroValancaNpc.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarVampiroValancaTransmissor(),
                Monstro.CriarEcoDeLama(),
                Monstro.CriarMutanteTentaculoso()
            }
        };

        mapaCais.Estagios.Add(estCais1);
        mapaCais.Estagios.Add(estCais2);
        mapaCais.Estagios.Add(estCais3);
        mapaCais.Estagios.Add(estCais4);
        mapaCais.Estagios.Add(estCais5);

        campanha.Mapas.Add(mapaCais);
    }

    // ── Mapa 6: Museu de Arte do Nordeste - O Epicentro das Fitas K7 ──────────

    /// <summary>
    /// Mapa 6: Museu de Arte do Nordeste - O Epicentro das Fitas K7.
    /// O ápice do horror cósmico lovecraftiano fundido à cultura e ao folclore popular de Pernambuco.
    /// Contém esculturas de barro possuídas, passistas espectrais, a Quimera de Nanquim e o Caranguejo Cósmico Primordial.
    /// </summary>
    private static void AdicionarMapaMuseuNordeste(Campanha campanha)
    {
        var mapaMuseu = new Mapa
        {
            Nome      = "Mapa 6: Museu de Arte do Nordeste - O Epicentro das Fitas K7",
            Descricao = "O imponente casarão neoclássico do Museu foi dobrado no espaço pela fenda dimensional. " +
                        "As esculturas de barro, carrancas e xilogravuras de cordel ganharam vida monstruosa sob o comando do Toca-Fitas do Juízo. " +
                        "Aqui repousa a lendária Fita Master de Cromo Cósmico - a chave definitiva para abrir o portal do Marco Zero."
        };

        // Estágio 1: Passarela das Esculturas de Barro
        var estMuseu1 = new Estagio
        {
            Nome        = "Área 1: Passarela das Esculturas de Barro",
            Descricao   = "As escadarias de mármore estão tomadas por dezenas de estátuas de cerâmica com olhos de breu brilhante. " +
                          "Bacamarteiros e tocadores de pífano de barro disparam estilhaços afiados contra quem ousa se aproximar.",
            ImagemFundo = "/img/mapas/Mapa_MuseuNordeste.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Mestre Vitalino Fantasma",
                    Descricao     = "O venerável mestre do barro manifesta-se em aura translúcida com suas espátulas de madeira.",
                    Dialogo       = "Meus olhos de barro choram ao ver o que fizeram com minha gente de argila... Quebrem o barro encantado! Eles não são meus filhos, são cascas vazias moldadas pelo pesadelo!",
                    ImagemArquivo = "img/sprites/NPC/MestreVitalinoFantasma.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarBacamarteiroBarro(),
                Monstro.CriarTrioForroSombras(),
                Monstro.CriarPneuAmaldicoado()
            }
        };

        // Estágio 2: Galeria do Frevo Invertido
        var estMuseu2 = new Estagio
        {
            Nome        = "Área 2: Galeria do Frevo Invertido",
            Descricao   = "O salão nobre de assoalho encerado reverbera metais tocando um frevo acelerado e invertido. " +
                          "Passistas espectrais com sombrinhas de aço pontiagudas executam saltos mortais acrobáticos no ar.",
            ImagemFundo = "/img/mapas/Mapa_MuseuNordeste_Frevo.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Capiba das Trevas",
                    Descricao     = "A sombra do grande compositor pernambucano tocando um piano de cauda que verte lodo negro.",
                    Dialogo       = "No frevo invertido, a ponta do pé finca na terra e a alma desce pro abismo! Vocês querem a chave da Galeria dos Cordéis? Provem que o ritmo dos seus corações é mais forte que a minha marcha fúnebre!",
                    ImagemArquivo = "img/sprites/NPC/CapibaTrevas.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarPassistaFrevoEspectral(),
                Monstro.CriarCaranguejoAbissal(),
                Monstro.CriarGabiruAlado()
            }
        };

        // Estágio 3: Cofre das Gravuras Arcanas (Mini-Boss)
        var estMuseu3 = new Estagio
        {
            Nome          = "Área 3: Cofre das Gravuras Arcanas",
            Descricao     = "A biblioteca de cordéis centenários ganhou vida. As ilustrações entalhadas em xilogravura se descolaram do papel, " +
                            "unindo-se para formar a lendária Quimera de Nanquim e Cordel!",
            ImagemFundo   = "/img/mapas/Mapa_Sudene_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/f_b_c_d_e_f_e_c_bmp_.mp4",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Folheteiro Arcano",
                    Descricao     = "Poeta de cordel entalhando versos proféticos em sua matriz de madeira.",
                    Dialogo       = "A fera de nanquim e fel desceu da parede escura! Se vocês cortarem a linha da rima, a besta se desfaz em tinta manchada!",
                    ImagemArquivo = "img/sprites/NPC/FolheteiroArcano.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarQuimeraNanquimCordel(),
                Monstro.CriarRaizParasita()
            }
        };

        // Estágio 4: O Jardim Secreto da Rainha Dona Santa (Checkpoint Seguro)
        var estMuseu4 = new Estagio
        {
            Nome        = "Área 4: O Jardim Secreto de Dona Santa",
            Descricao   = "O claustro a céu aberto está protegido por um manto cintilante de fitas coloridas e estandartes dourados. " +
                          "O baque sagrado dos tambores alfaias do Maracatu Nação Elefante neutraliza completamente o nevoeiro do museu.",
            ImagemFundo = "/img/mapas/Mapa_Sudene_Dia.png",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Rainha Dona Santa",
                    Descricao     = "A matriarca espiritual do Maracatu Elefante em manto bordado e coroa sagrada.",
                    Dialogo       = "Entrem, meus guerreiros. Sob a bênção do Baque Virado, nenhuma sombra de Valança tocará seus corpos. No terraço está a Primeira Lama do mundo: o Caranguejo Cósmico Primordial. Bebam da água benta e ergam os estandartes!",
                    ImagemArquivo = "img/sprites/NPC/RainhaDonaSanta.png"
                },
                new Npc
                {
                    Nome          = "Mestre Caboclo de Lança",
                    Descricao     = "Guerreiro com gola de espelhos e lança untada de azeite de dendê e pólvora.",
                    Dialogo       = "Minha guiada tá apontada pro coração da fera! Levem o axé da nossa nação para a batalha final!",
                    ImagemArquivo = "img/sprites/NPC/MestreCabocloLanca.png"
                }
            },
            Inimigos = new List<Monstro>() // Checkpoint Seguro
        };

        // Estágio 5: O Santuário Cósmico - O Toca-Fitas do Juízo (Grande Chefe Supremo)
        var estMuseu5 = new Estagio
        {
            Nome          = "Área 5: O Santuário Cósmico - O Toca-Fitas do Juízo",
            Descricao     = "Na cúpula de vidro arrebentada sob o céu cósmico em redemoinho, " +
                            "o monumental Toca-Fitas do Juízo gira a Fita Master de Cromo. " +
                            "Do poço de lodo primordial ergue-se o Caranguejo Cósmico Primordial - a fonte do Mangue Invertido!",
            ImagemFundo   = "/img/mapas/Mapa_MuseuNordeste.png",
            VideoCutscene = "img/mapas/Cenas/Anime_essa_imagem_mantendo_o.mp4",
            Npcs = new List<Npc>
            {
                new Npc
                {
                    Nome          = "Mago Rossi",
                    Descricao     = "O mestre arcano em sua forma física completa empunhando seu cajado de São Salvador.",
                    Dialogo       = "Vocês conseguiram as fitas dos cinco bairros! Agora destruam a carapaça do Caranguejo Cósmico e peguem a Fita Master! Só com ela entraremos no Marco Zero para enfrentar o Galo da Madrugada Invertido!",
                    ImagemArquivo = "img/sprites/NPC/MagoRossi.png"
                }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarCaranguejoCosmicoPrimordial(),
                Monstro.CriarColossoDoVazio(),
                Monstro.CriarHomemDePreto()
            }
        };

        mapaMuseu.Estagios.Add(estMuseu1);
        mapaMuseu.Estagios.Add(estMuseu2);
        mapaMuseu.Estagios.Add(estMuseu3);
        mapaMuseu.Estagios.Add(estMuseu4);
        mapaMuseu.Estagios.Add(estMuseu5);

        campanha.Mapas.Add(mapaMuseu);
    }

    // ── Helpers privados ─────────────────────────────────────────────────────

    private static Monstro CriarGabiruDoCanal()    => Monstro.CriarGabiruAlado();
    private static Monstro CriarLaranjinha()        => Monstro.CriarLaranjinha();
    private static Monstro CriarMiniBossPirinho()   => Monstro.CriarMiniBossPirinho();
    private static Monstro CriarPneuAmaldicoado()   => Monstro.CriarPneuAmaldicoado();
    private static Monstro CriarMotorAmaldicoado()  => Monstro.CriarMotorAmaldicoado();
    private static Monstro CriarMonstroMutanteTentaculoso() => Monstro.CriarMutanteTentaculoso();
}
