using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonVTT.Core.Models;

/// <summary>
/// Representa uma pedra tradicional de dominó (0-0 até 6-6).
/// </summary>
public class PedraDomino
{
    public int LadoA { get; init; }
    public int LadoB { get; init; }

    public bool EhBucha => LadoA == LadoB;
    public int Soma => LadoA + LadoB;
    public string Id => $"{LadoA}-{LadoB}";
    public string Texto => $"[{LadoA}|{LadoB}]";

    public bool CombinaCom(int valorPonta) => LadoA == valorPonta || LadoB == valorPonta;

    public override string ToString() => Texto;
}

/// <summary>
/// Representa uma pedra já posicionada na mesa, com seus lados orientados (esquerdo e direito).
/// </summary>
public class PedraMesa
{
    public PedraDomino PedraOriginal { get; init; } = null!;
    public int LadoEsquerdo { get; init; }
    public int LadoDireito { get; init; }
    public bool JogadaPeloJogador { get; init; }
    public bool EhBucha => LadoEsquerdo == LadoDireito;
    public string TextoMesa => $"[{LadoEsquerdo}|{LadoDireito}]";
}

/// <summary>
/// Motor completo de Dominó Mano a Mano (1v1) com Dorme (Cemitério) e disputa até 6 vitórias (Buchuda).
/// </summary>
public class PartidaDomino
{
    private readonly Random _rnd = Random.Shared;

    public string NomeJogador { get; private set; } = "Líder da Campanha";
    public string NomeLider => NomeJogador;
    public string NomeBot { get; private set; } = "Seu Aderbal";

    public int VitoriasJogador { get; private set; }
    public int VitoriasBot { get; private set; }
    public int MetaVitorias { get; private set; } = 6;
    public int QuedaAtual { get; private set; } = 1;

    public List<PedraDomino> MaoJogador { get; } = new();
    public List<PedraDomino> MaoBot { get; } = new();
    public List<PedraDomino> Dorme { get; } = new();
    public List<PedraMesa> Mesa { get; } = new();

    public int? PontaEsquerda => Mesa.Count > 0 ? Mesa[0].LadoEsquerdo : null;
    public int? PontaDireita => Mesa.Count > 0 ? Mesa[^1].LadoDireito : null;

    public bool VezDoJogador { get; private set; } = true;
    public bool QuedaEncerrada { get; private set; }
    public bool PartidaEncerrada => VitoriasJogador >= MetaVitorias || VitoriasBot >= MetaVitorias;
    public bool JogadorVenceuPartida => VitoriasJogador >= MetaVitorias;
    public string? VencedorPartida => !PartidaEncerrada ? null : (JogadorVenceuPartida ? NomeJogador : NomeBot);
    public bool EhBuchuda => PartidaEncerrada && ((VitoriasJogador >= MetaVitorias && VitoriasBot == 0) || (VitoriasBot >= MetaVitorias && VitoriasJogador == 0));
    public bool RecompensaEntregue { get; set; }

    public string MensagemStatus { get; private set; } = string.Empty;
    public string FalaSeuAderbal { get; private set; } = string.Empty;
    public string? VencedorUltimaQueda { get; private set; }
    public string? VencedorQueda => VencedorUltimaQueda;
    public List<string> Historico { get; } = new();
    public List<string> HistoricoQueda => Historico;

    private int _passesConsecutivos;
    private bool _jogadorComecaProximaQueda = true;

    private static readonly string[] FalasInicio =
    {
        "Bora ver se tu sabe jogar dominó de verdade ou se é só conversa de calçada!",
        "Mexe as pedras aí, cabra! Aqui no Ibura ninguém ganha de Seu Aderbal fácil não!",
        "Sentou na mesa da Casa do Flyer, agora aguenta a pressão! Quem fizer 6 leva tudo!",
        "Prepara o lombo que hoje vai ter buchuda ao som de Chico Science!"
    };

    private static readonly string[] FalasBotJogou =
    {
        "Toma essa pedra na ponta pra deixar de ser besta!",
        "Segura essa carroça aí, meu filho! O vovô tá afiado!",
        "Encaixei bonito! Quero ver tu sair dessa sinuca agora!",
        "Olha o naipe da jogada do velho! Aprendi na praça de Afogados!",
        "Botei pra torar! Conta as pedras aí que a batida tá chegando!"
    };

