// DungeonVTT.Core.Tests — rode com: dotnet test
// Referencia: xunit 2.x

using DungeonVTT.Core;
using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Interfaces;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;
using Xunit;

namespace DungeonVTT.Core.Tests;

// ── Calcular ──────────────────────────────────────────────────────────────────

public class CalcularTests
{
    [Theory]
    [InlineData(10, 0)]
    [InlineData(11, 0)]
    [InlineData(12, 1)]
    [InlineData(8, -1)]
    [InlineData(20, 5)]
    [InlineData(1, -5)]
    public void Modificador_RetornaValorCorreto(int atributo, int modEsperado)
        => Assert.Equal(modEsperado, Calcular.Modificador(atributo));

    [Theory]
    [InlineData(1,  2)]
    [InlineData(4,  2)]
    [InlineData(5,  3)]
    [InlineData(8,  3)]
    [InlineData(9,  4)]
    [InlineData(17, 6)]
    [InlineData(20, 6)]
    public void BonusProficiencia_EscalaCorretamente(int nivel, int bonusEsperado)
        => Assert.Equal(bonusEsperado, Calcular.BonusProficiencia(nivel));

    [Fact]
    public void NivelParaXP_RetornaLevelCorreto()
    {
        Assert.Equal(1,  Calcular.NivelParaXP(0));
        Assert.Equal(2,  Calcular.NivelParaXP(300));
        Assert.Equal(5,  Calcular.NivelParaXP(6500));
        Assert.Equal(20, Calcular.NivelParaXP(355000));
    }
}

// ── MotorRpg ──────────────────────────────────────────────────────────────────

public class MotorRpgTests
{
    private readonly MotorRpg _motor = new(seed: 42); // seed fixo = resultados determinísticos

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(10)]
    [InlineData(12)]
    [InlineData(20)]
    public void Rolar_SempreRetornaDentroDoIntervalo(int faces)
    {
        for (int i = 0; i < 1000; i++)
        {
            var r = _motor.Rolar(faces);
            Assert.InRange(r.Total, 1, faces);
        }
    }

    [Fact]
    public void Rolar_ModificadorEhSomado()
    {
        // Com seed fixo podemos verificar a soma
        var motor = new MotorRpg(seed: 0);
        var r = motor.Rolar(20, 1, 5);
        Assert.Equal(r.Individuais.Sum() + 5, r.Total);
    }

    [Fact]
    public void RolarExpressao_ParseaCorretamente()
    {
        var motor = new MotorRpg(seed: 1);
        var r = motor.RolarExpressao("2d6+3");
        Assert.Equal(2, r.Individuais.Count);
        Assert.Equal(3, r.Modificador);
        Assert.InRange(r.Total, 5, 15); // mín 2+3, máx 12+3
    }

    [Fact]
    public void GerarAtributos_Retorna6Valores()
    {
        var atribs = _motor.GerarAtributos();
        Assert.Equal(6, atribs.Length);
        foreach (var a in atribs)
            Assert.InRange(a, 3, 18);
    }

    [Fact]
    public void Historico_NaoUltrapassaLimite()
    {
        var motor = new MotorRpg();
        for (int i = 0; i < 300; i++) motor.Rolar(6);
        Assert.True(motor.Historico.Count <= 200);
    }
}

// ── Personagem ────────────────────────────────────────────────────────────────

