using System.Security.Claims;
using ClinicaDental.Aplicacion.Agenda;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Clinica;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Api.Controllers;

public sealed record ReprogramarCitaSolicitud(
    DateTimeOffset NuevaFechaInicio,
    DateTimeOffset NuevaFechaFin,
    Guid? OdontologoId = null,
    Guid? OperatorioId = null,
    string? Nota = null);

public sealed record CancelarCitaSolicitud(string Motivo);

public sealed record InasistenciaCitaSolicitud(string? Observacion = null);

public sealed record SolicitarVerificacionCitaSolicitud(
    string DocumentoIdentidad,
    string TelefonoWhatsapp,
    Guid OdontologoId,
    Guid OperatorioId,
    DateTimeOffset FechaInicio,
    DateTimeOffset FechaFin,
    string Procedimiento,
    string? DesafioId = null,
    long DesafioEmitidoEn = 0,
    string? DesafioFirma = null,
    string? RespuestaDesafio = null,
    string? CampoTrampa = null,
    string? TurnstileToken = null);

public sealed record ReservarCitaPacienteSolicitud(
    Guid VerificacionId,
    string CodigoOtp,
    bool AceptaCompromisoAsistencia,
    string DocumentoIdentidad,
    string TelefonoWhatsapp,
    Guid OdontologoId,
    Guid OperatorioId,
    DateTimeOffset FechaInicio,
    DateTimeOffset FechaFin,
    string Procedimiento,
    decimal ValorConsulta);

[ApiController]
[Route("api/v1/citas")]
public sealed class CitasController : ControllerBase
{
    private readonly ProgramarCitaManejador _programar;
    private readonly SolicitarVerificacionCitaManejador _solicitarVerificacion;
    private readonly ConfirmarYReservarCitaPacienteManejador _reservarPaciente;
    private readonly IRepositorioCitas _citas;
    private readonly IRepositorioOdontologos _odontologos;
    private readonly IRepositorioCorreos _correos;
    private readonly IRepositorioUsuarios _usuarios;
    private readonly IServicioCifrado _cifrado;
    private readonly IServicioAuditoria _auditoria;
    private readonly ClinicaDbContext _db;

