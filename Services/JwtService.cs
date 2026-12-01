using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CatalogoGalactico.Entities;
using Microsoft.IdentityModel.Tokens;

namespace CatalogoGalactico.Services;

public class JwtService(IConfiguration configuration)
{
    public string GenerarToken(Usuario usuario)
    {
        var claims = new[]
        {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                usuario.Id.ToString()),

            new Claim(
                JwtRegisteredClaimNames.UniqueName,
                usuario.NombreUsuario),

            new Claim("role", usuario.Rol)
        };

        var clave = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                configuration["Jwt:Clave"]!));

        var credenciales = new SigningCredentials(
            clave,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Emisor"],
            audience: configuration["Jwt:Audiencia"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(
                configuration.GetValue<int>(
                    "Jwt:ExpiracionMinutos", 60)),
            signingCredentials: credenciales
        );

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }
}