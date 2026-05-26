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
            NomeReal = req.NomeReal,
            Apelido = req.Apelido,
            Email = req.Email,
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(req.Senha),
            IsMestre = false
        };

        _context.Usuarios.Add(user);
        await _context.SaveChangesAsync();

        return (true, string.Empty);
    }

    public async Task<UsuarioJogo?> GetUsuarioAsync(int id)
    {
        return await _context.Usuarios.FindAsync(id);
    }

    private string GenerateJwtToken(UsuarioJogo user)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Apelido),
            new Claim("IsMestre", user.IsMestre.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.Now.AddDays(7),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
