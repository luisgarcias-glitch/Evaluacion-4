using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogoGalactico.Controllers;

[ApiController]
[Route("diagnostico")]
[Authorize(Roles = "Administrador")]
public class DiagnosticoController : ControllerBase
{
    [HttpGet("error")]
    public IActionResult ForzarError()
    {
        throw new InvalidOperationException("Error de prueba provocado a propósito");
    }
}
