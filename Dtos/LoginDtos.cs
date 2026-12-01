using System.ComponentModel.DataAnnotations;

namespace CatalogoGalactico.Dtos;

public record LoginRequest(
    [param: Required, StringLength(50)]
    string NombreUsuario,

    [param: Required, StringLength(100)]
    string Password
);

public record LoginRespuesta(
    string Token,
    string Rol,
    int UsuarioId
);