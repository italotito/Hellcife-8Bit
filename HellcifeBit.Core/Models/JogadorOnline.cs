using DungeonVTT.Core.Enums;

namespace DungeonVTT.Core.Models;

public class JogadorOnline
{
    public string ConnectionId { get; set; } = string.Empty;
    public string Apelido { get; set; } = string.Empty;
    public int? UsuarioId { get; set; } // Opcional, caso esteja logado
    public ClassePersonagem? ClasseSelecionada { get; set; }
    public Personagem? Personagem { get; set; }
    public bool Pronto { get; set; }
    public bool IsHost { get; set; }
    public int Slot { get; set; } // 0-3 (posição na equipe)
}