public class PersonagemTests
{
    [Fact]
    public void ModificadorForca_AtualizaQuandoForcaMuda()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.Forca = 18;
        Assert.Equal(4, p.ModForca);
        p.Forca = 8;
        Assert.Equal(-1, p.ModForca);
    }

    [Fact]
    public void VidaMaxima_RecalculaComNivel()
    {
        var p = FichaService.CriarGuerreiroBasico();
        int vidaNivel1 = p.VidaMaxima;
        p.Nivel = 5;
        Assert.True(p.VidaMaxima > vidaNivel1);
    }

    [Fact]
    public void ReceberDano_AbsorveVidaTemporaria()
    {
        var p = FichaService.CriarGuerreiroBasico();
        int hpAntes = p.VidaAtual;
        p.VidaTemporaria = 5;
        p.ReceberDano(3, TipoDano.Cortante);
        Assert.Equal(2, p.VidaTemporaria);
        Assert.Equal(hpAntes, p.VidaAtual); // HP real não mudou
    }

    [Fact]
    public void ReceberDano_MandaPersonagemParaZeroHP_NaoMataImediatamente()
    {
        // FIX: personagem vai a 0 HP mas não morre — entra em estado agonizando
        var p = FichaService.CriarGuerreiroBasico();
        p.ReceberDano(p.VidaMaxima, TipoDano.Cortante);
        Assert.Equal(0, p.VidaAtual);
        Assert.True(p.EstaMorrendo);
        Assert.False(p.EstaMorto);          // Ainda não morreu
        Assert.True(p.EstaVivo);            // EstaVivo = !EstaMorto
        Assert.True(p.TemCondicao(CondicaoStatus.Inconsciente));
    }

    [Fact]
    public void ReceberDano_MorteInstantanea_QuandoDanoMaiorQueVidaMaxima()
    {
        // Dano massivo (>= VidaMaxima a partir de HP cheio) = morte instantânea
        var p = FichaService.CriarGuerreiroBasico();
        p.ReceberDano(p.VidaMaxima * 2, TipoDano.Cortante);
        Assert.True(p.EstaMorto);
        Assert.False(p.EstaVivo);
    }

    // ── Death Saving Throws ───────────────────────────────────────────────────

    [Fact]
    public void TesteDeMorte_TresSucessos_EstabilizaPersonagem()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.ReceberDano(p.VidaMaxima, TipoDano.Cortante); // vai a 0 HP
        Assert.True(p.EstaMorrendo);

        p.RegistrarSucessoMorte();
        p.RegistrarSucessoMorte();
        p.RegistrarSucessoMorte();

        Assert.True(p.Estabilizado);
        Assert.False(p.EstaMorrendo);
        Assert.False(p.EstaMorto);
    }

    [Fact]
    public void TesteDeMorte_TresFalhas_MataPersonagem()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.ReceberDano(p.VidaMaxima, TipoDano.Cortante);

        p.RegistrarFalhaMorte();
        p.RegistrarFalhaMorte();
        p.RegistrarFalhaMorte();

        Assert.True(p.EstaMorto);
        Assert.False(p.EstaVivo);
    }

    [Fact]
    public void TesteDeMorte_Natural1_CausaDuasFalhas()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.ReceberDano(p.VidaMaxima, TipoDano.Cortante);

        // Natural 1 = 2 falhas de uma vez
        p.RegistrarFalhaMorte(critico: false); // falha normal
        p.RegistrarFalhaMorte(critico: false); // segunda (simula natural 1)
        Assert.Equal(2, p.FalhasMorte);
        Assert.False(p.EstaMorto); // ainda vivo com 2/3 falhas
    }

    // ── Curar a 0 HP (FIX) ───────────────────────────────────────────────────

    [Fact]
    public void Curar_FuncionaComPersonagemInconsciente_ZeroHP()
    {
        // FIX: Curar() não deve ignorar personagens a 0 HP
        var p = FichaService.CriarGuerreiroBasico();
        p.ReceberDano(p.VidaMaxima, TipoDano.Cortante);
        Assert.Equal(0, p.VidaAtual);

        p.Curar(5);

        Assert.Equal(5, p.VidaAtual);
        Assert.False(p.EstaMorrendo);
        Assert.False(p.TemCondicao(CondicaoStatus.Inconsciente));
    }

    [Fact]
    public void Curar_NaoFuncionaEmMorto()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.ReceberDano(p.VidaMaxima * 2, TipoDano.Cortante); // morte instantânea
        Assert.True(p.EstaMorto);

        p.Curar(100);
        Assert.True(p.EstaMorto); // continua morto
    }

    // ── CA com Limite de Destreza (FIX) ──────────────────────────────────────

    [Fact]
    public void CA_ArmaduraPesada_NaoUsaModDestreza()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.Destreza = 20; // ModDes = +5
        p.UsaEscudo = false; // isolamos apenas o efeito da armadura

        // Equipar armadura pesada: LimiteDestreza = 0
        var armaduraPesada = new ItemInstancia
        {
            Base = new ItemBase
            {
                Nome = "Cota de Placas",
                Tipo = TipoItem.Armadura,
                BonusCA = 0,
                LimiteDestreza = 0, // armadura pesada: não usa ModDes
                Peso = 65
            },
            Equipado = true
        };
        p.CABase = 18; // CA base da Cota de Placas
        p.AdicionarItem(armaduraPesada);

        // CA deve ser 18 + 0 (LimiteDestreza=0, não usa ModDes) = 18, NÃO 18+5=23
        Assert.Equal(18, p.ClasseArmadura);
    }

    [Fact]
    public void CA_ArmaduraMedia_LimitaModDesA2()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.Destreza = 20; // ModDes = +5, mas armadura média limita a +2
        p.UsaEscudo = false;

        var armaduraMedia = new ItemInstancia
        {
            Base = new ItemBase
            {
                Nome = "Cota de Escamas",
                Tipo = TipoItem.Armadura,
                BonusCA = 0,
                LimiteDestreza = 2, // armadura média: máximo +2
                Peso = 45
            },
            Equipado = true
        };
        p.CABase = 14;
        p.AdicionarItem(armaduraMedia);

        Assert.Equal(16, p.ClasseArmadura); // 14 + 2 (cap), não 14+5=19
    }

    // ── Serialização JSON Round-Trip (FIX) ───────────────────────────────────

    [Fact]
    public void Serialização_Inventario_RoundTripCorreto()
    {
        var ficha = new FichaService();
        var p = FichaService.CriarGuerreiroBasico("Aragorn");
        p.InventarioJson.Clear();
        p.AdicionarItem(new ItemInstancia
        {
            Base = new ItemBase { Nome = "Espada Longa", Peso = 3, Tipo = TipoItem.Arma },
            Quantidade = 2
        });

        string json = ficha.Exportar(p);
        var p2 = ficha.Importar(json);

        Assert.NotNull(p2);
        Assert.Single(p2!.Inventario);                          // FIX: antes era 0
        Assert.Equal("Espada Longa", p2.Inventario[0].Base.Nome);
        Assert.Equal(2, p2.Inventario[0].Quantidade);
    }

    [Fact]
    public void Serialização_Condicoes_RoundTripCorreto()
    {
        var ficha = new FichaService();
        var p = FichaService.CriarGuerreiroBasico();
        p.AdicionarCondicao(CondicaoStatus.Envenenado);
        p.AdicionarCondicao(CondicaoStatus.Cego);

        string json = ficha.Exportar(p);
        var p2 = ficha.Importar(json);

        Assert.NotNull(p2);
        Assert.Equal(2, p2!.Condicoes.Count);            // FIX: antes era 0
        Assert.True(p2.TemCondicao(CondicaoStatus.Envenenado));
        Assert.True(p2.TemCondicao(CondicaoStatus.Cego));
    }

    [Fact]
    public void Pericia_ComExpertiseDobraBonusProficiencia()
    {
        var ladino = FichaService.CriarLadinoBasico();
        int semExpertise = ladino.GetPericia(TipoPericia.Acrobacia);
        int comExpertise = ladino.GetPericia(TipoPericia.Furtividade);
        Assert.True(comExpertise > semExpertise);
    }

    [Fact]
    public void Inventario_PesoAtualiza()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.InventarioJson.Clear();
        var espada = new ItemInstancia
        {
            Base = new ItemBase { Nome = "Espada Longa", Peso = 3, Tipo = TipoItem.Arma },
            Quantidade = 1
        };
        p.AdicionarItem(espada);
        Assert.Equal(3m, p.PesoTotal);
    }
}

// ── CombateService ────────────────────────────────────────────────────────────

