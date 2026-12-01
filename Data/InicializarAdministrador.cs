using CatalogoGalactico.Entities;
using CatalogoGalactico.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CatalogoGalactico.Data;

public static class InicializarAdministrador
{
    public static async Task EjecutarAsync(
        IServiceProvider services,
        IConfiguration config)
    {
        var nombre = config["Admin:Nombre"];

        if (string.IsNullOrWhiteSpace(nombre))
            return;

        using var scope = services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<CatalogoDbContext>();

        var existente = await db.Usuarios
            .FirstOrDefaultAsync(u =>
                u.NombreUsuario == nombre);

        if (existente != null)
        {
            if (existente.Rol != "Administrador")
                throw new InvalidOperationException(
                    "El nombre del administrador ya está ocupado.");

            return;
        }

        var password = config["Admin:Password"]
            ?? throw new InvalidOperationException(
                "Falta Admin:Password");

        var email = config["Admin:Email"]
            ?? throw new InvalidOperationException(
                "Falta Admin:Email");

        if (password.Length < 12)
            throw new InvalidOperationException(
                "La contraseña administrativa es demasiado corta");

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher<Usuario>>();

        var cifrado = scope.ServiceProvider
            .GetRequiredService<ICifradoService>();

        var admin = new Usuario
        {
            NombreUsuario = nombre,
            Email = cifrado.Cifrar(email),
            Rol = "Administrador"
        };

        admin.PasswordHash =
            hasher.HashPassword(admin, password);

        db.Usuarios.Add(admin);
        await db.SaveChangesAsync();
    }
}