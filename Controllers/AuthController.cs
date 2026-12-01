using System.Security.Claims;
using CatalogoGalactico.Dtos;
using CatalogoGalactico.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CatalogoGalactico.Controllers;

[ApiController]
[Route("auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<LoginRespuestaDto>> Login(LoginDto dto)
    {
        var respuesta = await auth.LoginAsync(dto);
        if (respuesta is null)
            return Unauthorized(new { mensaje = "Correo o contraseña incorrectos" });

        return Ok(respuesta);
    }

    [HttpGet("yo")]
    [Authorize]
    public ActionResult Yo()
    {
        return Ok(new
        {
            id = User.FindFirstValue("sub"),
            email = User.FindFirstValue("email"),
            nombreUsuario = User.FindFirstValue("name"),
            rol = User.FindFirstValue("role")
        });
    }
}