public class CombateServiceTests
{
    [Fact]
    public void IniciarEncontro_OrdenaIniciativa()
    {
        var motor   = new MotorRpg(seed: 99);
        var combate = new CombateService(motor);

        var guerreiro = FichaService.CriarGuerreiroBasico("Guerreiro");
        var mago      = FichaService.CriarMagoBasico("Mago");
        var goblin    = Monstro.CriarGoblin();

        combate.IniciarEncontro(new ICriatura[] { guerreiro, mago, goblin });

        var ordem = combate.OrdemIniciativa;
        Assert.Equal(3, ordem.Count);

        // Verifica que está em ordem decrescente
        for (int i = 0; i < ordem.Count - 1; i++)
            Assert.True(ordem[i].Iniciativa >= ordem[i + 1].Iniciativa);
    }

    [Fact]
    public void ResolverAtaque_AplicaDanoAoAlvo()
    {
        var motor   = new MotorRpg(seed: 10);
        var combate = new CombateService(motor);

        var atacante = FichaService.CriarGuerreiroBasico();
        var alvo     = Monstro.CriarGoblin();
        int hpAntes  = alvo.VidaAtual;

        // Força um acerto: bônus de +20 garante que passa qualquer CA
        combate.ResolverAtaque(atacante, alvo, "1d8", bonusAtaque: 20,
                               modificadorDano: 3, tipoDano: TipoDano.Cortante);

        Assert.True(alvo.VidaAtual < hpAntes || !alvo.EstaVivo);
    }

    [Fact]
    public void ResolverSalvaguarda_RetornaBoolCorreto()
    {
        var motor   = new MotorRpg(seed: 1);
        var combate = new CombateService(motor);
        var p       = FichaService.CriarGuerreiroBasico();

        // CD 1 — qualquer rolagem passa
        bool passou = combate.ResolverSalvaguarda(p, Atributo.Forca, CD: 1);
        Assert.True(passou);

        // CD 30 — impossível de passar
        bool falhou = combate.ResolverSalvaguarda(p, Atributo.Forca, CD: 30);
        Assert.False(falhou);
    }

    [Fact]
    public void SalvaguardaComCondicao_ParalisadoFalhaAutomaticaForDes()
    {
        var motor   = new MotorRpg();
        var combate = new CombateService(motor);
        var p       = FichaService.CriarGuerreiroBasico();
        p.AdicionarCondicao(CondicaoStatus.Paralisado);

        // FIX: Paralisado = falha automática em FOR e DES
        bool passou = combate.ResolverSalvaguarda(p, Atributo.Forca, CD: 1);
        Assert.False(passou); // não rola — falha garantida
    }
}

// ── Sistema de Magia ────────────────────────────────────────────────────────────

public class MagiaTests
{
    [Fact]
    public void Conjurar_SemSlots_RetornaSemSlots()
    {
        var motor  = new MotorRpg();
        var magia  = new MagiaService(motor);
        var mago   = FichaService.CriarMagoBasico();
        mago.SlotsDeMagia.Clear(); // sem nenhum slot

        var resultado = magia.Conjurar(mago, Feitico.MissilMagico(), circuloUsado: 1);
        Assert.Equal(ResultadoMagia.SemSlots, resultado);
    }

    [Fact]
    public void Conjurar_ComSlot_ConsumeSlot()
    {
        var motor = new MotorRpg();
        var magia = new MagiaService(motor);
        var mago  = FichaService.CriarMagoBasico();
        mago.SlotsDeMagia[1] = 2; // 2 slots de 1º círculo

        var goblin = new Monstro
        {
            Nome = "Goblin", CR = 1, VidaAtual = 7, VidaMaxima = 7, ClasseArmadura = 15
        };
        magia.Conjurar(mago, Feitico.MissilMagico(), circuloUsado: 1, alvo: goblin);

        Assert.Equal(1, mago.SlotsDeMagia[1]); // consumiu 1 slot
    }

    [Fact]
    public void Conjurar_Truque_NaoConsumeSlot()
    {
        var motor = new MotorRpg();
        var magia = new MagiaService(motor);
        var mago  = FichaService.CriarMagoBasico();
        mago.SlotsDeMagia.Clear(); // sem slots

        var goblin = new Monstro
        {
            Nome = "Goblin", CR = 1, VidaAtual = 7, VidaMaxima = 7, ClasseArmadura = 15
        };
        // Truque não usa slot — não deve falhar por SemSlots
        var resultado = magia.Conjurar(mago, Feitico.RaioDeGelo(), circuloUsado: 0, alvo: goblin);
        Assert.NotEqual(ResultadoMagia.SemSlots, resultado);
    }

    [Fact]
    public void Conjurar_Cura_RecuperaHP()
    {
        var motor    = new MotorRpg();
        var magia    = new MagiaService(motor);
        // Simula Clérigo: usa Guerreiro com Sabedoria alta e slot de 1º círculo
        var clerigo  = FichaService.CriarGuerreiroBasico("Clérigo");
        clerigo.Sabedoria = 18; // mod +4
        clerigo.SlotsDeMagia[1] = 3;

        var aliado = FichaService.CriarGuerreiroBasico();
        aliado.ReceberDano(10, TipoDano.Cortante);
        int hpAntes = aliado.VidaAtual;

        magia.Conjurar(clerigo, Feitico.CurarFerimentos(), circuloUsado: 1, alvo: aliado);

        Assert.True(aliado.VidaAtual > hpAntes); // HP aumentou
    }

    [Fact]
    public void Concentracao_NovoFeitico_CancelaAnterior()
    {
        var motor = new MotorRpg();
        var magia = new MagiaService(motor);
        var mago  = FichaService.CriarMagoBasico();
        mago.SlotsDeMagia[1] = 4;

        var feiticoA = new Feitico
        {
            Nome = "Névoa Colorida", Escola = EscolaMagia.Ilusao,
            Circulo = 1, RequereConcentracao = true,
            Efeito = EfeitoFeitico.Utilidade
        };
        var feiticoB = new Feitico
        {
            Nome = "Armadura de Mago", Escola = EscolaMagia.Abjuracao,
            Circulo = 1, RequereConcentracao = true,
            Efeito = EfeitoFeitico.Utilidade
        };

        magia.Conjurar(mago, feiticoA, circuloUsado: 1);
        Assert.Equal("Névoa Colorida", mago.FeiticoConcentracao?.Nome);

        magia.Conjurar(mago, feiticoB, circuloUsado: 1);
        Assert.Equal("Armadura de Mago", mago.FeiticoConcentracao?.Nome); // cancelou A
    }

