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

        // Estágio 1: Praça do Boqueirão
        var estagio1 = new Estagio
        {
            Nome = "Área 1: Praça do Boqueirão",
            Descricao = "A aventura começa nos bairros residenciais do Ipsep. O que antes eram ruas tranquilas, agora são labirintos onde os carros de som transmitem interferências enlouquecedoras.",
            ImagemFundo = "/img/mapas/Mapa_Boqueirao_Invertido.png",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Psica", Descricao = "Morador local observando a loucura.", Dialogo = "Visse isso mermão? Cuidado com esses Gabirus e os Laranjinhas doidos!" }
            },
            Inimigos = new List<Monstro>
            {
                CriarRatoDoCanal(),
                CriarLaranjinha(),
                CriarMiniBossPirinho()
            }
        };

        // Estágio 2: Praça da Sudene
        var estagio2 = new Estagio
        {
            Nome = "Área 2: Praça da Sudene",
            Descricao = "A praça está lotada de pessoas fugindo do Caos. Entre a multidão desorientada, os zumbis e nóias do mangue surgem para atacar.",
            ImagemFundo = "/img/mapas/Mapa_Sudene_Invertido.png",
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Shiro", Descricao = "Um mendigo piadista bem peculiar.", Dialogo = "Dizem que lá no Ibura existe um Oráculo que sabe de onde veio essa nojeira toda. Mas primeiro cuidem desses zumbis!" }
            },
            Inimigos = new List<Monstro>
            {
                CriarNoiaDoXie(),
                CriarMoradorZumbi()
            }
        };

        // Estágio 3: Oficina do Marquinhos
        var estagio3 = new Estagio
        {
            Nome = "Área 3: Oficina do Marquinhos",
            Descricao = "Você encontra Marquinhos Mecânico e Babaloo tentando sobreviver aos motores e pneus Amaldiçoados.",
            ImagemFundo = "/img/mapas/Mapa_IburadeBaixo_Invertido1.png", // Usando imagem genérica do bairro invertido
            Npcs = new List<Npc>
            {
                new Npc { Nome = "Marquinhos Mecânico", Descricao = "Mecânico desesperado.", Dialogo = "Os pneu criaram vida, doido! (Se tiver um Bardo, cante uma Canção de Desamarração para quebrar a maldição!)" },
                new Npc { Nome = "Babaloo", Descricao = "Auxiliar assustado.", Dialogo = "*mastiga chiclete nervosamente e estoura uma bola gigantesca*" }
            },
            Inimigos = new List<Monstro>
            {
                CriarPneuAmaldicoado(),
                CriarMotorAmaldicoado()
            }
        };

        // Estágio 4: Avenida Recife (Chefe)
        var estagio4 = new Estagio
        {
            Nome = "Área 4: Avenida Recife",
            Descricao = "O estágio do Chefe! Da avenida alagada surge uma aberração monstruosa que se fundiu ao mangue.",
            ImagemFundo = "/img/mapas/Mapa_AvenidaRecife_Invertido.png",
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

    private static Monstro CriarRatoDoCanal()
    {
        var m = Monstro.CriarGoblin();
        m.Nome = "Ratos do Canal (Gabirus)";
        m.VidaMaxima = 10;
        m.VidaAtual = 10;
        m.CR = 1;
        m.Acoes.Clear();
        m.Acoes.Add(new AcaoMonstro { Nome = "Mordida Tóxica", DadoDano = "1d4", ModificadorDano = 0, TipoDano = TipoDano.Veneno, BonusAtaque = 3 });
        return m;
    }

    private static Monstro CriarLaranjinha()
    {
        var m = Monstro.CriarGoblin();
        m.Nome = "Laranjinha";
        m.VidaMaxima = 25;
        m.VidaAtual = 25;
        m.CR = 3;
        m.ClasseArmadura = 13;
        m.Acoes.Clear();
        m.Acoes.Add(new AcaoMonstro { Nome = "Golpe de Cacetete", DadoDano = "1d10", ModificadorDano = 1, TipoDano = TipoDano.Concussao, BonusAtaque = 4 });
        m.Acoes.Add(new AcaoMonstro { Nome = "Spray de Pimenta", DadoDano = "1d1", ModificadorDano = 0, TipoDano = TipoDano.Acido, BonusAtaque = 3, Descricao = "Efeito: Pode atordoar/imobilizar o alvo temporariamente." });
        return m;
    }

    private static Monstro CriarMiniBossPirinho()
    {
        var m = Monstro.CriarGoblin();
        m.Nome = "Pirinho Senhor dos Tentáculos";
        m.VidaMaxima = 100;
        m.VidaAtual = 100;
        m.CR = 5;
        m.ClasseArmadura = 14;
        m.Acoes.Clear();
        m.Acoes.Add(new AcaoMonstro { Nome = "Tentáculos Abissais", DadoDano = "1d15", ModificadorDano = 2, TipoDano = TipoDano.Concussao, BonusAtaque = 5 });
        m.Acoes.Add(new AcaoMonstro { Nome = "Saco do Vazio", DadoDano = "1d8", ModificadorDano = 0, TipoDano = TipoDano.Necrotico, BonusAtaque = 4 });
        return m;
    }

    private static Monstro CriarNoiaDoXie()
    {
        var m = Monstro.CriarGoblin();
        m.Nome = "Nóia do Xié";
        m.VidaMaxima = 15;
        m.VidaAtual = 15;
        m.CR = 2;
        m.Acoes.Clear();
        m.Acoes.Add(new AcaoMonstro { Nome = "Golpe Furtivo", DadoDano = "1d6", ModificadorDano = 0, TipoDano = TipoDano.Perfurante, BonusAtaque = 4, Descricao = "Efeito: Tenta roubar o turno ou itens do alvo." });
        m.Acoes.Add(new AcaoMonstro { Nome = "Ataque Corpo a Corpo", DadoDano = "1d3", ModificadorDano = 0, TipoDano = TipoDano.Concussao, BonusAtaque = 3 });
        return m;
    }

    private static Monstro CriarMoradorZumbi()
    {
        var m = Monstro.CriarEsqueleto();
        m.Nome = "Moradores Zumbi";
        m.VidaMaxima = 30;
        m.VidaAtual = 30;
        m.CR = 3;
        m.Acoes.Clear();
        m.Acoes.Add(new AcaoMonstro { Nome = "Mordida Tóxica", DadoDano = "1d8", ModificadorDano = 1, TipoDano = TipoDano.Veneno, BonusAtaque = 3 });
        return m;
    }

    private static Monstro CriarPneuAmaldicoado()
    {
        var m = Monstro.CriarEsqueleto();
        m.Nome = "Pneu Amaldiçoado";
        m.VidaMaxima = 20;
        m.VidaAtual = 20;
        m.CR = 1;
        m.Acoes.Clear();
        m.Acoes.Add(new AcaoMonstro { Nome = "Atropelamento", DadoDano = "1d6", ModificadorDano = 1, TipoDano = TipoDano.Concussao, BonusAtaque = 4 });
        return m;
    }

    private static Monstro CriarMotorAmaldicoado()
    {
        var m = Monstro.CriarEsqueleto();
        m.Nome = "Motor Assombrado";
        m.VidaMaxima = 25;
        m.VidaAtual = 25;
        m.CR = 1;
        m.Acoes.Clear();
        m.Acoes.Add(new AcaoMonstro { Nome = "Fumaça Tóxica", DadoDano = "1d8", ModificadorDano = 0, TipoDano = TipoDano.Fogo, BonusAtaque = 3 });
        return m;
    }

    private static Monstro CriarMonstroMutanteTentaculoso()
    {
        var m = Monstro.CriarGoblin();
        m.Nome = "Monstro Mutante Tentaculoso";
        m.VidaMaxima = 150;
        m.VidaAtual = 150;
        m.CR = 6;
        m.ClasseArmadura = 15;
        m.Acoes.Clear();
        m.Acoes.Add(new AcaoMonstro { Nome = "Tentáculos Abissais", DadoDano = "1d15", ModificadorDano = 3, TipoDano = TipoDano.Acido, BonusAtaque = 6 });
        m.Acoes.Add(new AcaoMonstro { Nome = "Aperto Sufocante", DadoDano = "1d20", ModificadorDano = 0, TipoDano = TipoDano.Concussao, BonusAtaque = 5, Descricao = "Efeito: Asfixia o jogador temporariamente." });
        return m;
    }
}
