using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Interfaces;
using DungeonVTT.Core.Models;

namespace DungeonVTT.Core.Services;

/// <summary>
/// Gerencia o estado completo de um encontro de combate:
/// iniciativa, ordem de turnos, resolução de ataques e aplicação de efeitos.
/// </summary>
public class CombateService
{
    private readonly MotorRpg _motor;
    private readonly List<EntradaIniciativa> _ordem = new();
    private int _indiceAtual;
    private int _rodada;

    public event Action<LogCombate>? AoLogar;

    public IReadOnlyList<EntradaIniciativa> OrdemIniciativa => _ordem.AsReadOnly();
    public int Rodada => _rodada;
    public bool EmCombate { get; private set; }

    public EntradaIniciativa? CriaturaDaVez =>
        _ordem.Count > 0 ? _ordem[_indiceAtual] : null;

    public CombateService(MotorRpg motor)
    {
        _motor = motor;
    }

    // ── Início do Encontro ────────────────────────────────────────────────────

    /// <summary>
    /// Adiciona criaturas ao combate, rola iniciativa para cada uma
    /// e ordena a fila (maior primeiro).
    /// </summary>
    public void IniciarEncontro(IEnumerable<ICriatura> criaturas)
    {
        _ordem.Clear();
        _rodada = 1;
        _indiceAtual = 0;
        EmCombate = true;

        foreach (var c in criaturas.Where(x => x.EstaVivo))
        {
            int modIniciativa = c is ITemAtributos a ? a.ModDestreza : 0;
            if (c is Personagem p && p.Classe == ClassePersonagem.Necromante) modIniciativa += 20;
            var rolagem = _motor.RolarD20(modIniciativa, $"Iniciativa - {c.Nome}");

            _ordem.Add(new EntradaIniciativa
            {
                Criatura   = c,
                Iniciativa = rolagem.Total,
                ModDesempate = modIniciativa // desempate pelo modificador
            });

            Logar($"🎲 {c.Nome} tirou {rolagem.Total} de iniciativa.");
        }

        // Ordena da maior para a menor iniciativa; mesmo valor → maior mod ganha
        _ordem.Sort((a, b) =>
            b.Iniciativa != a.Iniciativa
                ? b.Iniciativa.CompareTo(a.Iniciativa)
                : b.ModDesempate.CompareTo(a.ModDesempate));

        Logar($"️⚔️ Combate iniciado! Rodada {_rodada}.");
        PrepararTurno(CriaturaDaVez!);
    }

    // ── Fluxo de Turnos ───────────────────────────────────────────────────────

    /// <summary>
    /// Avança para a próxima criatura não-morta na ordem de iniciativa.
    /// Retorna null se o combate terminou (sem lançar exceção como fluxo de controle).
    /// O caller deve verificar EmCombate após esta chamada.
    /// </summary>
    public EntradaIniciativa? FinalizarTurno()
    {
        // Guard: combate já estava encerrado antes desta chamada
        if (!EmCombate)
            return null;

        // Verifica fim antes de avançar (ex: monstro morreu por veneno fora de ResolverAtaque)
        VerificarFimCombate();

        // FIX: retornar null em vez de lançar exceção — fim de combate é fluxo normal, não erro
        if (!EmCombate)
            return null;

        // FIX: contador de segurança evita loop infinito
        int tentativas = 0;
        int limite = _ordem.Count + 1;
        do
        {
            _indiceAtual = (_indiceAtual + 1) % _ordem.Count;
            if (_indiceAtual == 0)
            {
                _rodada++;
                Logar($"── Rodada {_rodada} ──");
            }
            if (++tentativas > limite)
            {
                EncerrarCombate();
                return null; // nenhum combatente ativo — encerra silenciosamente
            }
        }
        while (!_ordem[_indiceAtual].Criatura.EstaVivo);

        PrepararTurno(CriaturaDaVez!);
        return CriaturaDaVez;
    }

