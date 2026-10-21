namespace DungeonVTT.Core.Models;

public enum TipoEfeitoVisual
{
    DanoNormal,
    DanoCritico,
    Cura,
    Erro,
    Esquiva
}

public class EfeitoVisualCombate
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string AlvoNome { get; set; } = string.Empty;
    public int Valor { get; set; }
    public TipoEfeitoVisual Tipo { get; set; }
    public string TextoExibicao { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
