using System.Net;
using System.Security.Cryptography;
using ClinicaDental.Aplicacion.Puertos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaDental.Api.Controllers;

public sealed record SolicitudPqrsDto(
    string Tipo,
    string Area,
    string Nombre,
    string Correo,
    string Detalle);

[ApiController]
[Route("api/v1/atencion")]
public sealed class AtencionController : ControllerBase
{
    private readonly IServicioCorreoElectronico _correo;
    private readonly IServicioAuditoria _auditoria;

    public AtencionController(IServicioCorreoElectronico correo, IServicioAuditoria auditoria)
    {
        _correo = correo;
        _auditoria = auditoria;
    }

    [HttpPost("pqrs")]
    [AllowAnonymous]
    public async Task<IActionResult> RadicarPqrs([FromBody] SolicitudPqrsDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Correo) || !dto.Correo.Contains('@'))
            return BadRequest(new { codigo = "CORREO_INVALIDO", mensaje = "Debe indicar un correo electronico valido para respuesta." });

        if (string.IsNullOrWhiteSpace(dto.Detalle) || dto.Detalle.Trim().Length < 10)
            return BadRequest(new { codigo = "DETALLE_REQUERIDO", mensaje = "Describa su solicitud con al menos 10 caracteres." });

        var radicado = $"PQRS-{DateTimeOffset.UtcNow:yyyy}-{RandomNumberGenerator.GetInt32(1000, 9999)}";
        var nombre = string.IsNullOrWhiteSpace(dto.Nombre) ? "Usuario del Consultorio" : dto.Nombre.Trim();
        var asunto = $"Radicado {radicado} ({dto.Tipo}) | Consultorio de Odontologia";

        var html = $"""
            <p>Hola <strong>{WebUtility.HtmlEncode(nombre)}</strong>,</p>
            <p>Confirmamos la recepcion de tu solicitud bajo el radicado <strong>{radicado}</strong>.</p>
            <ul>
              <li><strong>Tipo:</strong> {WebUtility.HtmlEncode(dto.Tipo)}</li>
              <li><strong>Area:</strong> {WebUtility.HtmlEncode(dto.Area)}</li>
              <li><strong>Detalle:</strong> {WebUtility.HtmlEncode(dto.Detalle.Trim())}</li>
            </ul>
            <p>Nuestro equipo de calidad respondera en un plazo maximo de 3 dias habiles.</p>
            """;

        var texto = $"Radicado {radicado} recibido ({dto.Tipo} - {dto.Area}). Responderemos en maximo 3 dias habiles.";

        var envioUsuario = await _correo.EnviarAsync(new SolicitudCorreoElectronico(dto.Correo.Trim(), nombre, asunto, html, texto), ct);
        var envioCalidad = await _correo.EnviarAsync(new SolicitudCorreoElectronico("calidad@consultorioodontologia.co", "Calidad Clinica", $"Nuevo {asunto}", html, texto), ct);
        await _auditoria.RegistrarAsync("CREATE", "PQRS", radicado, cancellationToken: ct);

        return Created($"/api/v1/atencion/pqrs/{radicado}", new
        {
            radicado,
            estado = "Recibido",
            correoConfirmacionEnviado = envioUsuario.Exitoso,
            correoCalidadEnviado = envioCalidad.Exitoso,
            recibidoEn = DateTimeOffset.UtcNow
        });
    }
}