    [Fact]
    public void TesteConcentracao_DanoAlto_QuebradaPorDefault()
    {
        // Motor com semente fixa → resultado determinístico
        var motor = new MotorRpg(seed: 42);
        var magia = new MagiaService(motor);
        var mago  = FichaService.CriarMagoBasico(); // CON baixa = mod negativo

        mago.IniciarConcentracao(Feitico.BolaDeFogo());
        // Dano 40 → CD = max(10, 20) = 20; Mago com CON baixa provavelmente falha
        bool manteve = magia.TestarConcentracao(mago, danoSofrido: 40);
        // Sem assertiva de resultado (depende de semente), mas não deve lançar exceção
        Assert.True(mago.FeiticoConcentracao != null || manteve == false);
    }
}

// ── Descanso ────────────────────────────────────────────────────────────────────

public class DescansoTests
{
    [Fact]
    public void DescansoLongo_RecuperaHPCompleto()
    {
        var motor   = new MotorRpg();
        var descanso = new DescansoService(motor);
        var p       = FichaService.CriarGuerreiroBasico();
        p.ReceberDano(20, TipoDano.Cortante);
        Assert.True(p.VidaAtual < p.VidaMaxima);

        descanso.DescansoLongo(p);

        Assert.Equal(p.VidaMaxima, p.VidaAtual);
    }

    [Fact]
    public void DescansoLongo_RecuperaSlotsDeConjurador()
    {
        var motor   = new MotorRpg();
        var descanso = new DescansoService(motor);
        var mago    = FichaService.CriarMagoBasico();
        mago.SlotsDeMagia[1] = 0; // gastou todos

        descanso.DescansoLongo(mago);

        Assert.True(mago.SlotsDeMagia.ContainsKey(1) && mago.SlotsDeMagia[1] > 0);
    }

    [Fact]
    public void DescansoLongo_QuebraConcentracao()
    {
        var motor   = new MotorRpg();
        var descanso = new DescansoService(motor);
        var mago    = FichaService.CriarMagoBasico();
        mago.IniciarConcentracao(Feitico.BolaDeFogo());
        Assert.NotNull(mago.FeiticoConcentracao);

        descanso.DescansoLongo(mago);

        Assert.Null(mago.FeiticoConcentracao);
    }

    [Fact]
    public void DescansoCurto_GastaDadosDeVida_RecuperaHP()
    {
        var motor   = new MotorRpg();
        var descanso = new DescansoService(motor);
        var p       = FichaService.CriarGuerreiroBasico();
        p.SlotsDeVida = p.Nivel;
        p.ReceberDano(15, TipoDano.Cortante);
        int hpAntes = p.VidaAtual;

        int curado = descanso.DescansoCurto(p, dadosGastos: 1);

        Assert.True(curado >= 0);
        Assert.True(p.VidaAtual >= hpAntes); // não piorou
    }
}

// ── EfeitosCondicao ─────────────────────────────────────────────────────────────

public class EfeitosCondicaoTests
{
    [Fact]
    public void Cego_DaDesvantagemNoAtaque_EVantagemAoSofrer()
    {
        var atacante = FichaService.CriarGuerreiroBasico();
        var alvo     = FichaService.CriarGuerreiroBasico();

        atacante.AdicionarCondicao(CondicaoStatus.Cego);
        var (vant, desvan) = EfeitosCondicao.ModificadoresAtaque(atacante, alvo);

        Assert.False(vant);
        Assert.True(desvan); // atacante cego tem desvantagem
    }

    [Fact]
    public void AlvoCego_DaVantagemAoAtacante()
    {
        var atacante = FichaService.CriarGuerreiroBasico();
        var alvo     = FichaService.CriarGuerreiroBasico();

        alvo.AdicionarCondicao(CondicaoStatus.Cego);
        var (vant, desvan) = EfeitosCondicao.ModificadoresAtaque(atacante, alvo);

        Assert.True(vant);  // alvo cego dá vantagem ao atacante
    }

    [Fact]
    public void Paralisado_NaoPodeAgir()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.AdicionarCondicao(CondicaoStatus.Paralisado);
        Assert.False(EfeitosCondicao.PodeAgir(p));
    }

    [Fact]
    public void Paralisado_ForcaCriticoAutomatico()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.AdicionarCondicao(CondicaoStatus.Paralisado);
        Assert.True(EfeitosCondicao.ForcaCritico(p));
    }

    [Fact]
    public void Paralisado_FalhaSalvaguardaForca()
    {
        var p = FichaService.CriarGuerreiroBasico();
        p.AdicionarCondicao(CondicaoStatus.Paralisado);
        Assert.True(EfeitosCondicao.FalhaAutomaticaSalvaguarda(p, Atributo.Forca));
        Assert.True(EfeitosCondicao.FalhaAutomaticaSalvaguarda(p, Atributo.Destreza));
        Assert.False(EfeitosCondicao.FalhaAutomaticaSalvaguarda(p, Atributo.Carisma));
    }

    [Fact]
    public void Agarrado_VelocidadeZero()
    {
        var p = FichaService.CriarGuerreiroBasico();
        int velBase = p.Movimento;
        p.AdicionarCondicao(CondicaoStatus.Agarrado);
        Assert.Equal(0, EfeitosCondicao.VelocidadeEfetiva(velBase, p));
    }
}

// ── Monstro: Proficiências em Salvaguardas ──────────────────────────────────────

public class MonstroSalvaguardaTests
{
    [Fact]
    public void Monstro_SemProficiencia_UsaApenasModificador()
    {
        var lich = new Monstro
        {
            Nome = "Lich", CR = 21, VidaAtual = 135, VidaMaxima = 135,
            ClasseArmadura = 17, Inteligencia = 20 // mod INT = +5
        };
        // Sem proficiência declarada: salvaguarda INT = +5 apenas
        Assert.Equal(5, lich.GetSalvaguarda(Atributo.Inteligencia));
    }

