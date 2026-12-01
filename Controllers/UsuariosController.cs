using System.Security.Claims;
using CatalogoGalactico.Dtos;
using CatalogoGalactico.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogoGalactico.Controllers;

[Authorize]
[Route("usuarios")]
public class UsuariosController(IUsuarioService usuarios)
    : ApiControllerBase
{
    [Authorize(Roles = "Administrador")]
    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        return Ok(await usuarios.ListarAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obtener(int id)
    {
        if (!PuedeAcceder(id))
            return Forbid();

        return Responder(await usuarios.ObtenerAsync(id));
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    public async Task<IActionResult> Crear(
        [FromBody] UsuarioRequest request)
    {
        return Responder(
            await usuarios.CrearAsync(request),
            u => $"/usuarios/{u.Id}");
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        if (!PuedeAcceder(id))
            return Forbid();

        return ResponderSinContenido(
            await usuarios.EliminarAsync(id));
    }

    private bool PuedeAcceder(int id)
    {
        if (User.IsInRole("Administrador"))
            return true;

        var usuarioId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(usuarioId, out int actual)
            && actual == id;
    }
}