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

        // ══════════════════════════════════════════════════════════════════════
        // MAPA 2: IBURA — O Caminho do Oráculo
        // ══════════════════════════════════════════════════════════════════════

        var mapaIbura = new Mapa
        {
            Nome = "Mapa 2: Ibura — O Caminho do Oráculo",
            Descricao = "O bairro do Ibura é denso, cheio de ladeiras e becos. Os moradores falam de um Oráculo que pode explicar o Mangue Invertido. Mas primeiro, a party precisa sobreviver às ruas."
        };

        // Ibura Área 1: SESI do Ibura
        var iburaEstagio1 = new Estagio
        {
            Nome = "Área 1: SESI do Ibura",
            Descricao = "O SESI do Ibura virou um campo de batalha. As máquinas de musculação ganharam vida e cachorros selvagens dominaram as quadras esportivas. Entre os equipamentos possuídos, vocês ouvem gritos de socorro.",
            ImagemFundo = "/img/mapas/Mapa_IburadeBaixo_Invertido1.png",
            VideoCutscene = "img/mapas/Cenas/Sesi-Monstros.mp4",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Dona Lourdes", Descricao = "Zeladora do SESI, trêmula de medo.", Dialogo = "Pelo amor de Deus, tirem essas máquinas de cima de mim! Elas ganharam vida! E os cachorros da quadra tão loucos, mordendo tudo!" },
                new Npc { Nome = "Gari Zé", Descricao = "Gari que presenciou tudo do começo.", Dialogo = "Eu vi quando começou... Uma fumaça preta saiu dos canos e tudo mudou. Vi um homem de preto andando calmamente no meio da confusão. Esse cara não é normal não!" }
            },
            Inimigos = GerarInimigosAleatorios(rnd, new Func<Monstro>[] { CriarCachorroSelvagem, CriarMaquinaMusculacaoPossuida })
        };

        // Ibura Área 2: Ladeira da UR-1
        var iburaEstagio2 = new Estagio
        {
            Nome = "Área 2: Ladeira da UR-1",
            Descricao = "A ladeira mais famosa do Ibura está infestada. Moradores zumbificados vagam pelas vielas enquanto nóias possuídos atacam qualquer um que passe. Jailson, um morador antigo, tenta se esconder atrás de uma banca de frutas.",
            ImagemFundo = "/img/mapas/Mapa_IburadeBaixo_Invertido1.png",
            VideoCutscene = "img/mapas/Cenas/Ibura-Ladeira.mp4",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Jailson", Descricao = "Morador antigo do Ibura, sabe de tudo.", Dialogo = "Psiu, aqui! Escutem bem... Mais pra frente tem um cara de preto que anda oferecendo ajuda pros desesperados. Não confiem nele! E se quiserem descansar, procurem a casa de Flyer, lá na viela de trás. Ele é gente boa... estranho, mas gente boa." },
                new Npc { Nome = "Tia Mércia", Descricao = "Vendedora de tapioca resiliente.", Dialogo = "Tá vendo esse caos? Eu continuo vendendo minha tapioca! Quer uma? Ajuda a recuperar as forças, viu?" }
            },
            Inimigos = GerarInimigosAleatorios(rnd, new Func<Monstro>[] { CriarMoradorZumbiIbura, CriarNoiaDaLadeira })
        };

        // Ibura Área 3: Encontro com o Homem de Preto
        var iburaEstagio3 = new Estagio
        {
            Nome = "Área 3: Encontro com o Homem de Preto",
            Descricao = "Num beco escuro entre as casas do Ibura, uma figura emerge da escuridão. O Homem de Preto. Seus olhos brilham com um verde doentio enquanto ele sorri de forma perturbadora.",
            ImagemFundo = "/img/mapas/Mapa_IburadeBaixo_Invertido1.png",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Homem de Preto", Descricao = "NPC misterioso e enganador. Algo nele é muito errado.", Dialogo = "Vocês estão procurando o Oráculo? Que engraçado... Eu posso levá-los até lá. Mas antes... preciso que me provem algo. Mostrem que são dignos!", AjudaDisponivel = false }
            },
            Inimigos = new List<Monstro>
            {
                Monstro.CriarSombraHomemDePreto()
            }
        };

        // Ibura Área Secreta: Casa de Flyer (Checkpoint + Minigame Dominó)
        var iburaEstagioSecreto = new Estagio
        {
            Nome = "🔒 Área Secreta: Casa de Flyer",
            Descricao = "Escondida numa viela estreita, a casa de Flyer é um oásis de paz no meio do caos. Música de forró toca baixinho num rádio velho. Flyer recebe vocês com um sorriso largo e oferece descanso. Seu avô, Seu Aberbal, está sentado na mesa esperando um desafiante para uma partida de dominó.",
            ImagemFundo = "/img/mapas/Mapa_IburadeBaixo_Invertido1.png",
            EhSecreto = true,
            Minigame = TipoMinigame.Domino,
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Flyer", Descricao = "Morador carismático do Ibura. Sempre de bom humor.", Dialogo = "Eiii, entrem! Podem descansar aqui. Comam, bebam, fiquem à vontade. Mas antes de saírem... meu avô Aberbal tá doido pra jogar um dominó. Se vocês vencerem ele, eu conto o segredo pra derrotar aquele cara de preto!" },
                new Npc { Nome = "Seu Aberbal", Descricao = "Avô de Flyer. Mestre do dominó.", Dialogo = "Senta aí, rapaz! Faz tempo que ninguém tem coragem de jogar comigo. Vamos ver se tu aguentas! Se ganhar, eu te conto uma coisa que ninguém mais sabe sobre o Homem de Preto...", AjudaDisponivel = false }
            },
            Inimigos = new List<Monstro>() // Sem combate — é minigame
        };

        // Ibura Área 5: Boss Fight — Homem de Preto
        var iburaEstagio5 = new Estagio
        {
            Nome = "Área 5: O Homem de Preto — Revelação",
            Descricao = "O Homem de Preto revela sua verdadeira forma! Ele é uma criatura do Mangue Invertido, um arauto da destruição. A energia negra envolve tudo ao redor enquanto ele se transforma numa aberração sombria gigantesca.",
            ImagemFundo = "/img/mapas/Mapa_IburadeBaixo_Invertido1.png",
            Npcs = new List<Npc>(),
            Inimigos = new List<Monstro>
            {
                Monstro.CriarHomemDePretoFormaInvertida()
            }
        };

        mapaIbura.Estagios.Add(iburaEstagio1);
        mapaIbura.Estagios.Add(iburaEstagio2);
        mapaIbura.Estagios.Add(iburaEstagio3);
        mapaIbura.Estagios.Add(iburaEstagioSecreto);
        mapaIbura.Estagios.Add(iburaEstagio5);

        campanha.Mapas.Add(mapaIbura);
        
        return campanha;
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

    // Ibura
    private static Monstro CriarCachorroSelvagem() => Monstro.CriarCachorroSelvagem();
    private static Monstro CriarMaquinaMusculacaoPossuida() => Monstro.CriarMaquinaMusculacaoPossuida();
    private static Monstro CriarMoradorZumbiIbura() => Monstro.CriarMoradorZumbiIbura();
    private static Monstro CriarNoiaDaLadeira() => Monstro.CriarNoiaDaLadeira();
}

