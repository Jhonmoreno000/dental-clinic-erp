using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/automatizaciones")]
public sealed class AutomatizacionesController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly ProgramarRecordatoriosCitaManejador _programarRecordatorios;
    private readonly ProcesarColaNotificacionesManejador _procesarCola;
    private readonly IRepositorioCitas _repositorioCitas;
    private readonly IRepositorioNotificaciones _repositorioNotificaciones;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public AutomatizacionesController(
        ClinicaDbContext db,
        ProgramarRecordatoriosCitaManejador programarRecordatorios,
        ProcesarColaNotificacionesManejador procesarCola,
        IRepositorioCitas repositorioCitas,
        IRepositorioNotificaciones repositorioNotificaciones,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _db = db;
        _programarRecordatorios = programarRecordatorios;
        _procesarCola = procesarCola;
        _repositorioCitas = repositorioCitas;
        _repositorioNotificaciones = repositorioNotificaciones;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    [HttpGet("alertas")]
    public async Task<IActionResult> ObtenerAlertasSeguimiento(CancellationToken ct)
    {
        var limite24h = DateTimeOffset.UtcNow.AddHours(24);
        var citasSinConfirmar = await _db.Citas
            .Where(c => c.Estado == EstadoCita.Programada && c.FechaInicio <= limite24h && c.FechaInicio >= DateTimeOffset.UtcNow)
            .OrderBy(c => c.FechaInicio)
            .Select(c => new { c.Id, c.PacienteId, c.OdontologoId, c.FechaInicio, Alerta = "CitaSinConfirmar24h" })
            .ToListAsync(ct);

        var notificacionesPendientes = await _db.Notificaciones
            .CountAsync(n => n.Estado == Dominio.Notificaciones.EstadoNotificacion.Pendiente, ct);

        return Ok(new { citasSinConfirmar, notificacionesPendientes });
    }

    [HttpPost("citas/{citaId:guid}/recordatorio-whatsapp")]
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
                System.Text.Encoding.UTF8.GetBytes(solicitud.TelefonoWhatsApp),
                cita.FechaInicio,
                solicitud.NombreOdontologo,
                solicitud.NombreOperatorio),
            ct);

        return Accepted(new { citaId, estado = "Recordatorios24hY2hProgramados" });
    }

    [HttpPost("cola/procesar")]
    public async Task<IActionResult> ProcesarColaManual(CancellationToken ct)
    {
        var procesadas = await _procesarCola.EjecutarLoteAsync(50, ct);
        return Ok(new { procesadas });
    }

    [HttpPost("webhook/whatsapp")]
    public async Task<IActionResult> RecibirConfirmacionWhatsApp(
        [FromBody] WebhookConfirmacionWhatsApp solicitud,
        CancellationToken ct)
    {
        if (!string.Equals(solicitud.TextoRespuesta.Trim(), "CONFIRMAR", StringComparison.OrdinalIgnoreCase))
            return Ok(new { procesado = false, motivo = "Palabra clave no reconocida" });

        var cita = await _repositorioCitas.ObtenerPorIdAsync(solicitud.CitaId, ct);
        if (cita is null)
            return NotFound(new { codigo = "CITA_NO_ENCONTRADA" });

        cita.Confirmar();
        var notificacion = await _repositorioNotificaciones.ObtenerUltimaPorCitaAsync(solicitud.CitaId, ct);
        notificacion?.ConfirmarPorPaciente();

        await _unidadDeTrabajo.GuardarCambiosAsync(ct);
        return Ok(new { citaId = cita.Id, nuevoEstado = cita.Estado.ToString() });
    }
}

public sealed record ProgramarRecordatorioSolicitud(
    string NombrePaciente,
    string TelefonoWhatsApp,
    string NombreOdontologo,
    string NombreOperatorio);

public sealed record WebhookConfirmacionWhatsApp(Guid CitaId, string TextoRespuesta);