    /// <summary>
    /// Rola um Teste de Morte para um personagem agonizando (0 HP).
    /// Deve ser chamado no turno do personagem quando ele não pode agir normalmente.
    /// </summary>
    public ResultadoTesteMorte RealizarTesteDeMorte(Personagem personagem)
    {
        if (!personagem.EstaMorrendo)
            return ResultadoTesteMorte.NaoAplicavel;

        var rolagem = _motor.RolarD20(0, $"Teste de Morte - {personagem.Nome}");

        if (rolagem.EhFumble) // Natural 1 = 2 falhas
        {
            personagem.RegistrarFalhaMorte();
            personagem.RegistrarFalhaMorte();
            if (personagem.EstaMorto)
                Logar($"☠ {personagem.Nome}: NATURAL 1! 2 falhas - MORREU.");
            else
                Logar($"🩸 {personagem.Nome}: NATURAL 1! 2 falhas ({personagem.FalhasMorte}/3).");
            return ResultadoTesteMorte.Falha;
        }

        if (rolagem.EhCritico) // Natural 20 = recupera 1 HP imediatamente
        {
            personagem.Curar(1);
            Logar($"✨ {personagem.Nome}: NATURAL 20! Recupera 1 HP e acorda!");
            return ResultadoTesteMorte.CriticoRecuperado;
        }

        if (rolagem.Total >= 10)
        {
            personagem.RegistrarSucessoMorte();
            if (personagem.Estabilizado)
                Logar($"💚 {personagem.Nome}: Teste de Morte - SUCESSO! Estabilizado.");
            else
                Logar($"💚 {personagem.Nome}: Teste de Morte - SUCESSO! ({personagem.SucessosMorte}/3).");
            return ResultadoTesteMorte.Sucesso;
        }
        else
        {
            personagem.RegistrarFalhaMorte();
            if (personagem.EstaMorto)
                Logar($"☠ {personagem.Nome}: Teste de Morte - FALHA FATAL! Morreu.");
            else
                Logar($"🩸 {personagem.Nome}: Teste de Morte - FALHA! ({personagem.FalhasMorte}/3).");
            return ResultadoTesteMorte.Falha;
        }
    }

    // ── Resolução de Ataque ──────────────────────────────────────────────────