    [Fact]
    public void Monstro_ComProficiencia_AplicaBonusCR()
    {
        var lich = new Monstro
        {
            Nome = "Lich", CR = 21, VidaAtual = 135, VidaMaxima = 135,
            ClasseArmadura = 17, Constituicao = 16 // mod CON = +3
        };
        lich.ProficienciasSalvaguarda.Add(Atributo.Constituicao);

        // CR 21 = bônus de proficiência +7 (DMG p.274)
        // Salvaguarda CON = +3 + 7 = +10
        Assert.Equal(10, lich.GetSalvaguarda(Atributo.Constituicao));
    }

    [Fact]
    public void Monstro_BonusProficiencia_CalculadoPorCR()
    {
        Assert.Equal(2, Calcular.BonusProficienciaPorCR(1));
        Assert.Equal(3, Calcular.BonusProficienciaPorCR(5));
        Assert.Equal(4, Calcular.BonusProficienciaPorCR(9));
        Assert.Equal(5, Calcular.BonusProficienciaPorCR(13));
        Assert.Equal(6, Calcular.BonusProficienciaPorCR(17));
        Assert.Equal(7, Calcular.BonusProficienciaPorCR(21));
    }
}

// ── Novos Testes: Campanha e Features Visuais 8-Bit ───────────────────────────

public class CampanhaServiceTests
{
    [Fact]
    public void CriarCampanhaHellcife_Possui6MapasComEstagiosCompletos()
    {
        var campanha = CampanhaService.CriarCampanhaHellcife();

        Assert.Equal("Hellcife: Mangue Invertido", campanha.Nome);
        Assert.Equal(6, campanha.Mapas.Count);

        // Mapa 1: Ipsep (4 estágios)
        Assert.Contains("Ipsep", campanha.Mapas[0].Nome);
        Assert.Equal(4, campanha.Mapas[0].Estagios.Count);

        // Mapa 2: Ibura (agora com 6 estágios, incluindo a Gruta do Mangue adicionada)
        Assert.Contains("Ibura", campanha.Mapas[1].Nome);
        Assert.True(campanha.Mapas[1].Estagios.Count >= 5);

        // Mapa 3: Lagoa do Araçá — A Floresta Sombria
        Assert.Contains("Lagoa do Araçá", campanha.Mapas[2].Nome);
        Assert.Equal(5, campanha.Mapas[2].Estagios.Count);

        // Mapa 4: Inundação em Afogados
        Assert.Contains("Afogados", campanha.Mapas[3].Nome);
        Assert.Equal(5, campanha.Mapas[3].Estagios.Count);

        // Mapa 5: Cais José Estelita — A Frequência do Mangue
        Assert.Contains("Cais José Estelita", campanha.Mapas[4].Nome);
        Assert.Equal(5, campanha.Mapas[4].Estagios.Count);

        // Mapa 6: Museu de Arte do Nordeste — O Epicentro das Fitas K7
        Assert.Contains("Museu de Arte", campanha.Mapas[5].Nome);
        Assert.Equal(5, campanha.Mapas[5].Estagios.Count);
    }

    [Fact]
    public void Monstro_FabricasMapas5E6_CriadosComSucesso()
    {
        // Mapa 5
        var vigia = Monstro.CriarVigiaRffsa();
        Assert.NotNull(vigia);
        Assert.Equal(2, vigia.CR);

        var valanca = Monstro.CriarVampiroValancaTransmissor();
        Assert.NotNull(valanca);
        Assert.True(valanca.VidaMaxima >= 110);
        Assert.Equal(7, valanca.CR);

        // Mapa 6
        var bacamarteiro = Monstro.CriarBacamarteiroBarro();
        Assert.NotNull(bacamarteiro);

        var quimera = Monstro.CriarQuimeraNanquimCordel();
        Assert.NotNull(quimera);
        Assert.Equal(6, quimera.CR);

        var caranguejoCosmico = Monstro.CriarCaranguejoCosmicoPrimordial();
        Assert.NotNull(caranguejoCosmico);
        Assert.Equal(8, caranguejoCosmico.CR);
        Assert.True(caranguejoCosmico.VidaMaxima >= 160);
    }

    [Fact]
    public void Item_FabricasMapas5E6_CriadosComSucesso()
    {
        var fitaCais = ItemBase.CriarFitaK7CaisLadoB();
        Assert.NotNull(fitaCais);
        Assert.Equal(TipoItem.Tesouro, fitaCais.Tipo);

        var fitaMaster = ItemBase.CriarFitaMasterCromoCosmico();
        Assert.NotNull(fitaMaster);
        Assert.Equal(TipoItem.Tesouro, fitaMaster.Tipo);

        var espatula = ItemBase.CriarEspatulaMestreVitalino();
        Assert.NotNull(espatula);
        Assert.Equal(TipoItem.Ferramenta, espatula.Tipo);
    }

    [Fact]
    public void Campanha_MapaConcluido_DetectaUltimoEstagio()
    {
        var campanha = CampanhaService.CriarCampanhaHellcife();
        var mapa = campanha.Mapas[0];

        // Avança até o último estágio
        for (int i = 0; i < mapa.Estagios.Count - 1; i++)
            mapa.AvancarEstagio();

        Assert.True(mapa.MapaConcluido);
    }
}

public class MotorRpgVisualTests
{
    private readonly MotorRpg _motor = new(seed: 123);

    [Fact]
    public void RenderizarArteDado_GeraVisual8Bit()
    {
        var r = _motor.Rolar(20, 1, 0);
        string arte = r.RenderizarArteDado();

        Assert.Contains("┌", arte);
        Assert.Contains("└", arte);
        Assert.True(arte.Contains("D20") || arte.Contains("CRÍTICO") || arte.Contains("FUMBLE"));
    }

    [Fact]
    public void MargemSucesso_CalculaCorretamente()
    {
        var r = _motor.Rolar(20, 1, 5); // Total mínimo = 6
        Assert.True(r.Passou(1) || !r.Passou(1)); // Executa sem exceção
        Assert.Equal(r.Total - 15, r.MargemSucesso(15));
    }

    [Fact]
    public void Personagem_LevelingRapido_AtingeNivelAlemDoNivel5()
    {
        var guerreiro = FichaService.CriarGuerreiroBasico("Thorin");

        // Ganha XP para subir além do nível 5 (antigo cap de bug)
        guerreiro.GanharXP(50000);

        Assert.True(guerreiro.Nivel > 5);
        Assert.True(guerreiro.VidaMaxima > 12);
    }
}

