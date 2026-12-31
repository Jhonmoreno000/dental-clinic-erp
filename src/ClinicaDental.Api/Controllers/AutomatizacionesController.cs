using System.Text;
using System.Text.Json;
using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Infraestructura.Notificaciones;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/automatizaciones")]
public sealed class AutomatizacionesController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly ProgramarRecordatoriosCitaManejador _programarRecordatorios;
    private readonly ProcesarColaNotificacionesManejador _procesarCola;
    private readonly ProcesarRespuestaWhatsAppManejador _procesarRespuesta;
    private readonly IRepositorioCitas _repositorioCitas;
    private readonly OpcionesWhatsApp _opcionesWhatsApp;

    public AutomatizacionesController(
        ClinicaDbContext db,
        ProgramarRecordatoriosCitaManejador programarRecordatorios,
        ProcesarColaNotificacionesManejador procesarCola,
        ProcesarRespuestaWhatsAppManejador procesarRespuesta,
        IRepositorioCitas repositorioCitas,
        IOptions<OpcionesWhatsApp> opcionesWhatsApp)
    {
        _db = db;
        _programarRecordatorios = programarRecordatorios;
        _procesarCola = procesarCola;
        _procesarRespuesta = procesarRespuesta;
        _repositorioCitas = repositorioCitas;
        _opcionesWhatsApp = opcionesWhatsApp.Value;
    }

    [HttpGet("alertas")]
    [Authorize]
    public async Task<IActionResult> ObtenerAlertasSeguimiento(CancellationToken ct)
    {
        var limite24h = DateTimeOffset.UtcNow.AddHours(24);
        var citasSinConfirmar = await _db.Citas
            .Where(c => c.Estado == EstadoCita.Programada && c.FechaInicio <= limite24h && c.FechaInicio >= DateTimeOffset.UtcNow)
            .OrderBy(c => c.FechaInicio)
            .Select(c => new { c.Id, c.PacienteId, c.OdontologoId, c.FechaInicio, Alerta = "CitaSinConfirmar24h" })
            .ToListAsync(ct);

        var alertasActivas = await _db.AlertasOperativas
            .Where(a => !a.Resuelta)
            .OrderByDescending(a => a.CreadaEn)
            .Take(50)
            .ToListAsync(ct);

        var notificacionesPendientes = await _db.Notificaciones
            .CountAsync(n => n.Estado == Dominio.Notificaciones.EstadoNotificacion.Pendiente, ct);

        return Ok(new { citasSinConfirmar, alertasActivas, notificacionesPendientes });
    }

    [HttpPatch("alertas/{alertaId:guid}/resolver")]
    [Authorize]
    public async Task<IActionResult> ResolverAlerta(Guid alertaId, CancellationToken ct)
    {
        var alerta = await _db.AlertasOperativas.FirstOrDefaultAsync(a => a.Id == alertaId, ct);
        if (alerta is null)
            return NotFound(new { codigo = "ALERTA_NO_ENCONTRADA" });

        alerta.MarcarResuelta();
        await _db.SaveChangesAsync(ct);
        return Ok(new { alerta.Id, alerta.Resuelta, alerta.ResueltaEn });
    }

    [HttpPatch("alertas/resolver-todas")]
    [Authorize]
    public async Task<IActionResult> ResolverTodas(CancellationToken ct)
    {
        var activas = await _db.AlertasOperativas.Where(a => !a.Resuelta).ToListAsync(ct);
        foreach (var alerta in activas)
            alerta.MarcarResuelta();

        if (activas.Count > 0)
            await _db.SaveChangesAsync(ct);

        return Ok(new { resueltas = activas.Count });
    }

    [HttpPost("citas/{citaId:guid}/recordatorio-whatsapp")]
    [Authorize]
    public async Task<IActionResult> ProgramarRecordatorio(
        Guid citaId,
        [FromBody] ProgramarRecordatorioSolicitud solicitud,
        CancellationToken ct)
    {
        var cita = await _repositorioCitas.ObtenerPorIdAsync(citaId, ct);
        if (cita is null)
            return NotFound(new { codigo = "CITA_NO_ENCONTRADA" });

        await _programarRecordatorios.EjecutarAsync(
            new ProgramarRecordatoriosCitaComando(
                cita.Id,
                cita.PacienteId,
                solicitud.NombrePaciente,
                Encoding.UTF8.GetBytes(solicitud.TelefonoWhatsApp),
                cita.FechaInicio,
                solicitud.NombreOdontologo,
                solicitud.NombreOperatorio),
            ct);

        return Accepted(new { citaId, estado = "Recordatorios24hY2hProgramados" });
    }

    [HttpPost("cola/procesar")]
    [Authorize(Roles = "ADMIN,ODONTOLOGO,RECEPCION")]
    public async Task<IActionResult> ProcesarColaManual(CancellationToken ct)
    {
        var procesadas = await _procesarCola.EjecutarLoteAsync(50, ct);
        return Ok(new { procesadas });
    }

    [HttpGet("webhook/whatsapp")]
    [AllowAnonymous]
    public IActionResult VerificarWebhookMeta(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        if (mode == "subscribe" && !string.IsNullOrWhiteSpace(_opcionesWhatsApp.VerifyToken)
            && verifyToken == _opcionesWhatsApp.VerifyToken)
        {
            return Content(challenge ?? string.Empty, "text/plain");
        }

        return Unauthorized(new { codigo = "WEBHOOK_TOKEN_INVALIDO" });
    }

    [HttpPost("webhook/whatsapp")]
    [AllowAnonymous]
    public async Task<IActionResult> RecibirRespuestaWhatsApp(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var cuerpoCrudo = await reader.ReadToEndAsync(ct);

        var firma = Request.Headers["X-Hub-Signature-256"].FirstOrDefault();
        if (!ValidadorFirmaMeta.EsFirmaValida(cuerpoCrudo, firma, _opcionesWhatsApp.AppSecret))
            return Unauthorized(new { codigo = "FIRMA_META_INVALIDA" });

        var solicitud = JsonSerializer.Deserialize<WebhookRespuestaWhatsApp>(
            cuerpoCrudo,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (solicitud is null || solicitud.CitaId == Guid.Empty || string.IsNullOrWhiteSpace(solicitud.TextoRespuesta))
            return BadRequest(new { codigo = "PAYLOAD_WEBHOOK_INVALIDO" });

        var resultado = await _procesarRespuesta.EjecutarAsync(
            new RespuestaWhatsAppComando(solicitud.CitaId, solicitud.TelefonoRemitente ?? string.Empty, solicitud.TextoRespuesta),
            ct);

        return Ok(resultado);
    }
}

public sealed record ProgramarRecordatorioSolicitud(
    string NombrePaciente,
    string TelefonoWhatsApp,
    string NombreOdontologo,
    string NombreOperatorio);

public sealed record WebhookRespuestaWhatsApp(Guid CitaId, string? TelefonoRemitente, string TextoRespuesta);