    private static readonly string[] FalasBotComprou =
    {
        "Eita peste, tive que cavar no dorme... mas achei o que precisava!",
        "Esse dorme tá cheio de bucha escondida, visse!",
        "Puxei do cemitério mesmo, quem não tem cão caça com gato!"
    };

    private static readonly string[] FalasBotPassou =
    {
        "Vixe... Toquei! Secou o dorme e fechou minha ponta! Vai tu!",
        "Aí tu me quebrou, cabra! Passo a vez, toquei seco!",
        "Oxe, fecharam minha mão! Segue o baile aí!"
    };

    private static readonly string[] FalasJogadorVenceuQueda =
    {
        "Oxente! Bateu na minha cara?! Essa tu deu sorte, quero ver na próxima queda!",
        "Arretado! Jogou que nem veterano da praça! Bora pra outra queda!",
        "Eita cabra largo da gota serena! Anota teu tento aí!"
    };

    private static readonly string[] FalasBotVenceuQueda =
    {
        "BAAAATEU! Respeita os cabelos brancos de Seu Aderbal, menino!",
        "Hahaha! Ficou segurando pedra na mão pra criar limo foi?! Mais uma pro vovô!",
        "Chora não! Aqui é escola antiga do dominó pernambucano!"
    };

    public void IniciarNovaPartida(string nomeJogador, int metaVitorias = 6)
    {
        NomeJogador = string.IsNullOrWhiteSpace(nomeJogador) ? "Líder da Campanha" : nomeJogador;
        MetaVitorias = Math.Max(1, metaVitorias);
        VitoriasJogador = 0;
        VitoriasBot = 0;
        QuedaAtual = 1;
        RecompensaEntregue = false;
        _jogadorComecaProximaQueda = true;
        Historico.Clear();

        RegistrarLog($"🎲 Partida Mano a Mano iniciada: {NomeJogador} vs {NomeBot} (Meta: {MetaVitorias} vitórias)!");
        IniciarNovaQueda(primeiraQueda: true);
    }

    public void IniciarNovaQueda(bool primeiraQueda = false)
    {
        if (PartidaEncerrada) return;

        if (!primeiraQueda)
            QuedaAtual++;

        MaoJogador.Clear();
        MaoBot.Clear();
        Dorme.Clear();
        Mesa.Clear();
        QuedaEncerrada = false;
        _passesConsecutivos = 0;

        // Gera as 28 pedras (0-0 até 6-6)
        var todasPedras = new List<PedraDomino>(28);
        for (int a = 0; a <= 6; a++)
        {
            for (int b = a; b <= 6; b++)
            {
                todasPedras.Add(new PedraDomino { LadoA = a, LadoB = b });
            }
        }

        // Embaralha (Fisher-Yates)
        for (int i = todasPedras.Count - 1; i > 0; i--)
        {
            int j = _rnd.Next(i + 1);
            (todasPedras[i], todasPedras[j]) = (todasPedras[j], todasPedras[i]);
        }

        // Distribui 7 para o Jogador, 7 para Seu Aderbal e 14 para o Dorme
        MaoJogador.AddRange(todasPedras.Take(7).OrderByDescending(p => p.EhBucha).ThenByDescending(p => p.Soma));
        MaoBot.AddRange(todasPedras.Skip(7).Take(7));
        Dorme.AddRange(todasPedras.Skip(14));

        FalaSeuAderbal = FalasInicio[_rnd.Next(FalasInicio.Length)];

        if (primeiraQueda)
        {
            // Na 1ª queda, verifica quem tem a maior bucha na mão; se ninguém tiver, jogador começa
            int maiorBuchaJogador = MaoJogador.Where(p => p.EhBucha).Select(p => p.LadoA).DefaultIfEmpty(-1).Max();
            int maiorBuchaBot = MaoBot.Where(p => p.EhBucha).Select(p => p.LadoA).DefaultIfEmpty(-1).Max();

            VezDoJogador = maiorBuchaJogador >= maiorBuchaBot;
        }
        else
        {
            VezDoJogador = _jogadorComecaProximaQueda;
        }

        RegistrarLog($"── Queda #{QuedaAtual} iniciada (7 pedras para cada, 14 no Dorme) ──");

        if (VezDoJogador)
        {
            MensagemStatus = $"Queda #{QuedaAtual}: Sua vez de sair! Escolha uma pedra da sua mão para abrir a mesa.";
        }
        else
        {
            MensagemStatus = $"Queda #{QuedaAtual}: {NomeBot} tem a saída desta queda!";
        }
    }

