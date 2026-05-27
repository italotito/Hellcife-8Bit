namespace DungeonVTT.Core.Models;

public enum TipoAcaoCombate
{
    AtaqueNormal,
    AtaqueEspecial,
    MagiaDano,
    MagiaCura,
    DescansoCurto,
    Morte,
    FimDeTurno,
    DescansoLongo,
    AvancarEstagio,
    IniciarEncontro
}

public class AcaoCombateDto
{
    public TipoAcaoCombate TipoAcao { get; set; }
    public string AtacanteId { get; set; } = string.Empty; // Nome ou Guid
    public string? AlvoId { get; set; } = string.Empty; // Nome ou Guid
    public string RolagemLog { get; set; } = string.Empty; // Ex: "1d20+5 = 18"
    public int DanoOuCura { get; set; }
    public bool EhAcertoCritico { get; set; }
    public bool EhErroCritico { get; set; }
    public string LogTexto { get; set; } = string.Empty;
}