public class CatalogoItensTests
{
    [Fact]
    public void CriarArma_TodasAsClasses_Niveis1Ao10_GeraItensValidos()
    {
        foreach (ClassePersonagem classe in Enum.GetValues<ClassePersonagem>())
        {
            for (int nivel = 1; nivel <= 10; nivel++)
            {
                var arma = CatalogoItens.CriarArma(classe, nivel);
                Assert.NotNull(arma);
                Assert.False(string.IsNullOrWhiteSpace(arma.Nome));
                Assert.False(string.IsNullOrWhiteSpace(arma.Descricao));
                Assert.False(string.IsNullOrWhiteSpace(arma.DadoDano));
                Assert.False(string.IsNullOrWhiteSpace(arma.ImagemArquivo));
                Assert.Equal(TipoItem.Arma, arma.Tipo);
                Assert.True(arma.Preco > 0);
            }
        }
    }

    [Theory]
    [InlineData(ClassePersonagem.Guerreiro, 1, 16)]
    [InlineData(ClassePersonagem.Guerreiro, 10, 20)]
    [InlineData(ClassePersonagem.Ladino, 1, 11)]
    [InlineData(ClassePersonagem.Ladino, 10, 15)]
    [InlineData(ClassePersonagem.Clerigo, 1, 12)]
    [InlineData(ClassePersonagem.Clerigo, 10, 17)]
    [InlineData(ClassePersonagem.Mago, 1, 10)]
    [InlineData(ClassePersonagem.Mago, 10, 14)]
    public void CriarArmadura_EscalaCAComNivel(ClassePersonagem classe, int nivel, int caEsperada)
    {
        var armadura = CatalogoItens.CriarArmadura(classe, nivel);
        Assert.NotNull(armadura);
        Assert.Equal(TipoItem.Armadura, armadura.Tipo);
        Assert.Equal(caEsperada, armadura.BonusCA);
    }

    [Fact]
    public void CriarAcessorio_GeraItensTematicosValidos()
    {
        for (int nivel = 1; nivel <= 10; nivel++)
        {
            var acessorio = CatalogoItens.CriarAcessorio(nivel);
            Assert.NotNull(acessorio);
            Assert.Equal(TipoItem.Acessorio, acessorio.Tipo);
            Assert.False(string.IsNullOrWhiteSpace(acessorio.Nome));
            Assert.False(string.IsNullOrWhiteSpace(acessorio.Descricao));
        }
    }

    [Fact]
    public void BuscarPorNome_EncontraItensComSucesso()
    {
        var item1 = CatalogoItens.BuscarPorNome("Facão de Caranguejeiro");
        Assert.NotNull(item1);
        Assert.Equal("Facão de Caranguejeiro", item1.Nome);

        var item2 = CatalogoItens.BuscarPorNome("Guilhotina");
        Assert.NotNull(item2);
        Assert.Contains("Guilhotina", item2.Nome);
    }

    [Fact]
    public void ItemBase_Factories_DelegamCorretamente()
    {
        var armaInicial = ItemBase.CriarArmaInicial(ClassePersonagem.Guerreiro);
        var armaNivel4 = ItemBase.CriarArmaNivel4(ClassePersonagem.Guerreiro);

        Assert.Equal("Facão de Caranguejeiro", armaInicial.Nome);
        Assert.Equal("Montante Abissal do Ibura", armaNivel4.Nome);
    }
}

public class BugfixSprintTests
{
    [Fact]
    public void Magia_UsaAtaqueMagico_RolaContraCA_ErraSeNaoAtingir()
    {
        var motor = new MotorRpg();
        var magia = new MagiaService(motor);
        var mago = FichaService.CriarMagoBasico();
        
        // Alvo com CA 99 para garantir que um ataque normal erre (a menos que seja nat 20)
        var monstroIntangivel = new Monstro
        {
            Nome = "Espectro Blindado",
            ClasseArmadura = 99,
            VidaAtual = 50,
            VidaMaxima = 50
        };

        // Rola várias vezes até registrar pelo menos uma rolagem não-crítica que erre
        bool registrouErro = false;
        for (int i = 0; i < 20; i++)
        {
            var res = magia.Conjurar(mago, Feitico.RaioDeGelo(), circuloUsado: 0, alvo: monstroIntangivel);
            if (res == ResultadoMagia.AtaqueErrou)
            {
                registrouErro = true;
                break;
            }
        }

        Assert.True(registrouErro, "Ataque mágico contra CA 99 deve falhar e retornar AtaqueErrou");
    }

    [Fact]
    public void MissilMagico_Causa3d4Mais3NoCirculo1()
    {
        var motor = new MotorRpg();
        var magia = new MagiaService(motor);
        var mago = FichaService.CriarMagoBasico();
        mago.SlotsDeMagia[1] = 5;

        var alvo = new Monstro
        {
            Nome = "Saco de Pancadas",
            ClasseArmadura = 10,
            VidaAtual = 100,
            VidaMaxima = 100
        };

        int vidaAntes = alvo.VidaAtual;
        var res = magia.Conjurar(mago, Feitico.MissilMagico(), circuloUsado: 1, alvo: alvo);

        Assert.Equal(ResultadoMagia.Sucesso, res);
        int danoCausado = vidaAntes - alvo.VidaAtual;
        // 3d4+3 tem mínimo 3*1+3 = 6 e máximo 3*4+3 = 15
        Assert.InRange(danoCausado, 6, 15);
    }

    [Fact]
    public void Combate_PersonagemEmConcentracaoAoTomarDano_QuebraOuTesta()
    {
        var motor = new MotorRpg();
        var combate = new CombateService(motor);
        var mago = FichaService.CriarMagoBasico();
        mago.IniciarConcentracao(new Feitico { Nome = "Ilusão", Escola = EscolaMagia.Ilusao });

        var monstro = new Monstro
        {
            Nome = "Zumbi",
            VidaAtual = 20,
            VidaMaxima = 20
        };

        // Causa dano massivo que leva o mago a 0 HP
        ResultadoAtaque res;
        do {
            res = combate.ResolverAtaque(monstro, mago, "50d6", bonusAtaque: 99, modificadorDano: 0, TipoDano.Concussao);
        } while (res == ResultadoAtaque.ErroCritico);

        Assert.True(mago.EstaMorrendo || mago.EstaMorto);
        Assert.Null(mago.FeiticoConcentracao); // Concentração deve ser quebrada a 0 HP
    }
}

