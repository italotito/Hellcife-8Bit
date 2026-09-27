using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Interfaces;

namespace DungeonVTT.Core.Services;

/// <summary>
/// Centraliza os efeitos mecânicos das condições de status (D&D 5e PHB p.290).
/// Chamado pelo CombateService antes de resolver ataques e salvaguardas.
/// </summary>
public static class EfeitosCondicao
{
    // ── Bloqueio de Ação ──────────────────────────────────────────────────────

    /// <summary>Retorna true se a criatura pode realizar ações normalmente.</summary>
    public static bool PodeAgir(ICriatura c) =>
        !c.TemCondicao(CondicaoStatus.Paralisado)   &&
        !c.TemCondicao(CondicaoStatus.Petrificado)  &&
        !c.TemCondicao(CondicaoStatus.Inconsciente) &&
        !c.TemCondicao(CondicaoStatus.Atordoado)    &&
        !c.TemCondicao(CondicaoStatus.Incapacitado);

    /// <summary>Retorna true se a criatura pode realizar ataques.</summary>
    public static bool PodeAtacar(ICriatura c) =>
        PodeAgir(c) && !c.TemCondicao(CondicaoStatus.Exausto);

    // ── Modificadores de Ataque ───────────────────────────────────────────────

    /// <summary>
    /// Calcula vantagem/desvantagem do atacante contra o alvo considerando condições.
    /// Retorna (vantagem, desvantagem). Se ambos = true, se cancelam (rola normal).
    /// </summary>
    /// <param name="ataqueCorpoACorpo">
    /// true = ataque melee (5ft). false = ataque à distância.
    /// Afeta o comportamento da condição Caído (Prone) no alvo:
    /// corpo a corpo → vantagem | distância → desvantagem (PHB p.292)
    /// </param>
    public static (bool vantagem, bool desvantagem) ModificadoresAtaque(
        ICriatura atacante, ICriatura alvo, bool ataqueCorpoACorpo = true)
    {
        bool vantagem    = false;
        bool desvantagem = false;

        // ── Condições do ATACANTE que dão desvantagem ─────────────────────────
        if (atacante.TemCondicao(CondicaoStatus.Cego)        ||
            atacante.TemCondicao(CondicaoStatus.Envenenado)  ||
            atacante.TemCondicao(CondicaoStatus.Assustado))
            desvantagem = true;

        // Atacante Caído (Prone): desvantagem em ataques à distância
        if (atacante.TemCondicao(CondicaoStatus.Caido))
            desvantagem = true;

        if (atacante.TemCondicao(CondicaoStatus.Atordoado)    ||
            atacante.TemCondicao(CondicaoStatus.Inconsciente) ||
            atacante.TemCondicao(CondicaoStatus.Paralisado))
            desvantagem = true; // mal pode atacar, mas torna explícito

        // ── Condições do ALVO que dão vantagem ao atacante ───────────────────
        if (alvo.TemCondicao(CondicaoStatus.Cego)        ||
            alvo.TemCondicao(CondicaoStatus.Paralisado)  ||
            alvo.TemCondicao(CondicaoStatus.Petrificado) ||
            alvo.TemCondicao(CondicaoStatus.Atordoado)   ||
            alvo.TemCondicao(CondicaoStatus.Inconsciente))
            vantagem = true;

        // FIX: Caído (Prone) — PHB p.292:
        //   Ataque corpo a corpo: VANTAGEM para o atacante
        //   Ataque à distância:   DESVANTAGEM para o atacante
        if (alvo.TemCondicao(CondicaoStatus.Caido))
        {
            if (ataqueCorpoACorpo) vantagem    = true;
            else                   desvantagem = true;
        }

        return (vantagem, desvantagem);
    }

    // ── Crítico Automático ────────────────────────────────────────────────────

    /// <summary>
    /// Paralisado e Inconsciente tornam qualquer acerto corpo a corpo em crítico.
    /// </summary>
    public static bool ForcaCritico(ICriatura alvo) =>
        alvo.TemCondicao(CondicaoStatus.Paralisado) ||
        alvo.TemCondicao(CondicaoStatus.Inconsciente);

    // ── Salvaguardas Automáticas ─────────────────────────────────────────────

    /// <summary>
    /// Paralisado, Petrificado, Atordoado e Inconsciente = falha automática
    /// em salvaguardas de FOR e DES.
    /// </summary>
    public static bool FalhaAutomaticaSalvaguarda(ICriatura c, Atributo atributo)
    {
        if (atributo is not (Atributo.Forca or Atributo.Destreza))
            return false;

        return c.TemCondicao(CondicaoStatus.Paralisado)   ||
               c.TemCondicao(CondicaoStatus.Petrificado)  ||
               c.TemCondicao(CondicaoStatus.Atordoado)    ||
               c.TemCondicao(CondicaoStatus.Inconsciente);
    }

    // ── Velocidade ────────────────────────────────────────────────────────────

    /// <summary>Retorna a velocidade efetiva da criatura após aplicar condições.</summary>
    public static int VelocidadeEfetiva(int velocidadeBase, ICriatura c)
    {
        if (c.TemCondicao(CondicaoStatus.Agarrado)    ||
            c.TemCondicao(CondicaoStatus.Paralisado)  ||
            c.TemCondicao(CondicaoStatus.Petrificado) ||
            c.TemCondicao(CondicaoStatus.Inconsciente)||
            c.TemCondicao(CondicaoStatus.Atordoado))
            return 0;

        // Exausto nível alto reduz à metade (simplificado: qualquer exausto = metade)
        if (c.TemCondicao(CondicaoStatus.Exausto))
            return velocidadeBase / 2;

        return velocidadeBase;
    }

    // ── Perícias e Testes de Atributo ────────────────────────────────────────

    /// <summary>Condições que dão desvantagem em todos os testes de atributo.</summary>
    public static bool DesvantagemEmTestes(ICriatura c) =>
        c.TemCondicao(CondicaoStatus.Envenenado)  ||
        c.TemCondicao(CondicaoStatus.Assustado)   ||
        c.TemCondicao(CondicaoStatus.Exausto);
}