    /// <summary>
    /// Executa um ataque completo. Integra efeitos de condições automáticos
    /// com os modificadores opcionais passados pelo chamador.
    /// </summary>
    public ResultadoAtaque ResolverAtaque(
        ICriatura atacante,
        ICriatura alvo,
        string dadoDano,
        int bonusAtaque,
        int modificadorDano,
        TipoDano tipoDano,
        bool temVantagem = false,
        bool temDesvantagem = false)
    {
        // INTEGRAÇÃO: usa EfeitosCondicao para checar se pode atacar
        if (!EfeitosCondicao.PodeAtacar(atacante))
        {
            Logar($"❌ {atacante.Nome} não pode atacar (condição impeditiva).");
            return ResultadoAtaque.Erro;
        }

        // ── Rolagem de acerto ─────────────────────────────────────────────────
        ResultadoRolagem rolagemAtaque;

        // INTEGRAÇÃO: mescla modificadores de condições com os parâmetros do chamador
        var (vantCond, desvanCond) = EfeitosCondicao.ModificadoresAtaque(atacante, alvo);
        bool vantagem    = temVantagem    || vantCond;
        bool desvantagem = temDesvantagem || desvanCond;

        // Bônus do Tomo Arcano para o Feiticeiro
        if (atacante is Personagem pFeiticeiro && pFeiticeiro.Classe == ClassePersonagem.Feiticeiro)
        {
            bool temTomo = pFeiticeiro.Inventario.Any(i => i.Equipado && i.Base.Nome.Contains("Tomo"));
            if (temTomo)
            {
                bonusAtaque += 2;
                modificadorDano += 2;
            }
        }

        if (vantagem && !desvantagem)
            rolagemAtaque = _motor.RolarComVantagem(bonusAtaque, $"{atacante.Nome} ataca {alvo.Nome}");
        else if (desvantagem && !vantagem)
            rolagemAtaque = _motor.RolarComDesvantagem(bonusAtaque, $"{atacante.Nome} ataca {alvo.Nome}");
        else
            rolagemAtaque = _motor.RolarD20(bonusAtaque, $"{atacante.Nome} ataca {alvo.Nome}");

        bool acertoCritico = (atacante is Personagem pNecroCrit && pNecroCrit.Classe == ClassePersonagem.Necromante) || rolagemAtaque.EhCritico;
        bool erroCritico   = (atacante is Personagem pNecroFumble && pNecroFumble.Classe == ClassePersonagem.Necromante) ? false : rolagemAtaque.EhFumble;
        bool ehNecromante = atacante is Personagem pNecroAtacante && pNecroAtacante.Classe == ClassePersonagem.Necromante;
        if (ehNecromante) Logar($"💀 PODER DAS TREVAS! {atacante.Nome} canaliza a Morte: ACERTO CRÍTICO GARANTIDO!");

        if (erroCritico)
        {
            Logar($"✗ FUMBLE! {atacante.Nome} errou feio (natural 1).");
            return ResultadoAtaque.ErroCritico;
        }

        bool acertou = acertoCritico || rolagemAtaque.Total >= alvo.ClasseArmadura;

        if (!acertou)
        {
            Logar($"❌ {atacante.Nome} errou {alvo.Nome}. ({rolagemAtaque.Total} vs CA {alvo.ClasseArmadura})");
            return ResultadoAtaque.Erro;
        }

        // FIX: acerto em personagem agonizando (0 HP) = falha de morte, sem rolar dano
        if (alvo is Personagem personagemAlvo && personagemAlvo.EstaMorrendo)
        {
            personagemAlvo.RegistrarFalhaMorte(critico: acertoCritico);
            if (personagemAlvo.EstaMorto)
                Logar($"☠ {alvo.Nome} recebeu um golpe agonizante e morreu!");
            else
                Logar($"🩸 {alvo.Nome} está agonizando. Falhas: {personagemAlvo.FalhasMorte}/3.");
            VerificarFimCombate();
            return acertoCritico ? ResultadoAtaque.AcertoCritico : ResultadoAtaque.Acerto;
        }

        // ── Rolagem de dano ───────────────────────────────────────────────────
        var rolagemDano = ehNecromante ? _motor.RolarExpressaoMaxima(dadoDano) : _motor.RolarExpressao(dadoDano);
        int danoBase = rolagemDano.Individuais.Sum();

        if (acertoCritico)
        {
            // Crítico: rola os dados de dano uma segunda vez e soma
            var rolagemExtra = ehNecromante ? _motor.RolarExpressaoMaxima(dadoDano) : _motor.RolarExpressao(dadoDano);
            danoBase += rolagemExtra.Individuais.Sum();
            Logar($"★ CRÍTICO! {atacante.Nome} acertou {alvo.Nome}!");
        }

        // INTEGRAÇÃO: Paralisado/Inconsciente = crítico automático em corpo a corpo
        if (!acertoCritico && EfeitosCondicao.ForcaCritico(alvo))
        {
            var rolagemExtra = ehNecromante ? _motor.RolarExpressaoMaxima(dadoDano) : _motor.RolarExpressao(dadoDano);
            danoBase += rolagemExtra.Individuais.Sum();
            Logar($"☆ CRÍTICO automático! {alvo.Nome} está paralisado/inconsciente!");
            acertoCritico = true;
        }

        int danoTotal = danoBase + modificadorDano;
        
        // INTEGRAÇÃO: Vulnerabilidade a dano Radiante e Arcano para Aberrações
        if (alvo is Monstro m && m.Tipo == "Aberração" && (tipoDano == TipoDano.Radiante || tipoDano == TipoDano.Arcano))
        {
            danoTotal *= 2;
            Logar($"💥 VULNERABILIDADE! O dano ({tipoDano}) foi dobrado na Aberração!");
        }

        danoTotal = Math.Max(0, danoTotal); // dano mínimo é 0

        alvo.ReceberDano(danoTotal, tipoDano);

        // D&D 5e: Quebra imediata se cair a 0 HP, ou teste de CON CD max(10, dano/2) se mantiver concentração
        if (alvo is Personagem pcAlvo && pcAlvo.FeiticoConcentracao != null)
        {
            if (!pcAlvo.EstaVivo || pcAlvo.EstaMorrendo)
            {
                Logar($"💔 {pcAlvo.Nome} caiu a 0 HP e perdeu a concentração em '{pcAlvo.FeiticoConcentracao.Nome}'!");
                pcAlvo.QuebrarConcentracao();
            }
            else if (danoTotal > 0)
            {
                int cd = Math.Max(10, danoTotal / 2);
                var rolagemConc = _motor.RolarD20(pcAlvo.ModConstituicao, $"Concentração - {pcAlvo.Nome}");
                if (rolagemConc.Total >= cd)
                {
                    Logar($"🧠 {pcAlvo.Nome} manteve a concentração ({rolagemConc.Total} vs CD {cd}).");
                }
                else
                {
                    Logar($"💔 {pcAlvo.Nome} perdeu a concentração em '{pcAlvo.FeiticoConcentracao.Nome}' ({rolagemConc.Total} vs CD {cd})!");
                    pcAlvo.QuebrarConcentracao();
                }
            }
        }

        Logar($"️⚔️ {atacante.Nome} → {alvo.Nome}: {danoTotal} de dano ({tipoDano})." +
              $" HP: {alvo.VidaAtual}/{alvo.VidaMaxima}");

        if (!alvo.EstaVivo)
            Logar($"☠ {alvo.Nome} foi derrotado!");

        VerificarFimCombate();

        return acertoCritico ? ResultadoAtaque.AcertoCritico : ResultadoAtaque.Acerto;
    }

