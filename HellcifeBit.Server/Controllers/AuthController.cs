using DungeonVTT.Core.Models;
using HellcifeBit.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HellcifeBit.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var result = await _authService.LoginAsync(req);
        if (result == null) return Unauthorized(new { message = "Credenciais inválidas" });
        return Ok(result);
    }

    [HttpPost("registrar")]
    public async Task<IActionResult> Registrar([FromBody] RegisterRequest req)
    {
        var (success, error) = await _authService.RegistrarAsync(req);
        if (!success) return BadRequest(new { message = error });
        return Ok(new { message = "Registro efetuado com sucesso" });
    }

    [Authorize]
    [HttpGet("perfil")]
    public async Task<IActionResult> Perfil()
    {
        var idClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (idClaim == null || !int.TryParse(idClaim, out int id)) return Unauthorized();

        var user = await _authService.GetUsuarioAsync(id);
        if (user == null) return NotFound();

        return Ok(new
        {
            user.Id,
            user.NomeReal,
            user.Apelido,
            user.Email,
            user.IsMestre,
            user.DataCriacao
        });
    }
}
