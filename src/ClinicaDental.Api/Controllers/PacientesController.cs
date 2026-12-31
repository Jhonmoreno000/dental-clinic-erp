using System.Security.Claims;
using System.Text.Json;
using ClinicaDental.Aplicacion.Pacientes;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Clinica;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Api.Controllers;

public sealed record RegistrarPacienteApiSolicitud(
    string DocumentoIdentidad,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    SexoBiologico SexoBiologico,
    string Telefono,
    string? Correo = null,
    string? AlertaMedica = null,
    string? NombreAcudiente = null,
    string? TelefonoAcudiente = null);

public sealed record ActualizarAlertaPacienteSolicitud(string AlertaMedica);

[ApiController]
[Route("api/v1/pacientes")]
[Authorize(Roles = "ADMIN,ODONTOLOGO,RECEPCION,AUXILIAR,FACTURACION")]
public sealed class PacientesController : ControllerBase
{
    private readonly RegistrarPacienteManejador _registrar;
    private readonly IRepositorioPacientes _repositorio;
    private readonly IServicioCifrado _cifrado;
    private readonly IServicioAuditoria _auditoria;
    private readonly ClinicaDbContext _db;

    public PacientesController(
        RegistrarPacienteManejador registrar,
        IRepositorioPacientes repositorio,
        IServicioCifrado cifrado,
        IServicioAuditoria auditoria,
        ClinicaDbContext db)
    {
        _registrar = registrar;
        _repositorio = repositorio;
        _cifrado = cifrado;
        _auditoria = auditoria;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var pacientes = await _repositorio.ListarRecientesAsync(100, ct);
        var historias = await _db.HistoriasClinicas
            .ToDictionaryAsync(h => h.PacienteId, ct);

        return Ok(pacientes.Select(p =>
        {
            historias.TryGetValue(p.Id, out var historia);
            return new
            {
                p.Id,
                p.Nombres,
                p.Apellidos,
                NombreCompleto = $"{p.Nombres} {p.Apellidos}".Trim(),
                DocumentoIdentidad = _cifrado.Descifrar(p.DocumentoIdentidadCifrado),
                Telefono = _cifrado.Descifrar(p.TelefonoCifrado),
                Correo = p.CorreoCifrado is { Length: > 0 } ? _cifrado.Descifrar(p.CorreoCifrado) : string.Empty,
                p.FechaNacimiento,
                SexoBiologico = p.SexoBiologico.ToString(),
                TieneAlertaRiesgo = historia?.TieneAlertaRiesgo ?? false,
                AlertaMedica = string.IsNullOrWhiteSpace(historia?.ResumenAlerta)
                    ? "Sin alergias registradas"
                    : historia.ResumenAlerta,
                p.CreadoEn
            };
        }));
    }

    [HttpPost]
    public async Task<IActionResult> Registrar([FromBody] RegistrarPacienteApiSolicitud solicitud, CancellationToken ct)
    {
        var resultado = await _registrar.EjecutarAsync(
            new RegistrarPacienteComando(
                solicitud.DocumentoIdentidad,
                solicitud.Nombres,
                solicitud.Apellidos,
                solicitud.FechaNacimiento,
                solicitud.SexoBiologico,
                solicitud.Telefono,
                solicitud.Correo,
                solicitud.NombreAcudiente,
                solicitud.TelefonoAcudiente),
            ct);

        var alertaTexto = string.IsNullOrWhiteSpace(solicitud.AlertaMedica)
            ? "Sin alergias registradas"
            : solicitud.AlertaMedica.Trim();

        var tieneAlerta = !alertaTexto.Contains("sin alergias", StringComparison.OrdinalIgnoreCase)
            && !alertaTexto.Contains("ninguna", StringComparison.OrdinalIgnoreCase);

        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (Guid.TryParse(sub, out var usuarioId))
        {
            await _db.HistoriasClinicas.AddAsync(new HistoriaClinicaPg
            {
                Id = Guid.NewGuid(),
                PacienteId = resultado.Id,
                AlergiasJson = tieneAlerta ? JsonSerializer.Serialize(new[] { alertaTexto }) : "[]",
                TieneAlertaRiesgo = tieneAlerta,
                ResumenAlerta = alertaTexto,
                ActualizadoPor = usuarioId,
                ActualizadoEn = DateTimeOffset.UtcNow,
                Version = 1
            }, ct);

            if (tieneAlerta)
            {
                await _db.AlertasOperativas.AddAsync(
                    AlertaOperativa.Crear(
                        Guid.NewGuid(),
                        TipoAlertaOperativa.SeguimientoInasistencia,
                        SeveridadAlerta.Alta,
                        "Paciente",
                        resultado.Id,
                        "Alerta médica registrada",
                        $"{resultado.Nombres} {resultado.Apellidos}: {alertaTexto}"),
                    ct);
            }

            await _db.SaveChangesAsync(ct);
        }

        return CreatedAtAction(nameof(ObtenerPorId), new { pacienteId = resultado.Id }, new
        {
            resultado.Id,
            resultado.Nombres,
            resultado.Apellidos,
            AlertaMedica = alertaTexto,
            TieneAlertaRiesgo = tieneAlerta
        });
    }