    // ── Salvaguardas ──────────────────────────────────────────────────────────

    /// <summary>
    /// Resolve uma salvaguarda. Aplica falha automática por condição (FOR/DES) e
    /// integra modificadores de EfeitosCondicao.
    /// </summary>
    public bool ResolverSalvaguarda(ICriatura criatura, Atributo atributo, int CD)
    {
        // INTEGRAÇÃO: falha automática para certas condições
        if (EfeitosCondicao.FalhaAutomaticaSalvaguarda(criatura, atributo))
        {
            Logar($"💥 {criatura.Nome}: falha automática em salvaguarda de {atributo} (condição).");
            return false;
        }

        int mod = criatura is ITemAtributos a ? a.GetSalvaguarda(atributo) : 0;

        // INTEGRAÇÃO: desvantagem em testes por condição (envenenado, assustado, exausto)
        var rolagem = EfeitosCondicao.DesvantagemEmTestes(criatura)
            ? _motor.RolarComDesvantagem(mod, $"Salvaguarda {atributo} - {criatura.Nome}")
            : _motor.RolarD20(mod, $"Salvaguarda {atributo} - {criatura.Nome}");

        bool passou = rolagem.Total >= CD;
        Logar($"🎲 {criatura.Nome} salvaguarda {atributo}: {rolagem.Total} vs CD {CD} - {(passou ? "PASSOU" : "FALHOU")}.");
        return passou;
    }

    // ── Ação Bônus ────────────────────────────────────────────────────────────

    /// <summary>
    /// Usa uma ação bônus de monstro no turno atual.
    /// Retorna false se a ação bônus já foi usada neste turno.
    /// </summary>
    public ResultadoAtaque UsarAcaoBonus(
        EntradaIniciativa entrada,
        ICriatura alvo,
        AcaoMonstro acao)
    {
        if (entrada.AcaoBonusUsada)
        {
            Logar($"❌ {entrada.Criatura.Nome}: ação bônus já usada neste turno.");
            return ResultadoAtaque.Erro;
        }
        entrada.AcaoBonusUsada = true;
        Logar($"⚡ {entrada.Criatura.Nome} usa Ação Bônus: {acao.Nome}.");
        return ResolverAtaque(entrada.Criatura, alvo, acao.DadoDano, acao.BonusAtaque,
                              acao.ModificadorDano, acao.TipoDano);
    }

    // ── Reação: Ataque de Oportunidade ─────────────────────────────────────────

    /// <summary>
    /// Dispara quando um inimigo sai do alcance corpo a corpo.
    /// Consome a Reação do turno do atacante (uma por rodada).
    /// </summary>
    public ResultadoAtaque AtaqueDeOportunidade(
        EntradaIniciativa atacante,
        ICriatura alvo,
        AcaoMonstro ataqueCaC)
    {
        if (atacante.ReacaoUsada)
        {
            Logar($"❌ {atacante.Criatura.Nome}: reação já usada nesta rodada.");
            return ResultadoAtaque.Erro;
        }
        if (alvo.TemCondicao(CondicaoStatus.Invisivel))
        {
            Logar($"❌ {atacante.Criatura.Nome} não vê {alvo.Nome} para atacar de oportunidade.");
            return ResultadoAtaque.Erro;
        }

        atacante.ReacaoUsada = true;
        Logar($"🔰 ATAQUE DE OPORTUNIDADE: {atacante.Criatura.Nome} vs {alvo.Nome}!");
        return ResolverAtaque(atacante.Criatura, alvo, ataqueCaC.DadoDano,
                              ataqueCaC.BonusAtaque, ataqueCaC.ModificadorDano, ataqueCaC.TipoDano);
    }

