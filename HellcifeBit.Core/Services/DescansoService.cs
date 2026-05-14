using DungeonVTT.Core.Enums;
using DungeonVTT.Core.Models;

namespace DungeonVTT.Core.Services;

/// <summary>
/// Gerencia Descanso Curto e Descanso Longo conforme D&D 5e PHB p.186.
/// </summary>
public class DescansoService
{
    private readonly MotorRpg _motor;
    public event Action<string>? AoLogar;

    public DescansoService(MotorRpg motor) => _motor = motor;

    // ── Descanso Curto (1 hora) ───────────────────────────────────────────────

    /// <summary>
    /// Permite ao personagem gastar dados de vida para recuperar HP.
    /// Cada dado gasto = rola o dado + modificador de CON.
    /// Retorna o total de HP recuperado.
    /// </summary>
    public int DescansoCurto(Personagem p, int dadosGastos)
    {
        if (dadosGastos <= 0) return 0;

        if (p.SlotsDeVida <= 0)
        {
            Logar($"⚠ {p.Nome} não tem dados de vida restantes.");
            return 0;
        }

        int disponiveis = Math.Min(dadosGastos, p.SlotsDeVida);
        int totalCura   = 0;

        for (int i = 0; i < disponiveis; i++)
        {
            var rolagem = _motor.Rolar(p.DadoDeVida, 1, p.ModConstituicao,
                                       $"Dado de Vida ({p.DadoDeVida}) + CON");
            int cura = Math.Max(0, rolagem.Total);
            totalCura += cura;
            Logar($"🎲 {p.Nome} usa dado de vida: {cura} HP.");
        }

        p.SlotsDeVida -= disponiveis;
        p.Curar(totalCura);

        Logar($"⛺ {p.Nome} descansou (curto). +{totalCura} HP → {p.VidaAtual}/{p.VidaMaxima}. " +
              $"Dados de vida restantes: {p.SlotsDeVida}.");
        return totalCura;
    }

    // ── Descanso Longo (8 horas) ─────────────────────────────────────────────

    /// <summary>
    /// Recupera todo o HP, metade dos dados de vida e todos os slots de magia.
    /// Só pode ser feito uma vez por dia de jogo.
    /// </summary>
    public void DescansoLongo(Personagem p)
    {
        // Recupera HP completo
        int hpAntes = p.VidaAtual;
        p.Curar(p.VidaMaxima);

        // Recupera metade dos dados de vida (mínimo 1)
        int dadosRecuperados = Math.Max(1, p.Nivel / 2);
        p.SlotsDeVida = Math.Min(p.Nivel, p.SlotsDeVida + dadosRecuperados);

        // Recupera todos os slots de magia
        var slotsOriginais = Calcular.SlotsDeConjurador(p.Nivel);
        p.SlotsDeMagia.Clear();
        for (int circulo = 0; circulo < slotsOriginais.Length; circulo++)
            if (slotsOriginais[circulo] > 0)
                p.SlotsDeMagia[circulo + 1] = slotsOriginais[circulo];

        // Quebra concentração (personagem dormiu)
        p.QuebrarConcentracao();

        // Remove condições que cessam com descanso longo
        p.RemoverCondicao(CondicaoStatus.Exausto);
        p.RemoverCondicao(CondicaoStatus.Enjoado);

        Logar($"🌅 {p.Nome} fez um Descanso Longo. " +
              $"HP: {hpAntes} → {p.VidaAtual}/{p.VidaMaxima}. " +
              $"Dados de vida: {p.SlotsDeVida}/{p.Nivel}. " +
              $"Slots de magia recarregados.");
    }

    private void Logar(string msg) => AoLogar?.Invoke(msg);
}