    public bool PodeJogarPedra(PedraDomino pedra)
    {
        if (QuedaEncerrada || PartidaEncerrada) return false;
        if (Mesa.Count == 0) return true;
        return pedra.CombinaCom(PontaEsquerda!.Value) || pedra.CombinaCom(PontaDireita!.Value);
    }

    public bool JogadorTemJogadaValida()
    {
        return MaoJogador.Any(PodeJogarPedra);
    }

    /// <summary>
    /// Retorna se a pedra pode ser jogada na esquerda e/ou na direita.
    /// </summary>
    public (bool podeEsquerda, bool podeDireita) ObterPontasPossiveis(PedraDomino pedra)
    {
        if (Mesa.Count == 0) return (true, true);
        bool esq = pedra.CombinaCom(PontaEsquerda!.Value);
        bool dir = pedra.CombinaCom(PontaDireita!.Value);
        return (esq, dir);
    }

    /// <summary>
    /// Indica se a pedra encaixa em AMBAS as pontas e as pontas possuem números diferentes,
    /// exigindo que o jogador escolha em qual ponta deseja encaixar.
    /// </summary>
    public bool RequerEscolhaDePonta(PedraDomino pedra)
    {
        if (Mesa.Count == 0) return false;
        var (esq, dir) = ObterPontasPossiveis(pedra);
        return esq && dir && PontaEsquerda != PontaDireita;
    }

    public bool JogarPedraJogador(PedraDomino pedra, bool jogarNaEsquerda = false)
    {
        if (!VezDoJogador || QuedaEncerrada || PartidaEncerrada) return false;
        if (!MaoJogador.Contains(pedra)) return false;

        if (Mesa.Count == 0)
        {
            MaoJogador.Remove(pedra);
            Mesa.Add(new PedraMesa
            {
                PedraOriginal = pedra,
                LadoEsquerdo = pedra.LadoA,
                LadoDireito = pedra.LadoB,
                JogadaPeloJogador = true
            });
            _passesConsecutivos = 0;
            RegistrarLog($"🟢 {NomeJogador} abriu a mesa com {pedra}.");
        }
        else
        {
            var (podeEsq, podeDir) = ObterPontasPossiveis(pedra);
            if (!podeEsq && !podeDir) return false;

            bool usarEsquerda = jogarNaEsquerda ? podeEsq : (!podeDir && podeEsq);

            if (usarEsquerda)
            {
                int ponta = PontaEsquerda!.Value;
                int novoEsq = pedra.LadoB == ponta ? pedra.LadoA : pedra.LadoB;
                MaoJogador.Remove(pedra);
                Mesa.Insert(0, new PedraMesa
                {
                    PedraOriginal = pedra,
                    LadoEsquerdo = novoEsq,
                    LadoDireito = ponta,
                    JogadaPeloJogador = true
                });
                RegistrarLog($"🟢 {NomeJogador} jogou {pedra} na ponta esquerda (nova ponta: {novoEsq}).");
            }
            else
            {
                int ponta = PontaDireita!.Value;
                int novoDir = pedra.LadoA == ponta ? pedra.LadoB : pedra.LadoA;
                MaoJogador.Remove(pedra);
                Mesa.Add(new PedraMesa
                {
                    PedraOriginal = pedra,
                    LadoEsquerdo = ponta,
                    LadoDireito = novoDir,
                    JogadaPeloJogador = true
                });
                RegistrarLog($"🟢 {NomeJogador} jogou {pedra} na ponta direita (nova ponta: {novoDir}).");
            }

            _passesConsecutivos = 0;
        }

        // Verifica se o jogador bateu!
        if (MaoJogador.Count == 0)
        {
            FinalizarQuedaComVitoriaJogador(pedra, batidaPorTrancamento: false);
            return true;
        }

        VezDoJogador = false;
        MensagemStatus = $"{NomeBot} está pensando na jogada...";
        return true;
    }