    public CitasController(
        ProgramarCitaManejador programar,
        SolicitarVerificacionCitaManejador solicitarVerificacion,
        ConfirmarYReservarCitaPacienteManejador reservarPaciente,
        IRepositorioCitas citas,
        IRepositorioOdontologos odontologos,
        IRepositorioCorreos correos,
        IRepositorioUsuarios usuarios,
        IServicioCifrado cifrado,
        IServicioAuditoria auditoria,
        ClinicaDbContext db)
    {
        _programar = programar;
        _solicitarVerificacion = solicitarVerificacion;
        _reservarPaciente = reservarPaciente;
        _citas = citas;
        _odontologos = odontologos;
        _correos = correos;
        _usuarios = usuarios;
        _cifrado = cifrado;
        _auditoria = auditoria;
        _db = db;
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var esPaciente = EsUsuarioPaciente();
        var correoUsuario = ObtenerCorreoJwt();

        var operatorios = await _db.Operatorios.ToDictionaryAsync(o => o.Id, o => o.Nombre, ct);
        var lista = await _citas.ListarRecientesAsync(100, ct);

        if (esPaciente && !string.IsNullOrWhiteSpace(correoUsuario))
        {
            lista = lista
                .Where(c => string.Equals(c.CorreoPaciente, correoUsuario, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return Ok(lista.Select(c => new
        {
            c.Id,
            c.PacienteId,
            c.OdontologoId,
            c.OperatorioId,
            Operatorio = operatorios.GetValueOrDefault(c.OperatorioId, "Operatorio clínico"),
            c.NombrePaciente,
            c.CorreoPaciente,
            c.NombreOdontologo,
            c.CorreoOdontologo,
            c.Procedimiento,
            c.ValorConsulta,
            c.FechaInicio,
            c.FechaFin,
            Estado = c.Estado.ToString(),
            c.MotivoCancelacion,
            c.VerificadaHumano,
            c.CanalVerificacion,
            c.ConfirmarAntesDe,
            c.CompromisoAsistenciaAceptado,
            c.ConfirmadaEn
        }));
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN,ODONTOLOGO,RECEPCION,AUXILIAR")]
    public async Task<IActionResult> Programar([FromBody] ProgramarCitaComando comando, CancellationToken ct)
    {
        var resultado = await _programar.EjecutarAsync(comando, ct);
        return Created($"/api/v1/citas/{resultado.Id}", resultado);
    }

    [HttpPost("solicitar-verificacion")]
    [Authorize]
    [EnableRateLimiting("anti-bot-publico")]
    public async Task<IActionResult> SolicitarVerificacion(
        [FromBody] SolicitarVerificacionCitaSolicitud solicitud,
        CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var usuarioId))
            return Unauthorized();

        var usuario = await _usuarios.ObtenerPorIdAsync(usuarioId, ct);
        if (usuario is null)
            return Unauthorized();

        var docHash = _cifrado.CalcularHashSha256(solicitud.DocumentoIdentidad.Trim());
        var paciente = await _db.Pacientes.FirstOrDefaultAsync(p => p.DocumentoIdentidadHash == docHash, ct);
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        var resultado = await _solicitarVerificacion.EjecutarAsync(
            new SolicitarVerificacionCitaComando(
                usuario.Id,
                usuario.NombreCompleto,
                usuario.Correo,
                paciente?.Id,
                solicitud.DocumentoIdentidad,
                solicitud.TelefonoWhatsapp,
                solicitud.OdontologoId,
                solicitud.OperatorioId,
                solicitud.FechaInicio,
                solicitud.FechaFin,
                solicitud.Procedimiento,
                new RespuestaDesafioHumano(
                    solicitud.DesafioId,
                    solicitud.DesafioEmitidoEn,
                    solicitud.DesafioFirma,
                    solicitud.RespuestaDesafio,
                    solicitud.CampoTrampa,
                    solicitud.TurnstileToken),
                ip),
            ct);

        return Ok(resultado);
    }

    [HttpPost("reservar-paciente")]
    [Authorize]
    [EnableRateLimiting("anti-bot-publico")]
    public async Task<IActionResult> ReservarPaciente(
        [FromBody] ReservarCitaPacienteSolicitud solicitud,
        CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var usuarioId))
            return Unauthorized();

        var usuario = await _usuarios.ObtenerPorIdAsync(usuarioId, ct);
        if (usuario is null)
            return Unauthorized();

        var docPlano = solicitud.DocumentoIdentidad.Trim();
        var docHash = _cifrado.CalcularHashSha256(docPlano);
        var telCifrado = _cifrado.Cifrar(solicitud.TelefonoWhatsapp.Trim());
        var paciente = await _db.Pacientes.FirstOrDefaultAsync(p => p.DocumentoIdentidadHash == docHash, ct);

        if (paciente is null)
        {
            var partes = usuario.NombreCompleto.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            var nombres = partes.Length > 0 ? partes[0] : "Paciente";
            var apellidos = partes.Length > 1 ? partes[1] : "Portal";

            paciente = Paciente.Registrar(
                Guid.NewGuid(),
                docHash,
                _cifrado.Cifrar(docPlano),
                nombres,
                apellidos,
                new DateOnly(1990, 1, 1),
                SexoBiologico.NoEspecificado,
                telCifrado,
                _cifrado.Cifrar(usuario.Correo),
                null,
                null,
                DateOnly.FromDateTime(DateTime.UtcNow));

            await _db.Pacientes.AddAsync(paciente, ct);
            await _db.SaveChangesAsync(ct);
        }

        var infoOdont = await _odontologos.ObtenerPorIdAsync(solicitud.OdontologoId, ct);
        var infoOp = await _db.Operatorios.FirstOrDefaultAsync(o => o.Id == solicitud.OperatorioId, ct);
        var procCatalogo = await _db.CatalogoProcedimientos
            .FirstOrDefaultAsync(p => p.Nombre == solicitud.Procedimiento.Trim(), ct);
        var valorFinal = procCatalogo?.TarifaBase ?? solicitud.ValorConsulta;

        var resultado = await _reservarPaciente.EjecutarAsync(
            new ConfirmarYReservarCitaPacienteComando(
                usuario.Id,
                solicitud.VerificacionId,
                solicitud.CodigoOtp,
                solicitud.AceptaCompromisoAsistencia,
                paciente.Id,
                usuario.NombreCompleto,
                usuario.Correo,
                solicitud.TelefonoWhatsapp.Trim(),
                telCifrado,
                solicitud.OdontologoId,
                solicitud.OperatorioId,
                solicitud.FechaInicio,
                solicitud.FechaFin,
                solicitud.Procedimiento,
                valorFinal,
                infoOdont?.NombreCompleto,
                infoOdont?.Correo,
                infoOdont?.Especialidad,
                infoOp?.Nombre),
            ct);

        return Created($"/api/v1/citas/{resultado.Id}", resultado);
    }

