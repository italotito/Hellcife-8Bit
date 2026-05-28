using HellcifeBit.Server.Data;
using HellcifeBit.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HellcifeBit.Server.Controllers;

/// <summary>
/// Endpoints exclusivos para o Mestre/Administrador.
/// Protegidos por JWT + verificação de IsMestre no banco.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize] // Exige JWT válido em todos os endpoints
public class GmController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AuthService _authService;

    public GmController(AppDbContext context, AuthService authService)
    {
        _context = context;
        _authService = authService;
    }

    // ── Helper: valida que o usuário autenticado é realmente Mestre ──────────
    private async Task<(bool ok, IActionResult? erro)> VerificarMestreAsync()
    {
        var idClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (idClaim == null || !int.TryParse(idClaim, out int id))
            return (false, Unauthorized(new { message = "Token inválido." }));

        var user = await _authService.GetUsuarioAsync(id);
        if (user == null || !user.IsMestre)
            return (false, Forbid()); // 403 — autenticado, mas não é mestre

        return (true, null);
    }

    // ── GET /api/gm/usuarios ─────────────────────────────────────────────────
    /// <summary>Lista todos os jogadores cadastrados. Somente Mestre.</summary>
    [HttpGet("usuarios")]
    public async Task<IActionResult> ListarUsuarios()
    {
        var (ok, erro) = await VerificarMestreAsync();
        if (!ok) return erro!;

        var usuarios = await _context.Usuarios
            .OrderBy(u => u.DataCriacao)
            .Select(u => new
            {
                u.Id,
                u.Apelido,
                u.Email,
                u.IsMestre,
                u.DataCriacao
            })
            .ToListAsync();

        return Ok(usuarios);
    }

    // ── GET /api/gm/stats ────────────────────────────────────────────────────
    /// <summary>Retorna estatísticas gerais do servidor. Somente Mestre.</summary>
    [HttpGet("stats")]
    public async Task<IActionResult> Stats(
        [FromServices] GerenciadorSalas gerenciadorSalas)
    {
        var (ok, erro) = await VerificarMestreAsync();
        if (!ok) return erro!;

        var totalJogadores = await _context.Usuarios.CountAsync();
        var salasAtivas    = gerenciadorSalas.ContarSalasAtivas();

        return Ok(new
        {
            TotalJogadores = totalJogadores,
            SalasAtivas    = salasAtivas
        });
    }

    // ── POST /api/gm/promover/{id} ───────────────────────────────────────────
    /// <summary>Promove um usuário a Mestre. Somente Mestre.</summary>
    [HttpPost("promover/{id:int}")]
    public async Task<IActionResult> PromoverUsuario(int id)
    {
        var (ok, erro) = await VerificarMestreAsync();
        if (!ok) return erro!;

        var usuario = await _context.Usuarios.FindAsync(id);
        if (usuario == null) return NotFound(new { message = "Usuário não encontrado." });

        usuario.IsMestre = true;
        await _context.SaveChangesAsync();

        return Ok(new { message = $"{usuario.Apelido} agora é Mestre!" });
    }

    // ── DELETE /api/gm/remover/{id} ──────────────────────────────────────────
    /// <summary>Remove um usuário. Somente Mestre e não pode remover a si mesmo.</summary>
    [HttpDelete("remover/{id:int}")]
    public async Task<IActionResult> RemoverUsuario(int id)
    {
        var (ok, erro) = await VerificarMestreAsync();
        if (!ok) return erro!;

        // Impede que o Mestre se auto-exclua
        var meuIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (meuIdClaim != null && int.Parse(meuIdClaim) == id)
            return BadRequest(new { message = "Você não pode remover sua própria conta." });

        var usuario = await _context.Usuarios.FindAsync(id);
        if (usuario == null) return NotFound(new { message = "Usuário não encontrado." });

        _context.Usuarios.Remove(usuario);
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Usuário {usuario.Apelido} removido." });
    }
}
