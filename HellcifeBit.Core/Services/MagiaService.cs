using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Interfaces;
using DungeonVTT.Core.Models;

namespace DungeonVTT.Core.Services;

/// <summary>
/// Resolve conjuração de feitiços: validação de slots, dano, cura,
/// salvaguardas e concentração.
/// </summary>
public class MagiaService
{
    private readonly MotorRpg _motor;

    public event Action<string>? AoLogar;

    public MagiaService(MotorRpg motor) => _motor = motor;

    // ── Conjurar ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Conjura um feitiço. Valida slot, consome-o, aplica o efeito ao alvo.
    /// Para feitiços de área, calcule o efeito para cada alvo individualmente.
    /// </summary>
    public ResultadoMagia Conjurar(
        Personagem conjurador,
        Feitico feitico,
        int circuloUsado,
        ICriatura? alvo = null,
        int? cdOverride = null)
    {
        if (!EfeitosCondicao.PodeAgir(conjurador))
        {
            Logar($"❌ {conjurador.Nome} não pode conjurar (condição impeditiva).");
            return ResultadoMagia.NaoPodeConjurar;
        }

        if (!feitico.EhTruque)
        {
            if (circuloUsado < feitico.Circulo)
            {
                Logar($"❌ {feitico.Nome} requer círculo {feitico.Circulo}, você usou {circuloUsado}.");
                return ResultadoMagia.CirculoInsuficiente;
            }
            if (!conjurador.SlotsDeMagia.TryGetValue(circuloUsado, out int slots) || slots <= 0)
            {
                Logar($"❌ {conjurador.Nome}: sem slots de círculo {circuloUsado}.");
                return ResultadoMagia.SemSlots;
            }
            conjurador.SlotsDeMagia[circuloUsado]--;
            Logar($"🔮 Slot de círculo {circuloUsado} consumido ({conjurador.SlotsDeMagia[circuloUsado]} restantes).");
        }

        if (feitico.RequereConcentracao)
        {
            if (conjurador.FeiticoConcentracao != null)
                Logar($"⚠ Concentração em '{conjurador.FeiticoConcentracao.Nome}' foi quebrada.");
            conjurador.IniciarConcentracao(feitico);
        }

        Logar($"✨ {conjurador.Nome} conjura {feitico.Nome}" +
              $" (círculo {(feitico.EhTruque ? "truque" : circuloUsado.ToString())})!");

        return feitico.Efeito switch
        {
            EfeitoFeitico.Dano    => AplicarDano(conjurador, feitico, circuloUsado, alvo, cdOverride),
            EfeitoFeitico.Cura    => AplicarCura(conjurador, feitico, circuloUsado, alvo),
            EfeitoFeitico.Condicao => AplicarCondicao(conjurador, feitico, alvo, cdOverride),
            _                     => ResultadoMagia.Sucesso
        };
    }

    // ── Dano ──────────────────────────────────────────────────────────────────

    private ResultadoMagia AplicarDano(
        Personagem conjurador, Feitico feitico, int circuloUsado,
        ICriatura? alvo, int? cdOverride)
    {
        if (alvo is null) { Logar("⚠ Sem alvo definido."); return ResultadoMagia.Sucesso; }

        var rolagem = _motor.RolarExpressao(feitico.DadoEfeito ?? "1d6");
        int dano = rolagem.Individuais.Sum();

        // Upcasting: dado extra por nível acima do mínimo
        if (!feitico.EhTruque && feitico.DadoUpcast != null && circuloUsado > feitico.Circulo)
        {
            int extras = circuloUsado - feitico.Circulo;
            for (int i = 0; i < extras; i++)
                dano += _motor.RolarExpressao(feitico.DadoUpcast).Individuais.Sum();
        }

        // D&D 5e PHB: Feitiços com SALVAGUARDA não somam o modificador de atributo ao dano.
        // Apenas feitiços com ROLAGEM DE ATAQUE MÁGICO (AtributoSalvaguarda == null e UsaAtaqueMagico == true)
        // somam o modificador do atributo de conjuração.
        int bonusMod = 0;
        if (!feitico.AtributoSalvaguarda.HasValue && feitico.UsaAtaqueMagico)
        {
            // Ataque mágico: soma o mod do atributo de conjuração ao dano
            bonusMod = feitico.AtributoConjurador.HasValue
                ? conjurador.GetModificador(feitico.AtributoConjurador.Value) : 0;

            // Bônus do Tomo Arcano para o Feiticeiro
            if (conjurador.Classe == ClassePersonagem.Feiticeiro)
            {
                bool temTomo = conjurador.Inventario.Any(i => i.Equipado && i.Base.Nome.Contains("Tomo"));
                if (temTomo) bonusMod += 2;
            }
        }
            
        dano += bonusMod;

        // Salvaguarda: alvo pode reduzir o dano à metade
        if (feitico.AtributoSalvaguarda.HasValue)
        {
            int cd = cdOverride ?? CalcularCD(conjurador);
            bool passou = ResolverSalvaguardaMagia(alvo, feitico.AtributoSalvaguarda.Value, cd);
            if (passou)
            {
                dano /= 2;
                Logar($"🛡 {alvo.Nome} resistiu! {dano} de dano ({feitico.TipoDanoFeitico}).");
                alvo.ReceberDano(dano, feitico.TipoDanoFeitico ?? TipoDano.Forca);
                return ResultadoMagia.SalvaguardaPassou;
            }
        }

        Logar($"💥 {alvo.Nome} sofre {dano} de dano ({feitico.TipoDanoFeitico})." +
              $" HP: {alvo.VidaAtual}/{alvo.VidaMaxima}");
        alvo.ReceberDano(dano, feitico.TipoDanoFeitico ?? TipoDano.Forca);
        if (!alvo.EstaVivo) Logar($"☠ {alvo.Nome} foi derrotado!");
        return ResultadoMagia.Sucesso;
    }