    [HttpPatch("{citaId:guid}/confirmar")]
    [Authorize]
    public async Task<IActionResult> Confirmar(Guid citaId, CancellationToken ct)
    {
        var cita = await _citas.ObtenerPorIdAsync(citaId, ct);
        if (cita is null)
            return NotFound(new { codigo = "CITA_NO_ENCONTRADA", mensaje = "La cita indicada no existe." });

        if (!PuedeGestionarCita(cita.CorreoPaciente))
            return Forbid();

        cita.Confirmar();
        await _db.SaveChangesAsync(ct);
        await _auditoria.RegistrarAsync("CONFIRM", "Cita", cita.Id.ToString(), cancellationToken: ct);
        return Ok(new { cita.Id, Estado = cita.Estado.ToString(), cita.ConfirmadaEn });
    }

    [HttpPatch("{citaId:guid}/reprogramar")]
    [Authorize]
    public async Task<IActionResult> Reprogramar(
        Guid citaId,
        [FromBody] ReprogramarCitaSolicitud solicitud,
        CancellationToken ct)
    {
        var cita = await _citas.ObtenerPorIdAsync(citaId, ct);
        if (cita is null)
            return NotFound(new { codigo = "CITA_NO_ENCONTRADA", mensaje = "La cita indicada no existe." });

        if (!PuedeGestionarCita(cita.CorreoPaciente))
            return Forbid();

        var odontologoId = solicitud.OdontologoId ?? cita.OdontologoId;
        var operatorioId = solicitud.OperatorioId ?? cita.OperatorioId;

        var hayTraslape = await _citas.ExisteTraslapeExcluyendoAsync(
            cita.Id,
            odontologoId,
            operatorioId,
            solicitud.NuevaFechaInicio,
            solicitud.NuevaFechaFin,
            ct);

        if (hayTraslape)
            return Conflict(new { codigo = "HORARIO_OCUPADO", mensaje = "Existe un traslape con otra cita en ese horario." });

        var infoOdont = await _odontologos.ObtenerPorIdAsync(odontologoId, ct);
        cita.Reprogramar(
            solicitud.NuevaFechaInicio,
            solicitud.NuevaFechaFin,
            odontologoId,
            infoOdont?.NombreCompleto,
            infoOdont?.Correo,
            operatorioId);

        await _db.AlertasOperativas.AddAsync(
            AlertaOperativa.Crear(
                Guid.NewGuid(),
                TipoAlertaOperativa.SolicitudReprogramacion,
                SeveridadAlerta.Media,
                "Cita",
                cita.Id,
                "Cita reprogramada",
                $"{cita.NombrePaciente ?? "Paciente"} reprogramada al {cita.FechaInicio:yyyy-MM-dd HH:mm}. {solicitud.Nota}".Trim()),
            ct);

        await _db.SaveChangesAsync(ct);
        await _auditoria.RegistrarAsync("RESCHEDULE", "Cita", cita.Id.ToString(), cancellationToken: ct);

        return Ok(new
        {
            cita.Id,
            cita.FechaInicio,
            cita.FechaFin,
            cita.OdontologoId,
            cita.NombreOdontologo,
            Estado = cita.Estado.ToString()
        });
    }

