using CatalogoGalactico.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace CatalogoGalactico.Middleware;

public class ManejadorGlobalExcepciones : IExceptionHandler
{
    private const int ClienteCerroPeticion = 499;

    private readonly ILogger<ManejadorGlobalExcepciones> _logger;
    private readonly IProblemDetailsService _problemas;

    public ManejadorGlobalExcepciones(
        ILogger<ManejadorGlobalExcepciones> logger,
        IProblemDetailsService problemas)
    {
        _logger = logger;
        _problemas = problemas;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext contexto,
        Exception excepcion,
        CancellationToken cancelacion)
    {
        if (excepcion is OperationCanceledException && contexto.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Petición cancelada por el cliente en {Metodo} {Ruta}",
                contexto.Request.Method, contexto.Request.Path.Value);
            contexto.Response.StatusCode = ClienteCerroPeticion;
            return true;
        }

        var (estado, titulo, detalle) = Clasificar(excepcion);

        if (estado == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(excepcion, "Excepción no controlada en {Metodo} {Ruta}",
                contexto.Request.Method, contexto.Request.Path.Value);
        }
        else if (estado == StatusCodes.Status403Forbidden)
        {
            _logger.LogWarning("Acceso prohibido en {Metodo} {Ruta}: {Detalle}",
                contexto.Request.Method, contexto.Request.Path.Value, excepcion.Message);
        }
        else
        {
            _logger.LogWarning("Error controlado ({Estado}) en {Metodo} {Ruta}: {Detalle}",
                estado, contexto.Request.Method, contexto.Request.Path.Value,
                excepcion.InnerException?.Message ?? excepcion.Message);
        }

        contexto.Response.StatusCode = estado;

        return await _problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails = new ProblemDetails
            {
                Status = estado,
                Title = titulo,
                Detail = detalle,
                Extensions = { ["correlationId"] = contexto.Items["CorrelationId"]?.ToString() }
            }
        });
    }

    private static (int Estado, string Titulo, string? Detalle) Clasificar(Exception excepcion) => excepcion switch
    {
        NotFoundException =>
            (StatusCodes.Status404NotFound, "Recurso no encontrado", excepcion.Message),

        ForbiddenException =>
            (StatusCodes.Status403Forbidden, "Acceso denegado", excepcion.Message),

        ReglaNegocioException =>
            (StatusCodes.Status400BadRequest, "Datos o regla de negocio inválidos", excepcion.Message),

        ConflictException =>
            (StatusCodes.Status409Conflict, "Conflicto con el estado actual", excepcion.Message),

        DbUpdateConcurrencyException =>
            (StatusCodes.Status409Conflict, "El registro fue modificado por otra persona; vuelve a cargarlo", null),

        DbUpdateException { InnerException: MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry } } =>
            (StatusCodes.Status409Conflict, "Ya existe un registro con esos datos", null),

        DbUpdateException { InnerException: MySqlException { ErrorCode: MySqlErrorCode.RowIsReferenced2 or MySqlErrorCode.NoReferencedRow2 } } =>
            (StatusCodes.Status409Conflict, "El registro está relacionado con otros datos", null),

        _ => (StatusCodes.Status500InternalServerError, "Ocurrió un error interno", null)
    };
}