    // ── Início de Turno ────────────────────────────────────────────────────────────

    /// <summary>
    /// Prepara o estado da criatura para o início do seu turno:
    /// reseta economia de ações e registra testes de morte se necessário.
    /// </summary>
    public void PrepararTurno(EntradaIniciativa entrada)
    {
        entrada.AcaoPrincipalUsada = false;
        entrada.AcaoBonusUsada     = false;
        entrada.JaAgiuNaRodada     = true; // FIX: marcar que a criatura está agindo nesta rodada

        // FIX: comparar por referência, não por valor de Iniciativa (evita reset duplo em empates)
        if (ReferenceEquals(entrada, _ordem[0]))
            foreach (var e in _ordem) e.ReacaoUsada = false;

        if (entrada.Criatura.EstaVivo)
        {
            if (entrada.Criatura.TemCondicao(CondicaoStatus.Envenenado))
            {
                int danoVeneno = _motor.RolarExpressao("1d6").Individuais.Sum();
                Logar($"🤢 {entrada.Criatura.Nome} sofre {danoVeneno} de dano de Veneno!");
                entrada.Criatura.ReceberDano(danoVeneno, TipoDano.Veneno);
                if (!entrada.Criatura.EstaVivo) Logar($"☠ {entrada.Criatura.Nome} sucumbiu ao veneno!");
            }
            if (entrada.Criatura.EstaVivo && entrada.Criatura.TemCondicao(CondicaoStatus.Sangrando))
            {
                int danoSangue = _motor.RolarExpressao("1d4").Individuais.Sum();
                Logar($"🩸 {entrada.Criatura.Nome} sofre {danoSangue} de dano de Sangramento!");
                entrada.Criatura.ReceberDano(danoSangue, TipoDano.Cortante);
                if (!entrada.Criatura.EstaVivo) Logar($"☠ {entrada.Criatura.Nome} sangrou até a morte!");
            }
        }

        if (entrada.Criatura is Personagem pc)
            pc.IniciarTurno();

        Logar($"▶ Turno de {entrada.Criatura.Nome} | HP: {entrada.Criatura.VidaAtual}/{entrada.Criatura.VidaMaxima}");
    }

    // ── Fim do Combate ────────────────────────────────────────────────────────

    private void VerificarFimCombate()
    {
        // Personagens mortos são os que têm EstaMorto = true (agonizando ainda são PCs ativos)
        bool algumJogadorAtivo = _ordem.Any(e => e.Criatura is Personagem && e.Criatura.EstaVivo);
        bool algumMonstroAtivo = _ordem.Any(e => e.Criatura is Monstro    && e.Criatura.EstaVivo);

        if (!algumJogadorAtivo)
        {
            EmCombate = false;
            Logar("💀 Todos os jogadores foram derrotados. Fim de combate.");
        }
        else if (!algumMonstroAtivo)
        {
            EmCombate = false;
            Logar("🏆 Todos os inimigos foram derrotados! Vitória!");
        }
    }

    public void EncerrarCombate()
    {
        EmCombate = false;
        Logar("🔚 Combate encerrado pelo Mestre.");
    }

    // ── Log ───────────────────────────────────────────────────────────────────

    private void Logar(string mensagem)
    {
        var log = new LogCombate(mensagem, _rodada, DateTime.UtcNow); // FIX: UtcNow para consistência
        AoLogar?.Invoke(log);
    }
}

// ── Value Objects ─────────────────────────────────────────────────────────────

public class EntradaIniciativa
{
    public required ICriatura Criatura { get; init; }
    public int Iniciativa { get; set; }
    public int ModDesempate { get; set; }
    public bool JaAgiuNaRodada { get; set; }

    // Economia de ações (por turno / por rodada)
    public bool AcaoPrincipalUsada { get; set; }
    public bool AcaoBonusUsada     { get; set; }
    public bool ReacaoUsada        { get; set; }
}

public record LogCombate(string Mensagem, int Rodada, DateTime Timestamp)
{
    public override string ToString() => $"[Rodada {Rodada}] {Mensagem}";
}