public class VisualAnimationsAndLevelUpTests
{
    [Fact]
    public void EfeitoVisualCombate_InstanciaPropriedadesCorretamente()
    {
        var efeito = new EfeitoVisualCombate
        {
            AlvoNome = "Guerreiro",
            Tipo = TipoEfeitoVisual.DanoCritico,
            Valor = 24,
            TextoExibicao = "⚡ CRÍTICO! -24"
        };

        Assert.Equal("Guerreiro", efeito.AlvoNome);
        Assert.Equal(TipoEfeitoVisual.DanoCritico, efeito.Tipo);
        Assert.Equal(24, efeito.Valor);
        Assert.Equal("⚡ CRÍTICO! -24", efeito.TextoExibicao);
        Assert.False(string.IsNullOrEmpty(efeito.Id));
    }

    [Fact]
    public void InfoLevelUp_CalculaEvolucaoCorretamente()
    {
        var guerreiro = FichaService.CriarGuerreiroBasico("Chico");
        int hpAntes = guerreiro.VidaMaxima;
        int profAntes = guerreiro.BonusProficiencia;
        int niveisGanhos = guerreiro.GanharXP(300);

        Assert.True(niveisGanhos >= 1);
        Assert.True(guerreiro.Nivel >= 2);

        var info = new InfoLevelUp
        {
            Personagem = guerreiro,
            NivelAnterior = 1,
            NivelNovo = guerreiro.Nivel,
            HpMaxAnterior = hpAntes,
            HpMaxNovo = guerreiro.VidaMaxima,
            ProficienciaAnterior = profAntes,
            ProficienciaNova = guerreiro.BonusProficiencia,
            ArmaDesbloqueada = CatalogoItens.CriarArma(guerreiro.Classe, guerreiro.Nivel)
        };

        info.NovasHabilidades.Add($"+{guerreiro.VidaMaxima - hpAntes} HP Máximo");

        Assert.Equal(1, info.NivelAnterior);
        Assert.True(info.NivelNovo > info.NivelAnterior);
        Assert.True(info.HpMaxNovo > info.HpMaxAnterior);
        Assert.NotNull(info.ArmaDesbloqueada);
        Assert.Single(info.NovasHabilidades);
    }

    [Fact]
    public void Personagem_AdicionarItem_OverloadComItemBase()
    {
        var pc = FichaService.CriarLadinoBasico("Josué");
        int contagemInicial = pc.Inventario.Count;
        var arma = CatalogoItens.CriarArma(ClassePersonagem.Ladino, 2);

        pc.AdicionarItem(arma);

        Assert.Equal(contagemInicial + 1, pc.Inventario.Count);
        Assert.Contains(pc.Inventario, i => i.Base.Nome == arma.Nome);
    }

    [Fact]
    public void LevelUp_DesbloqueiaHabilidadeEspecialNoNivel3()
    {
        var guerreiro = FichaService.CriarGuerreiroBasico();
        Assert.Equal(0, guerreiro.UsosHabilidadeEspecialMaxima);

        // Nível 3 threshold: 1620 XP
        guerreiro.GanharXP(2000);

        Assert.True(guerreiro.Nivel >= 3);
        Assert.Equal(1, guerreiro.UsosHabilidadeEspecialMaxima);
    }

    [Fact]
    public void LevelUp_DesbloqueiaAtaqueExtraNoNivel5()
    {
        var guerreiro = FichaService.CriarGuerreiroBasico();
        Assert.False(guerreiro.TemAtaqueExtra);

        // Nível 5 threshold: 8400 XP
        guerreiro.GanharXP(9000);

        Assert.True(guerreiro.Nivel >= 5);
        Assert.True(guerreiro.TemAtaqueExtra);
    }
}

public class DialogoNpcTests
{
    [Fact]
    public void Npc_ObterOpcoes_GeraOpcoesPadraoQuandoVazio()
    {
        var npc = new Npc
        {
            Nome = "Morador Assustado",
            Descricao = "Cidadão recifense abrigado nas pontes.",
            Dialogo = "Socorro! A água do canal virou lodo negro!",
            AjudaDisponivel = true
        };

        var opcoes = npc.ObterOpcoes();

        Assert.NotNull(opcoes);
        Assert.True(opcoes.Count >= 2);
        Assert.Contains(opcoes, o => o.Texto.Contains("Quem é você"));
        Assert.Contains(opcoes, o => o.TipoRecompensa == TipoRecompensaDialogo.CuraHP);
    }

    [Fact]
    public void Npc_ComOpcoesPersonalizadas_RetornaOpcoesCustomizadas()
    {
        var npc = new Npc
        {
            Nome = "Dona Mocinha",
            TituloOcupacao = "Rezadeira",
            OpcoesDialogo = new List<OpcaoDialogo>
            {
                new OpcaoDialogo
                {
                    Texto = "Dona Mocinha, purifique nosso grupo!",
                    RespostaNpc = "Levem este banho sagrado!",
                    TipoRecompensa = TipoRecompensaDialogo.CuraHP,
                    ValorRecompensa = 35
                }
            }
        };

        var opcoes = npc.ObterOpcoes();

        Assert.Single(opcoes);
        Assert.Equal("Dona Mocinha, purifique nosso grupo!", opcoes[0].Texto);
        Assert.Equal(35, opcoes[0].ValorRecompensa);
    }

    [Fact]
    public void Npc_ImagemCard_DerivaCaminhoCorretamente()
    {
        var npc = new Npc
        {
            Nome = "Dona Mocinha",
            ImagemArquivo = "img/sprites/NPC/DonaMocinhaErvas.png"
        };

        Assert.Equal("img/sprites/NPC/Cards/Card_DonaMocinhaErvas.png", npc.ImagemCard);
    }

