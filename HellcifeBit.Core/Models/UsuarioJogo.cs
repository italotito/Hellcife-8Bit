using System;

namespace DungeonVTT.Core.Models;

public class UsuarioJogo
{
    public int Id { get; set; }
    public string NomeReal { get; set; } = string.Empty;
    public string Apelido { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public bool IsMestre { get; set; } = false;
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
}
