using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HellcifeBit.Server.Data;
using DungeonVTT.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace HellcifeBit.Server.Services;

public class AuthService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _config;

    public AuthService(AppDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest req)
    {
        var user = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.Email == req.EmailOuApelido || u.Apelido == req.EmailOuApelido);

        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Senha, user.SenhaHash))
            return null;

        return new AuthResponse
        {
            Token = GenerateJwtToken(user),
            UsuarioId = user.Id,
            Apelido = user.Apelido,
            IsMestre = user.IsMestre
        };
    }

    public async Task<(bool Success, string Error)> RegistrarAsync(RegisterRequest req)
    {
        if (await _context.Usuarios.AnyAsync(u => u.Email == req.Email || u.Apelido == req.Apelido))
        {
            return (false, "Email ou apelido já em uso.");
        }

        var user = new UsuarioJogo
        {
            NomeReal  = req.NomeReal,
            Apelido   = req.Apelido,
            Email     = req.Email,
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(req.Senha),
            IsMestre  = false
        };

        _context.Usuarios.Add(user);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            // FIX: captura race condition — outro request registrou o mesmo email/apelido
            // entre o AnyAsync e o SaveChangesAsync (violação de índice único)
            return (false, "Email ou apelido já em uso (conflito de registro simultâneo).");
        }

        return (true, string.Empty);
    }

    public async Task<UsuarioJogo?> GetUsuarioAsync(int id)
    {
        return await _context.Usuarios.FindAsync(id);
    }

    private string GenerateJwtToken(UsuarioJogo user)
    {
        var jwtKeyValue = _config["Jwt:Key"]
            ?? throw new InvalidOperationException("JWT Key não configurada.");

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKeyValue));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Apelido),
            new Claim("is_mestre", user.IsMestre ? "true" : "false") // FIX: lowercase para consistência
        };

        var token = new JwtSecurityToken(
            issuer:            _config["Jwt:Issuer"],
            audience:          _config["Jwt:Audience"],
            claims:            claims,
            expires:           DateTime.UtcNow.AddDays(7), // FIX: UtcNow em vez de Now
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
