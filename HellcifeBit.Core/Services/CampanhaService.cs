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
}