    // ── Cura ──────────────────────────────────────────────────────────────────

    private ResultadoMagia AplicarCura(
        Personagem conjurador, Feitico feitico, int circuloUsado, ICriatura? alvo)
    {
        var alvoReal = alvo as Personagem ?? conjurador; // padrão: auto-cura

        var rolagem = _motor.RolarExpressao(feitico.DadoEfeito ?? "1d8");
        int cura = rolagem.Individuais.Sum();

        if (!feitico.EhTruque && feitico.DadoUpcast != null && circuloUsado > feitico.Circulo)
        {
            int extras = circuloUsado - feitico.Circulo;
            for (int i = 0; i < extras; i++)
                cura += _motor.RolarExpressao(feitico.DadoUpcast).Individuais.Sum();
        }

        int bonusMod = feitico.AtributoConjurador.HasValue
            ? conjurador.GetModificador(feitico.AtributoConjurador.Value) : 0;
        cura += bonusMod;

        alvoReal.Curar(cura);
        Logar($"💚 {alvoReal.Nome} recupera {cura} HP. Total: {alvoReal.VidaAtual}/{alvoReal.VidaMaxima}");
        return ResultadoMagia.Sucesso;
    }

    // ── Condição ──────────────────────────────────────────────────────────────

    private ResultadoMagia AplicarCondicao(
        Personagem conjurador, Feitico feitico, ICriatura? alvo, int? cdOverride)
    {
        if (alvo is null || feitico.CondicaoAplicada is null)
            return ResultadoMagia.Sucesso;

        bool passou = true;
        if (feitico.AtributoSalvaguarda.HasValue)
        {
            int cd = cdOverride ?? CalcularCD(conjurador);
            passou = ResolverSalvaguardaMagia(alvo, feitico.AtributoSalvaguarda.Value, cd);
        }

        if (!passou)
        {
            alvo.AdicionarCondicao(feitico.CondicaoAplicada.Value);
            Logar($"😵 {alvo.Nome} recebe condição: {feitico.CondicaoAplicada}.");
            return ResultadoMagia.Sucesso;
        }

        Logar($"🛡 {alvo.Nome} resistiu à condição {feitico.CondicaoAplicada}.");
        return ResultadoMagia.SalvaguardaPassou;
    }

    // ── Salvaguarda de Magia ──────────────────────────────────────────────────

    private bool ResolverSalvaguardaMagia(ICriatura alvo, Atributo atributo, int cd)
    {
        if (EfeitosCondicao.FalhaAutomaticaSalvaguarda(alvo, atributo))
        {
            Logar($"💀 {alvo.Nome}: falha automática em salvaguarda de {atributo} (condição).");
            return false;
        }

        int mod = alvo is ITemAtributos a ? a.GetSalvaguarda(atributo) : 0;
        var rolagem = _motor.RolarD20(mod, $"Salvaguarda {atributo} — {alvo.Nome}");
        bool passou = rolagem.Total >= cd;
        Logar($"🎲 {alvo.Nome} salvaguarda {atributo}: {rolagem.Total} vs CD {cd} — {(passou ? "PASSOU" : "FALHOU")}");
        return passou;
    }

    // ── Concentração ─────────────────────────────────────────────────────────

    /// <summary>
    /// Quando um conjurador em concentração sofre dano,
    /// rola CON CD 10 ou metade do dano (o maior).
    /// </summary>
    public bool TestarConcentracao(Personagem conjurador, int danoSofrido)
    {
        if (conjurador.FeiticoConcentracao is null) return true;

        int cd = Math.Max(10, danoSofrido / 2);
        int mod = conjurador.ModConstituicao;
        var rolagem = _motor.RolarD20(mod, $"Concentração — {conjurador.Nome}");
        bool manteve = rolagem.Total >= cd;

        if (manteve)
            Logar($"🧠 {conjurador.Nome} manteve concentração ({rolagem.Total} vs CD {cd}).");
        else
        {
            Logar($"💔 {conjurador.Nome} perdeu concentração em '{conjurador.FeiticoConcentracao.Nome}'!");
            conjurador.QuebrarConcentracao();
        }
        return manteve;
    }

    // ── CD do Conjurador ─────────────────────────────────────────────────────

    /// <summary>CD = 8 + bônus de proficiência + modificador do atributo conjurador.</summary>
    public static int CalcularCD(Personagem p)
    {
        // Usa INT para mago, SAB para clérigo/druida, CAR para bardo/feiticeiro
        int modAtrib = p.Classe switch
        {
            ClassePersonagem.Mago       => p.ModInteligencia,
            ClassePersonagem.Clerigo    => p.ModSabedoria,
            ClassePersonagem.Druida     => p.ModSabedoria,
            ClassePersonagem.Bardo      => p.ModCarisma,
            ClassePersonagem.Feiticeiro => p.ModCarisma,
            ClassePersonagem.Paladino   => p.ModCarisma,
            ClassePersonagem.Ranger     => p.ModSabedoria,
            _ => p.ModInteligencia
        };
        return 8 + p.BonusProficiencia + modAtrib;
    }

    private void Logar(string msg) => AoLogar?.Invoke(msg);
}
