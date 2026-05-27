namespace DungeonVTT.Core.Models;

public class LoginRequest
{
    public string EmailOuApelido { get; set; } = string.Empty;
    public string Senha { get; set; } = string.Empty;
}

public class RegisterRequest
{
    public string NomeReal { get; set; } = string.Empty;
    public string Apelido { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Senha { get; set; } = string.Empty;
}

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public int UsuarioId { get; set; }
    public string Apelido { get; set; } = string.Empty;
    public bool IsMestre { get; set; }
}