    public bool ComprarDoDormeJogador()
    {
        if (!VezDoJogador || QuedaEncerrada || PartidaEncerrada) return false;
        if (Dorme.Count == 0) return false;

        var comprada = Dorme[0];
        Dorme.RemoveAt(0);
        MaoJogador.Add(comprada);

        RegistrarLog($"🦴 {NomeJogador} puxou uma pedra do Dorme ({Dorme.Count} restantes).");

        if (PodeJogarPedra(comprada))
        {
            MensagemStatus = $"Você puxou {comprada} e ela encaixa na mesa! Clique nela para jogar!";
            FalaSeuAderbal = "Eita cabra cagado! Puxou do dorme justo a pedra que servia!";
        }
        else if (Dorme.Count > 0)
        {
            MensagemStatus = $"Você puxou {comprada}, mas ainda não encaixa. Puxe outra pedra do Dorme!";
            FalaSeuAderbal = "Continua cavando esse cemitério aí, meu filho! 😂";
        }
        else
        {
            MensagemStatus = $"Você puxou {comprada} e o Dorme secou! Passe a vez (Toquei).";
            FalaSeuAderbal = "Secou o dorme! Vai ter que tocar!";
        }

        return true;
    }

    public bool PassarVezJogador()
    {
        if (!VezDoJogador || QuedaEncerrada || PartidaEncerrada) return false;
        if (JogadorTemJogadaValida() || Dorme.Count > 0) return false;

        _passesConsecutivos++;
        RegistrarLog($"⏭ {NomeJogador} tocou (passou a vez)!");

        if (_passesConsecutivos >= 2)
        {
            ResolverJogoTrancado();
            return true;
        }

        VezDoJogador = false;
        MensagemStatus = $"Você tocou! Vez de {NomeBot}...";
        return true;
    }

    public void ExecutarTurnoBot()
    {
        if (VezDoJogador || QuedaEncerrada || PartidaEncerrada) return;

        int compras = 0;
        while (!MaoBot.Any(PodeJogarPedra) && Dorme.Count > 0)
        {
            var pedraComprada = Dorme[0];
            Dorme.RemoveAt(0);
            MaoBot.Add(pedraComprada);
            compras++;
        }

        if (compras > 0)
        {
            RegistrarLog($"🦴 {NomeBot} puxou {compras} pedra(s) do Dorme ({Dorme.Count} restantes).");
            FalaSeuAderbal = FalasBotComprou[_rnd.Next(FalasBotComprou.Length)];
        }

        var jogaveis = MaoBot.Where(PodeJogarPedra).ToList();
        if (jogaveis.Count == 0)
        {
            // Bot não tem jogada e dorme acabou
            _passesConsecutivos++;
            FalaSeuAderbal = FalasBotPassou[_rnd.Next(FalasBotPassou.Length)];
            RegistrarLog($"⏭ {NomeBot} tocou (passou a vez)!");

            if (_passesConsecutivos >= 2)
            {
                ResolverJogoTrancado();
                return;
            }

            VezDoJogador = true;
            MensagemStatus = $"{NomeBot} tocou! É a sua vez!";
            return;
        }

        // IA de Seu Aderbal: prioriza buchas primeiro, depois maior soma de pontos
        var escolhida = jogaveis
            .OrderByDescending(p => p.EhBucha)
            .ThenByDescending(p => p.Soma)
            .First();

        MaoBot.Remove(escolhida);

        if (Mesa.Count == 0)
        {
            Mesa.Add(new PedraMesa
            {
                PedraOriginal = escolhida,
                LadoEsquerdo = escolhida.LadoA,
                LadoDireito = escolhida.LadoB,
                JogadaPeloJogador = false
            });
            RegistrarLog($"🔴 {NomeBot} abriu a mesa com {escolhida}.");
        }
        else
        {
            var (podeEsq, podeDir) = ObterPontasPossiveis(escolhida);
            if (podeDir)
            {
                int ponta = PontaDireita!.Value;
                int novoDir = escolhida.LadoA == ponta ? escolhida.LadoB : escolhida.LadoA;
                Mesa.Add(new PedraMesa
                {
                    PedraOriginal = escolhida,
                    LadoEsquerdo = ponta,
                    LadoDireito = novoDir,
                    JogadaPeloJogador = false
                });
                RegistrarLog($"🔴 {NomeBot} jogou {escolhida} na direita (nova ponta: {novoDir}).");
            }
            else if (podeEsq)
            {
                int ponta = PontaEsquerda!.Value;
                int novoEsq = escolhida.LadoB == ponta ? escolhida.LadoA : escolhida.LadoB;
                Mesa.Insert(0, new PedraMesa
                {
                    PedraOriginal = escolhida,
                    LadoEsquerdo = novoEsq,
                    LadoDireito = ponta,
                    JogadaPeloJogador = false
                });
                RegistrarLog($"🔴 {NomeBot} jogou {escolhida} na esquerda (nova ponta: {novoEsq}).");
            }
        }

        _passesConsecutivos = 0;
        if (compras == 0)
        {
            FalaSeuAderbal = FalasBotJogou[_rnd.Next(FalasBotJogou.Length)];
        }

        if (MaoBot.Count == 0)
        {
            FinalizarQuedaComVitoriaBot(escolhida, batidaPorTrancamento: false);
            return;
        }

        VezDoJogador = true;
        if (JogadorTemJogadaValida())
        {
            MensagemStatus = $"Sua vez! Pontas abertas: [{PontaEsquerda}] e [{PontaDireita}]. Selecione uma pedra compatível.";
        }
        else if (Dorme.Count > 0)
        {
            MensagemStatus = $"Sua vez! Você não tem pedra para [{PontaEsquerda}] ou [{PontaDireita}]. Puxe do Dorme!";
        }
        else
        {
            MensagemStatus = $"Sua vez! Sem pedras compatíveis e Dorme vazio. Clique em Passar a Vez!";
        }
    }

