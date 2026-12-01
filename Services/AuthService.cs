using CatalogoGalactico.Data;
using CatalogoGalactico.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CatalogoGalactico.Services;

public interface IAuthService
{
    Task<LoginRespuestaDto?> LoginAsync(LoginDto dto);
}

public class AuthService : IAuthService
{
    // Hash ficticio para evitar enumeración de correos por diferencia de tiempo de respuesta
    private static readonly Lazy<string> HashFicticio = new(() =>
        BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString(), 12));

    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly ILogger<AuthService> _logger;

    public AuthService(AppDbContext db, ITokenService tokens, ILogger<AuthService> logger)
    {
        _db = db;
        _tokens = tokens;
        _logger = logger;
    }

    public async Task<LoginRespuestaDto?> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var usuario = await _db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);

        if (usuario is null)
        {
            BCrypt.Net.BCrypt.Verify(dto.Password, HashFicticio.Value);
            _logger.LogWarning("Login fallido para {Email}: el usuario no existe", Enmascarar(email));
            return null;
        }

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, usuario.PasswordHash))
        {
            _logger.LogWarning("Login fallido para el usuario {UsuarioId}: contraseña incorrecta", usuario.Id);
            return null;
        }

        _logger.LogInformation("Login correcto para el usuario {UsuarioId}", usuario.Id);
        var (token, expira) = _tokens.Generar(usuario);

        return new LoginRespuestaDto
        {
            Token = token,
            Expira = expira,
            NombreUsuario = usuario.NombreUsuario,
            Rol = usuario.Rol
        };
    }

    private static string Enmascarar(string email)
    {
        var arroba = email.IndexOf('@');
        return arroba <= 0 ? "***" : $"{email[0]}***{email[arroba..]}";
    }
}
