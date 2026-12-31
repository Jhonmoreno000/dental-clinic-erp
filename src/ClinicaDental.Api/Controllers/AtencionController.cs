using System.Net;
using System.Security.Cryptography;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicaDental.Api.Controllers;

public sealed record SolicitudPqrsDto(
    string Tipo,
    string Area,
    string Nombre,
    string Correo,
    string Detalle,
    string? CampoTrampa = null);

[ApiController]
[Route("api/v1/atencion")]
public sealed class AtencionController : ControllerBase
{
    private readonly IServicioCorreoElectronico _correo;
    private readonly IServicioAuditoria _auditoria;
    private readonly ClinicaDbContext _db;

    public AtencionController(
        IServicioCorreoElectronico correo,
        IServicioAuditoria auditoria,
        ClinicaDbContext db)
    {
        _correo = correo;
        _auditoria = auditoria;
        _db = db;
    }

    [HttpPost("pqrs")]
    [AllowAnonymous]
    [EnableRateLimiting("anti-bot-publico")]
    public async Task<IActionResult> RadicarPqrs([FromBody] SolicitudPqrsDto dto, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(dto.CampoTrampa))
            return BadRequest(new { codigo = "BOT_DETECTADO", mensaje = "Solicitud bloqueada por control automatizado de seguridad." });

        if (string.IsNullOrWhiteSpace(dto.Correo) || !dto.Correo.Contains('@'))
            return BadRequest(new { codigo = "CORREO_INVALIDO", mensaje = "Debe indicar un correo electrónico válido para respuesta." });

        if (string.IsNullOrWhiteSpace(dto.Detalle) || dto.Detalle.Trim().Length < 10)
            return BadRequest(new { codigo = "DETALLE_REQUERIDO", mensaje = "Describa su solicitud con al menos 10 caracteres." });

        var radicado = $"PQRS-{DateTimeOffset.UtcNow:yyyy}-{RandomNumberGenerator.GetInt32(1000, 9999)}";
        var nombre = string.IsNullOrWhiteSpace(dto.Nombre) ? "Usuario del Consultorio" : dto.Nombre.Trim();
        var ahora = DateTimeOffset.UtcNow;

        await _db.SolicitudesPqrs.AddAsync(new SolicitudPqrsPg
        {
            Id = Guid.NewGuid(),
            Radicado = radicado,
            Tipo = (dto.Tipo ?? "Sugerencia").Trim(),
            Area = (dto.Area ?? "Atención al paciente").Trim(),
            Nombre = nombre,
            Correo = dto.Correo.Trim().ToLowerInvariant(),
            Detalle = dto.Detalle.Trim(),
            Estado = "Recibido",
            CreadoEn = ahora
        }, ct);
        await _db.SaveChangesAsync(ct);

        var asunto = $"Radicado {radicado} ({dto.Tipo}) | Consultorio de Odontología";
        var html = $"""
            <p>Hola <strong>{WebUtility.HtmlEncode(nombre)}</strong>,</p>
            <p>Confirmamos la recepción de tu solicitud bajo el radicado <strong>{radicado}</strong>.</p>
            <ul>
              <li><strong>Tipo:</strong> {WebUtility.HtmlEncode(dto.Tipo)}</li>
              <li><strong>Área:</strong> {WebUtility.HtmlEncode(dto.Area)}</li>
              <li><strong>Detalle:</strong> {WebUtility.HtmlEncode(dto.Detalle.Trim())}</li>
            </ul>
            <p>Nuestro equipo de calidad responderá en un plazo máximo de 3 días hábiles.</p>
            """;

        var texto = $"Radicado {radicado} recibido ({dto.Tipo} - {dto.Area}). Responderemos en máximo 3 días hábiles.";

        var envioUsuario = await _correo.EnviarAsync(new SolicitudCorreoElectronico(dto.Correo.Trim(), nombre, asunto, html, texto), ct);
        var envioCalidad = await _correo.EnviarAsync(new SolicitudCorreoElectronico("calidad@consultorioodontologia.co", "Calidad Clínica", $"Nuevo {asunto}", html, texto), ct);
        await _auditoria.RegistrarAsync("CREATE", "PQRS", radicado, cancellationToken: ct);

        return Created($"/api/v1/atencion/pqrs/{radicado}", new
        {
            radicado,
            estado = "Recibido",
            correoConfirmacionEnviado = envioUsuario.Exitoso,
            correoCalidadEnviado = envioCalidad.Exitoso,
            recibidoEn = ahora
        });
    }
}
