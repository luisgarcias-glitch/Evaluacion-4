using System.Security.Claims;
using CatalogoGalactico.Dtos;
using CatalogoGalactico.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogoGalactico.Controllers;

[ApiController]
[Route("usuarios")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
public class UsuariosController(IUsuarioService usuarios) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<List<UsuarioDto>>> Listar() =>
        Ok(await usuarios.ListarAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UsuarioDto>> Obtener(int id)
    {
        var esElMismo = User.FindFirstValue("sub") == id.ToString();
        if (!esElMismo && !User.IsInRole("Administrador"))
            return Forbid();

        return Ok(await usuarios.ObtenerAsync(id));
    }

    [HttpPost]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<UsuarioDto>> Crear(UsuarioCreateDto dto)
    {
        var creado = await usuarios.CrearAsync(dto);
        return CreatedAtAction(nameof(Obtener), new { id = creado.Id }, creado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UsuarioDto>> Actualizar(int id, UsuarioUpdateDto dto)
    {
        var esElMismo = User.FindFirstValue("sub") == id.ToString();
        if (!esElMismo && !User.IsInRole("Administrador"))
            return Forbid();

        return Ok(await usuarios.ActualizarAsync(id, dto));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Eliminar(int id)
    {
        await usuarios.EliminarAsync(id);
        return NoContent();
    }
}
