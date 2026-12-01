using CatalogoGalactico.Data;
using CatalogoGalactico.Dtos;
using CatalogoGalactico.Entities;
using CatalogoGalactico.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CatalogoGalactico.Controllers;

[ApiController]
[Route("auth")]
public class AuthController(
    CatalogoDbContext db,
    IPasswordHasher<Usuario> hasher,
    JwtService jwt) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request)
    {
        var usuario = await db.Usuarios
            .FirstOrDefaultAsync(u =>
                u.NombreUsuario ==
                request.NombreUsuario.Trim());

        if (usuario == null)
            return Unauthorized(
                new { mensaje = "Credenciales incorrectas" });

        var resultado = hasher.VerifyHashedPassword(
            usuario,
            usuario.PasswordHash,
            request.Password);

        if (resultado == PasswordVerificationResult.Failed)
        {
            return Unauthorized(
                new { mensaje = "Credenciales incorrectas" });
        }

        var token = jwt.GenerarToken(usuario);

        return Ok(new LoginRespuesta(
            token,
            usuario.Rol,
            usuario.Id
        ));
    }
}