    private void ResolverJogoTrancado()
    {
        QuedaEncerrada = true;
        int pontosJogador = MaoJogador.Sum(p => p.Soma);
        int pontosBot = MaoBot.Sum(p => p.Soma);

        RegistrarLog($"🔒 JOGO TRANCADO! Contagem de pontos: {NomeJogador} ({pontosJogador} pts) vs {NomeBot} ({pontosBot} pts).");

        if (pontosJogador <= pontosBot)
        {
            VitoriasJogador = Math.Min(MetaVitorias, VitoriasJogador + 1);
            VencedorUltimaQueda = NomeJogador;
            _jogadorComecaProximaQueda = true;
            FalaSeuAderbal = FalasJogadorVenceuQueda[_rnd.Next(FalasJogadorVenceuQueda.Length)];
            MensagemStatus = $"🔒 Jogo Trancado! Você venceu nos pontos ({pontosJogador} a {pontosBot})! (+1 Vitória)";
            RegistrarLog($"🏆 {NomeJogador} venceu a Queda #{QuedaAtual} na contagem de pontos! Placar: {VitoriasJogador} x {VitoriasBot}.");
        }
        else
        {
            VitoriasBot = Math.Min(MetaVitorias, VitoriasBot + 1);
            VencedorUltimaQueda = NomeBot;
            _jogadorComecaProximaQueda = false;
            FalaSeuAderbal = FalasBotVenceuQueda[_rnd.Next(FalasBotVenceuQueda.Length)];
            MensagemStatus = $"🔒 Jogo Trancado! {NomeBot} tinha menos pontos ({pontosBot} a {pontosJogador}) e levou a queda!";
            RegistrarLog($"💀 {NomeBot} venceu a Queda #{QuedaAtual} na contagem de pontos! Placar: {VitoriasJogador} x {VitoriasBot}.");
        }

        VerificarFimDePartida();
    }

