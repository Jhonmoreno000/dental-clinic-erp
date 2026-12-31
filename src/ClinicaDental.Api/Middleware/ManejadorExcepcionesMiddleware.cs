using System.Net;
using System.Text.Json;
using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Api.Middleware;

public sealed class ManejadorExcepcionesMiddleware
{
    private readonly RequestDelegate _siguiente;
    private readonly ILogger<ManejadorExcepcionesMiddleware> _logger;

    public ManejadorExcepcionesMiddleware(RequestDelegate siguiente, ILogger<ManejadorExcepcionesMiddleware> logger)
    {
        _siguiente = siguiente;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await _siguiente(contexto);
        }
        catch (ExcepcionDominio ex)
        {
            var estado = ex.Codigo switch
            {
                "CREDENCIALES_INVALIDAS" => HttpStatusCode.Unauthorized,
                "ACCESO_DENEGADO" or "BLOQUEADO_POR_INASISTENCIAS" => HttpStatusCode.Forbidden,
                "CUENTA_BLOQUEADA" or "COOLDOWN_OTP" or "OTP_BLOQUEADO" => HttpStatusCode.TooManyRequests,
                "DOCUMENTO_DUPLICADO" or "CORREO_DUPLICADO" or "HORARIO_OCUPADO" or "LIMITE_CITAS_ACTIVAS" => HttpStatusCode.Conflict,
                "BOT_DETECTADO" or "ENVIO_AUTOMATIZADO" or "DESAFIO_INVALIDO" or "DESAFIO_EXPIRADO" or "OTP_INVALIDO" or "COMPROMISO_REQUERIDO" => HttpStatusCode.BadRequest,
                "ENCUENTRO_NO_ENCONTRADO" or "FACTURA_NO_ENCONTRADA" or "CITA_NO_ENCONTRADA" => HttpStatusCode.NotFound,
                _ => HttpStatusCode.UnprocessableEntity
            };

            contexto.Response.StatusCode = (int)estado;
            contexto.Response.ContentType = "application/json";
            var cuerpo = JsonSerializer.Serialize(new { codigo = ex.Codigo, mensaje = ex.Message });
            await contexto.Response.WriteAsync(cuerpo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error no controlado en la solicitud HTTP.");
            contexto.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            contexto.Response.ContentType = "application/json";
            await contexto.Response.WriteAsync("{\"codigo\":\"ERROR_INTERNO\",\"mensaje\":\"Error interno del servidor.\"}");
        }
    }
}