    [HttpPatch("{citaId:guid}/cancelar")]
    [Authorize]
    public async Task<IActionResult> Cancelar(
        Guid citaId,
        [FromBody] CancelarCitaSolicitud solicitud,
        CancellationToken ct)
    {
        var cita = await _citas.ObtenerPorIdAsync(citaId, ct);
        if (cita is null)
            return NotFound(new { codigo = "CITA_NO_ENCONTRADA", mensaje = "La cita indicada no existe." });

        if (!PuedeGestionarCita(cita.CorreoPaciente))
            return Forbid();

        cita.Cancelar(solicitud.Motivo);

        await _db.AlertasOperativas.AddAsync(
            AlertaOperativa.Crear(
                Guid.NewGuid(),
                TipoAlertaOperativa.CitaRechazadaPorPaciente,
                SeveridadAlerta.Media,
                "Cita",
                cita.Id,
                "Cita cancelada",
                $"{cita.NombrePaciente ?? "Paciente"}: {cita.MotivoCancelacion}"),
            ct);

        await _db.SaveChangesAsync(ct);
        await _auditoria.RegistrarAsync("CANCEL", "Cita", cita.Id.ToString(), cancellationToken: ct);

        return Ok(new { cita.Id, Estado = cita.Estado.ToString(), cita.MotivoCancelacion });
    }

    [HttpPatch("{citaId:guid}/inasistencia")]
    [Authorize(Roles = "ADMIN,ODONTOLOGO,RECEPCION")]
    public async Task<IActionResult> RegistrarInasistencia(
        Guid citaId,
        [FromBody] InasistenciaCitaSolicitud? solicitud,
        CancellationToken ct)
    {
        var cita = await _citas.ObtenerPorIdAsync(citaId, ct);
        if (cita is null)
            return NotFound(new { codigo = "CITA_NO_ENCONTRADA", mensaje = "La cita indicada no existe." });

        cita.RegistrarInasistencia(solicitud?.Observacion);
        await _db.SaveChangesAsync(ct);

        var totalRecientes = await _citas.ContarInasistenciasRecientesAsync(
            cita.PacienteId,
            DateTimeOffset.UtcNow.AddDays(-90),
            ct);

        if (totalRecientes >= PoliticaAntifraudeCitas.MaxInasistenciasUltimos90Dias)
        {
            await _db.AlertasOperativas.AddAsync(
                AlertaOperativa.Crear(
                    Guid.NewGuid(),
                    TipoAlertaOperativa.CitaRechazadaPorPaciente,
                    SeveridadAlerta.Alta,
                    "Paciente",
                    cita.PacienteId,
                    "Restriccion preventiva por inasistencias",
                    $"{cita.NombrePaciente ?? "Paciente"} acumula {totalRecientes} inasistencias en los ultimos 90 dias."),
                ct);
            await _db.SaveChangesAsync(ct);
        }

        await _auditoria.RegistrarAsync("NO_SHOW", "Cita", cita.Id.ToString(), cancellationToken: ct);
        return Ok(new
        {
            cita.Id,
            Estado = cita.Estado.ToString(),
            inasistenciasUltimos90Dias = totalRecientes
        });
    }

    [HttpGet("odontologos")]
    [AllowAnonymous]
    public async Task<IActionResult> ListarOdontologos(CancellationToken ct)
    {
        var lista = await _odontologos.ListarActivosAsync(ct);
        return Ok(lista);
    }

    [HttpGet("correos")]
    [Authorize]
    public async Task<IActionResult> ListarCorreos(CancellationToken ct)
    {
        var lista = await _correos.ListarRecientesAsync(50, ct);
        return Ok(lista.Select(r => new
        {
            r.Id,
            r.CitaId,
            TipoDestinatario = r.TipoDestinatario.ToString(),
            r.CorreoDestino,
            r.Asunto,
            Estado = r.Estado.ToString(),
            r.IdMensaje,
            r.DetalleError,
            r.EnviadoEn
        }));
    }

    private bool EsUsuarioPaciente()
    {
        var rol = User.FindFirstValue(ClaimTypes.Role) ?? "PACIENTE";
        return string.Equals(rol, "PACIENTE", StringComparison.OrdinalIgnoreCase);
    }

    private string ObtenerCorreoJwt()
        => (User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email") ?? "").Trim().ToLowerInvariant();

    private bool PuedeGestionarCita(string? correoPacienteCita)
    {
        if (!EsUsuarioPaciente())
            return true;

        var correoJwt = ObtenerCorreoJwt();
        return !string.IsNullOrWhiteSpace(correoJwt)
               && string.Equals(correoPacienteCita, correoJwt, StringComparison.OrdinalIgnoreCase);
    }
}