    [HttpGet("{pacienteId:guid}")]
    public async Task<IActionResult> ObtenerPorId(Guid pacienteId, CancellationToken ct)
    {
        var paciente = await _repositorio.ObtenerPorIdAsync(pacienteId, ct);
        if (paciente is null)
            return NotFound(new { codigo = "PACIENTE_NO_ENCONTRADO" });

        var historia = await _db.HistoriasClinicas.FirstOrDefaultAsync(h => h.PacienteId == pacienteId, ct);

        return Ok(new
        {
            paciente.Id,
            paciente.Nombres,
            paciente.Apellidos,
            NombreCompleto = $"{paciente.Nombres} {paciente.Apellidos}".Trim(),
            DocumentoIdentidad = _cifrado.Descifrar(paciente.DocumentoIdentidadCifrado),
            Telefono = _cifrado.Descifrar(paciente.TelefonoCifrado),
            Correo = paciente.CorreoCifrado is { Length: > 0 } ? _cifrado.Descifrar(paciente.CorreoCifrado) : string.Empty,
            paciente.FechaNacimiento,
            SexoBiologico = paciente.SexoBiologico.ToString(),
            TieneAlertaRiesgo = historia?.TieneAlertaRiesgo ?? false,
            AlertaMedica = string.IsNullOrWhiteSpace(historia?.ResumenAlerta)
                ? "Sin alergias registradas"
                : historia.ResumenAlerta,
            paciente.CreadoEn
        });
    }

    [HttpPatch("{pacienteId:guid}/alerta")]
    public async Task<IActionResult> ActualizarAlerta(
        Guid pacienteId,
        [FromBody] ActualizarAlertaPacienteSolicitud solicitud,
        CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var usuarioId))
            return Unauthorized();

        var alertaTexto = string.IsNullOrWhiteSpace(solicitud.AlertaMedica)
            ? "Sin alergias registradas"
            : solicitud.AlertaMedica.Trim();

        var tieneAlerta = !alertaTexto.Contains("sin alergias", StringComparison.OrdinalIgnoreCase)
            && !alertaTexto.Contains("ninguna", StringComparison.OrdinalIgnoreCase);

        var historia = await _db.HistoriasClinicas.FirstOrDefaultAsync(h => h.PacienteId == pacienteId, ct);
        if (historia is null)
        {
            historia = new HistoriaClinicaPg
            {
                Id = Guid.NewGuid(),
                PacienteId = pacienteId,
                AlergiasJson = tieneAlerta ? JsonSerializer.Serialize(new[] { alertaTexto }) : "[]",
                TieneAlertaRiesgo = tieneAlerta,
                ResumenAlerta = alertaTexto,
                ActualizadoPor = usuarioId,
                ActualizadoEn = DateTimeOffset.UtcNow,
                Version = 1
            };
            await _db.HistoriasClinicas.AddAsync(historia, ct);
        }
        else
        {
            historia.AlergiasJson = tieneAlerta ? JsonSerializer.Serialize(new[] { alertaTexto }) : "[]";
            historia.TieneAlertaRiesgo = tieneAlerta;
            historia.ResumenAlerta = alertaTexto;
            historia.ActualizadoPor = usuarioId;
            historia.ActualizadoEn = DateTimeOffset.UtcNow;
            historia.Version++;
        }

        await _db.SaveChangesAsync(ct);
        await _auditoria.RegistrarAsync("UPDATE", "HistoriaClinica", pacienteId.ToString(), cancellationToken: ct);
        return Ok(new { pacienteId, AlertaMedica = alertaTexto, TieneAlertaRiesgo = tieneAlerta });
    }
}