    private void FinalizarQuedaComVitoriaJogador(PedraDomino ultimaPedra, bool batidaPorTrancamento)
    {
        QuedaEncerrada = true;
        int tentos = ultimaPedra.EhBucha ? 2 : 1; // Batida de carroça/bucha vale 2 vitórias (regra tradicional!)
        VitoriasJogador = Math.Min(MetaVitorias, VitoriasJogador + tentos);
        VencedorUltimaQueda = NomeJogador;
        _jogadorComecaProximaQueda = true;
        FalaSeuAderbal = FalasJogadorVenceuQueda[_rnd.Next(FalasJogadorVenceuQueda.Length)];

        string tipoBatida = ultimaPedra.EhBucha ? $"BATIDA DE CARROÇA {ultimaPedra} (+2 Vitórias)" : $"Batida Simples com {ultimaPedra} (+1 Vitória)";
        MensagemStatus = $"🎉 BATEU! Você venceu a Queda #{QuedaAtual} ({tipoBatida})!";
        RegistrarLog($"🏆 {NomeJogador} BATEU a Queda #{QuedaAtual} com {ultimaPedra}! Placar: {VitoriasJogador} x {VitoriasBot}.");

        VerificarFimDePartida();
    }

    private void FinalizarQuedaComVitoriaBot(PedraDomino ultimaPedra, bool batidaPorTrancamento)
    {
        QuedaEncerrada = true;
        VitoriasBot = Math.Min(MetaVitorias, VitoriasBot + 1);
        VencedorUltimaQueda = NomeBot;
        _jogadorComecaProximaQueda = false;
        FalaSeuAderbal = FalasBotVenceuQueda[_rnd.Next(FalasBotVenceuQueda.Length)];

        MensagemStatus = $"😤 {NomeBot} bateu a Queda #{QuedaAtual} com {ultimaPedra}!";
        RegistrarLog($"💀 {NomeBot} BATEU a Queda #{QuedaAtual} com {ultimaPedra}! Placar: {VitoriasJogador} x {VitoriasBot}.");

        VerificarFimDePartida();
    }

    private void VerificarFimDePartida()
    {
        if (!PartidaEncerrada) return;

        if (JogadorVenceuPartida)
        {
            if (EhBuchuda)
            {
                FalaSeuAderbal = "MEU NOSSO SENHOR DA BOA VIAGEM! Tomei uma BUCHUDA DE 6 A 0 dentro da minha própria casa! Tu é o Rei do Dominó de Recife, leva todo o meu estoque especial!";
                MensagemStatus = $"👑 BUCHUDA HISTÓRICA ({VitoriasJogador} x {VitoriasBot})! Você humilhou {NomeBot} e conquistou o Grande Prêmio da Casa do Flyer!";
                RegistrarLog($"👑 BUCHUDA LENDÁRIA! {NomeJogador} venceu {NomeBot} por {VitoriasJogador} x {VitoriasBot}!");
            }
            else
            {
                FalaSeuAderbal = "Rapaz, tiro meu chapéu! Ganhou as 6 quedas no braço! Promessa é dívida: toma aqui as melhores armas, armaduras e garrafadas que eu guardava!";
                MensagemStatus = $"🏆 VITÓRIA NA PARTIDA ({VitoriasJogador} x {VitoriasBot})! Você derrotou {NomeBot} no Dominó!";
                RegistrarLog($"🏆 FIM DE PARTIDA! {NomeJogador} venceu {NomeBot} por {VitoriasJogador} x {VitoriasBot}!");
            }
        }
        else
        {
            FalaSeuAderbal = "Hahaha! Ganhei as 6 quedas! Mas como vocês tão indo enfrentar o Mangue Invertido, senta aí de novo e pede revanche quando quiser!";
            MensagemStatus = $"💀 {NomeBot} fechou {VitoriasBot} x {VitoriasJogador}! Clique em 'Jogar Revanche' para desafiar o velho novamente!";
            RegistrarLog($"💀 {NomeBot} venceu a partida por {VitoriasBot} x {VitoriasJogador}.");
        }
    }

    /// <summary>
    /// Permite concluir/vencer a partida rapidamente (para testes de GM/Host ou partida expressa).
    /// </summary>
    public void ForcarVitoriaJogador()
    {
        VitoriasJogador = MetaVitorias;
        QuedaEncerrada = true;
        VencedorUltimaQueda = NomeJogador;
        VerificarFimDePartida();
    }

    private void RegistrarLog(string msg)
    {
        Historico.Insert(0, msg);
        if (Historico.Count > 30)
            Historico.RemoveAt(Historico.Count - 1);
    }
}