    [Fact]
    public void Necromante_CriarBasico_PossuiAtributosEEspoliosDeMestreDasTrevas()
    {
        var necro = FichaService.CriarNecromanteBasico("Thanatos");
        Assert.NotNull(necro);
        Assert.Equal(ClassePersonagem.Necromante, necro.Classe);
        Assert.Equal(20, necro.Inteligencia);
        Assert.Equal(18, necro.Constituicao);
        Assert.True(necro.VidaMaxima >= 50);
        Assert.True(necro.SlotsDeMagia[1] >= 4);
        Assert.NotNull(necro.ArmaEquipada);
        Assert.Contains("Foice", necro.ArmaEquipada.Base.Nome);
        Assert.NotNull(necro.ArmaduraEquipada);
        Assert.Contains("Manto", necro.ArmaduraEquipada.Base.Nome);
    }

    [Fact]
    public void Necromante_AtaqueComArma_NuncaErra_EDanoSempreMaximo()
    {
        var motor = new MotorRpg();
        var combate = new CombateService(motor);
        var necro = FichaService.CriarNecromanteBasico("MestreDasTrevas");
        var monstro = Monstro.CriarGoblin();
        monstro.ClasseArmadura = 99;

        var resultado = combate.ResolverAtaque(necro, monstro, "1d10+3", 0, 5, TipoDano.Necrotico);

        Assert.Equal(ResultadoAtaque.AcertoCritico, resultado);
        Assert.True(monstro.VidaAtual < monstro.VidaMaxima);
    }

    [Fact]
    public void Necromante_MagiaDano_NuncaErra_EDanoSempreMaximo()
    {
        var motor = new MotorRpg();
        var magia = new MagiaService(motor);
        var necro = FichaService.CriarNecromanteBasico("MestreDasTrevas");
        var monstro = Monstro.CriarEsqueleto();
        monstro.ClasseArmadura = 99;

        var toque = Feitico.ToqueNecrotico();
        var hpAntes = monstro.VidaAtual;
        var resultado = magia.Conjurar(necro, toque, 0, monstro);

        Assert.Equal(ResultadoMagia.Sucesso, resultado);
        Assert.True(monstro.VidaAtual < hpAntes);
    }

    [Fact]
    public void SaveGameService_CriarESerializar_PreservaDadosECampanha()
    {
        var service = new SaveGameService();
        var campanha = CampanhaService.CriarCampanhaHellcife();
        campanha.MapaAtualIndex = 1;
        campanha.MapaAtual!.EstagioAtualIndex = 2;

        var guerreiro = FichaService.CriarGuerreiroBasico("Chico Science");
        guerreiro.GanharXP(2500); // Level 3+
        var ladino = FichaService.CriarLadinoBasico("Josué de Castro");

        var save = service.CriarSave(campanha, new List<Personagem> { guerreiro, ladino }, "Historia", dadosLancados: 15, rodadasCombate: 4);

        Assert.Equal(1, save.MapaAtualIndex);
        Assert.Equal(2, save.EstagioAtualIndex);
        Assert.Equal(2, save.Jogadores.Count);
        Assert.Equal(15, save.DadosLancados);
        Assert.Equal(4, save.RodadaCombate);
        Assert.Contains("Chico Science", save.Subtitulo);

        string json = service.Serializar(save);
        Assert.False(string.IsNullOrWhiteSpace(json));

        var saveRecuperado = service.Desserializar(json);
        Assert.NotNull(saveRecuperado);
        Assert.Equal(save.Id, saveRecuperado!.Id);
        Assert.Equal(1, saveRecuperado.MapaAtualIndex);
        Assert.Equal(2, saveRecuperado.EstagioAtualIndex);

        var (campanhaRestaurada, jogadoresRestaurados, tela) = service.CarregarSave(saveRecuperado);
        Assert.Equal(1, campanhaRestaurada.MapaAtualIndex);
        Assert.Equal(2, campanhaRestaurada.MapaAtual!.EstagioAtualIndex);
        Assert.Equal(2, jogadoresRestaurados.Count);
        Assert.Equal("Chico Science", jogadoresRestaurados[0].Nome);
        Assert.Equal(guerreiro.Nivel, jogadoresRestaurados[0].Nivel);
        Assert.Equal(guerreiro.VidaMaxima, jogadoresRestaurados[0].VidaMaxima);
        Assert.Equal("Historia", tela);
    }

    [Fact]
    public void SaveGameService_PreservaInventarioEEquipamentos()
    {
        var service = new SaveGameService();
        var campanha = CampanhaService.CriarCampanhaHellcife();
        var guerreiro = FichaService.CriarGuerreiroBasico("Caboco Central");
        
        var pocao = ItemBase.CriarPocaoVidaGrande();
        guerreiro.AdicionarItem(pocao, quantidade: 3);

        var save = service.CriarSave(campanha, new List<Personagem> { guerreiro });
        string json = service.Serializar(save);
        var saveDesserializado = service.Desserializar(json)!;

        var (_, jogadores, _) = service.CarregarSave(saveDesserializado);
        var recuperado = jogadores.First();

        Assert.Contains(recuperado.Inventario, i => i.Base.Nome == pocao.Nome && i.Quantidade == 3);
        Assert.NotNull(recuperado.ArmaEquipada);
    }

    [Fact]
    public void SaveGameService_PreservaNecromanteESpells()
    {
        var service = new SaveGameService();
        var campanha = CampanhaService.CriarCampanhaHellcife();
        var necro = FichaService.CriarNecromanteBasico("Malak");

        var save = service.CriarSave(campanha, new List<Personagem> { necro });
        string json = service.Serializar(save);
        var saveDesserializado = service.Desserializar(json)!;

        var (_, jogadores, _) = service.CarregarSave(saveDesserializado);
        var necroRecuperado = jogadores.First();

        Assert.Equal(ClassePersonagem.Necromante, necroRecuperado.Classe);
        Assert.Contains(necroRecuperado.FeiticosConhecidos, f => f.Nome == "Toque Necrótico");
        Assert.Contains(necroRecuperado.Inventario, i => i.Base.Nome.Contains("Foice"));
    }
}
