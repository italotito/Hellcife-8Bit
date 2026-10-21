using System.Collections.Generic;

namespace DungeonVTT.Core.Models;

/// <summary>
/// Informações completas de um evento de Level Up de um personagem,
/// contendo comparações de status, novas habilidades e equipamentos desbloqueados.
/// </summary>
public class InfoLevelUp
{
    public Personagem Personagem { get; set; } = null!;
    public int NivelAnterior { get; set; }
    public int NivelNovo { get; set; }
    public int HpMaxAnterior { get; set; }
    public int HpMaxNovo { get; set; }
    public int ProficienciaAnterior { get; set; }
    public int ProficienciaNova { get; set; }
    public List<string> NovasHabilidades { get; set; } = new();
    public ItemBase? ArmaDesbloqueada { get; set; }
    public ItemBase? ArmaduraDesbloqueada { get; set; }
}
