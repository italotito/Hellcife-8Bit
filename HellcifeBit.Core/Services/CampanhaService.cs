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

        var rnd = new Random();

        // Estágio 1: Oficina do Marquinhos
        var estagio1 = new Estagio
        {
            Nome = "Área 1: Oficina do Marquinhos",
            Descricao = "Você encontra Marquinhos Mecânico e Magão tentando sobreviver aos motores e pneus Amaldiçoados.",
            ImagemFundo = "/img/mapas/Mapa_Oficina_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/Borracharia-Monstros.mp4",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Marquinhos Mecânico", Descricao = "Mecânico desesperado.", Dialogo = "Socorro, Magão me ajuda aqui!! Sai daí, Têca!! E cadê Siro pelo amor de Deus???"},
                new Npc { Nome = "Magão", Descricao = "Auxiliar assustado.", Dialogo = "E eu sei lá onde ta Siro, Marquinho.Eu vou fazer uma reza braba aqui pra a gente não morrer!" }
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
                new Npc { Nome = "Psica", Descricao = "Psica observando a loucura como se nada acontecesse.", Dialogo = "Eita miséria... isso tá pior do que eu pensava. Oh tamanho daquele Gabiru ali!" }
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
                new Npc { Nome = "Shiro", Descricao = "Um mendigo piadista bem peculiar.", Dialogo = "E ai galerinha!!Dizem que lá no Ibura existe um Oráculo... Mas olha o tamanho desse bicho dos tentáculos saindo do ralo!" }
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
        
        AdicionarMapaIbura(campanha, rnd);

        return campanha;
    }

    private static void AdicionarMapaIbura(Campanha campanha, Random rnd)
    {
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
            Npcs = new List<Npc>(),
            Inimigos = GerarInimigosAleatorios(rnd, new Func<Monstro>[] { Monstro.CriarMoradorInfectado, Monstro.CriarMuricocaDengueMutante, Monstro.CriarCaramujoAbissal, Monstro.CriarCaranguejoMangueAbissal })
        };

        // Estágio 2.1: Ladeira da Cohab (Fase 1)
        var estagio2_1 = new Estagio
        {
            Nome = "Área 2: Ladeira da Cohab (Fase 1)",
            Descricao = "A subida íngreme da UR-1 coberta por raízes distorcidas. Um mendigo estranho aparece das sombras e avisa que o segredo está no topo, antes de sumir...",
            ImagemFundo = "/img/mapas/Mapa_Ladeira_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/Ladeira-Intro.mp4",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Mendigo Misterioso", Descricao = "Figura encapuzada e encardida de lama.", Dialogo = "O segredo do Mangue Invertido está lá em cima... subam se tiverem coragem!" }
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
                new Npc { Nome = "Shiro", Descricao = "Ele sobreviveu até aqui!", Dialogo = "Socorro! Eu não sei como vim parar aqui, essas feras tão malucas!" }
            },
            Inimigos = GerarInimigosAleatorios(rnd, new Func<Monstro>[] { Monstro.CriarAberracaoDoVazio })
        };

        // Estágio 2.3: Ladeira da Cohab (Fase 3 - Colosso)
        var estagio2_3 = new Estagio
        {
            Nome = "Área 2: Ladeira da Cohab (Fase 3)",
            Descricao = "O Mendigo se revela como o Homem de Preto, invoca o Colosso do Vazio e foge por um portal arcano!",
            ImagemFundo = "/img/mapas/Mapa_Ladeira_Invertido.png",
            VideoCutscene = "img/mapas/Cenas/HomemDePreto-Reveal.mp4",
            Npcs = new List<Npc>(),
            Inimigos = new List<Monstro> { Monstro.CriarColossoDoVazio() }
        };

        // Estágio 3: Casa do Flyer (Checkpoint)
        var estagio3 = new Estagio
        {
            Nome = "Área 3: A Casa do Flyer",
            Descricao = "Um refúgio seguro abençoado com luzes neon e o som do Manguebeat. O grupo pode recuperar as forças aqui.",
            ImagemFundo = "/img/mapas/Mapa_CasaFlyer.png",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Seu Aderbal", Descricao = "Avô do Flyer, adora um dominó.", Dialogo = "Eita que vocês tão só a carcaça. Sentem aí, vamos bater um dominó enquanto vocês descansam." }
            },
            Inimigos = new List<Monstro>() // Checkpoint seguro
        };

        // Estágio 5: Area do Boss (Homem de Preto)
        var estagio5 = new Estagio
        {
            Nome = "Área 5: O Topo do Ibura",
            Descricao = "O Homem de Preto flutua no ponto mais alto, envolto em um escudo arcano. O embate final do mapa começa!",
            ImagemFundo = "/img/mapas/Mapa_TopoIbura.png",
            VideoCutscene = "img/mapas/Cenas/BossFight-Ibura.mp4",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Mago Rossi", Descricao = "Sábio arcano.", Dialogo = "Aquele era apenas um peão de Vampiro Valança. O epicentro é o Museu de Arte do Nordeste. Encontrem as fitas K7!" }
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
        mapaIbura.Estagios.Add(estagio5);

        campanha.Mapas.Add(mapaIbura);
    }

    private static List<Monstro> GerarInimigosAleatorios(Random rnd, Func<Monstro>[] poolInimigos)
    {
        int qtd = rnd.Next(1, 3); // 1 a 2 monstros
        var inimigos = new List<Monstro>();
        for (int i = 0; i < qtd; i++)
        {
            inimigos.Add(poolInimigos[rnd.Next(poolInimigos.Length)]());
        }
        return inimigos;
    }

    private static Monstro CriarGabiruDoCanal() => Monstro.CriarGabiruAlado();
    private static Monstro CriarLaranjinha() => Monstro.CriarLaranjinha();
    private static Monstro CriarMiniBossPirinho() => Monstro.CriarMiniBossPirinho();
    private static Monstro CriarNoiaDoXie() => Monstro.CriarNoiaDoXie();
    private static Monstro CriarMoradorZumbi() => Monstro.CriarMoradorZumbi();
    private static Monstro CriarMoradorZumbi2() => Monstro.CriarMoradorZumbi2();
    private static Monstro CriarPneuAmaldicoado() => Monstro.CriarPneuAmaldicoado();
    private static Monstro CriarMotorAmaldicoado() => Monstro.CriarMotorAmaldicoado();
    private static Monstro CriarMonstroMutanteTentaculoso() => Monstro.CriarMutanteTentaculoso();
}
