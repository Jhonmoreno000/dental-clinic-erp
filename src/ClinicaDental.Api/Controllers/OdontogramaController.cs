using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Api.Controllers;

public sealed record RegistrarHallazgoOdontogramaSolicitud(
    short CodigoDienteFdi,
    string Superficie,
    string CodigoCondicion,
    string? NotasClinicas = null);

[ApiController]
[Route("api/v1/pacientes/{pacienteId:guid}/odontograma")]
[Authorize]
public sealed class OdontogramaController : ControllerBase
{
    private static readonly HashSet<string> SuperficiesValidas = new(StringComparer.OrdinalIgnoreCase)
    {
        "M", "D", "O", "I", "V", "L", "RAIZ", "COMPLETO"
    };

    private static readonly HashSet<string> CondicionesValidas = new(StringComparer.OrdinalIgnoreCase)
    {
        "CARIES", "RESINA", "CARILLA", "ENDODONCIA", "IMPLANTE", "CORONA", "AUSENTE"
    };

    private readonly ClinicaDbContext _db;
    private readonly IServicioAuditoria _auditoria;

    public OdontogramaController(ClinicaDbContext db, IServicioAuditoria auditoria)
    {
        _db = db;
        _auditoria = auditoria;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(Guid pacienteId, CancellationToken ct)
    {
        var items = await _db.RegistrosOdontograma
            .Where(r => r.PacienteId == pacienteId)
            .OrderByDescending(r => r.RegistradoEn)
            .Select(r => new
            {
                r.Id,
                r.PacienteId,
                r.CodigoDienteFdi,
                r.Superficie,
                r.CodigoCondicion,
                r.NotasClinicas,
                r.RegistradoEn
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN,ODONTOLOGO,AUXILIAR")]
    public async Task<IActionResult> Registrar(
        Guid pacienteId,
        [FromBody] RegistrarHallazgoOdontogramaSolicitud solicitud,
        CancellationToken ct)
    {
        var existePaciente = await _db.Pacientes.AnyAsync(p => p.Id == pacienteId, ct);
        if (!existePaciente)
            return NotFound(new { codigo = "PACIENTE_NO_ENCONTRADO", mensaje = "El paciente indicado no existe." });

        if (solicitud.CodigoDienteFdi is < 11 or > 85)
            return BadRequest(new { codigo = "FDI_INVALIDO", mensaje = "El código FDI debe estar entre 11 y 85." });

        var superficie = (solicitud.Superficie ?? "").Trim().ToUpperInvariant();
        if (!SuperficiesValidas.Contains(superficie))
            return BadRequest(new { codigo = "SUPERFICIE_INVALIDA", mensaje = "La superficie dental indicada no es válida." });

        var condicion = (solicitud.CodigoCondicion ?? "").Trim().ToUpperInvariant();
        if (!CondicionesValidas.Contains(condicion))
            return BadRequest(new { codigo = "CONDICION_INVALIDA", mensaje = "La condición dental indicada no es válida." });

        var previos = await _db.RegistrosOdontograma
            .Where(r => r.PacienteId == pacienteId && r.CodigoDienteFdi == solicitud.CodigoDienteFdi)
            .ToListAsync(ct);

        var aEliminar = superficie == "COMPLETO"
            ? previos
            : previos.Where(r => r.Superficie == superficie || r.Superficie == "COMPLETO").ToList();

        if (aEliminar.Count > 0)
            _db.RegistrosOdontograma.RemoveRange(aEliminar);

        var nuevo = new RegistroOdontogramaPg
        {
            Id = Guid.NewGuid(),
            PacienteId = pacienteId,
            EncuentroId = null,
            CodigoDienteFdi = solicitud.CodigoDienteFdi,
            Superficie = superficie,
            CodigoCondicion = condicion,
            NotasClinicas = string.IsNullOrWhiteSpace(solicitud.NotasClinicas) ? null : solicitud.NotasClinicas.Trim(),
            RegistradoEn = DateTimeOffset.UtcNow
        };

        await _db.RegistrosOdontograma.AddAsync(nuevo, ct);
        await _db.SaveChangesAsync(ct);
        await _auditoria.RegistrarAsync("CREATE", "Odontograma", nuevo.Id.ToString(), cancellationToken: ct);

        return Created($"/api/v1/pacientes/{pacienteId}/odontograma/{nuevo.Id}", new
        {
            nuevo.Id,
            nuevo.PacienteId,
            nuevo.CodigoDienteFdi,
            nuevo.Superficie,
            nuevo.CodigoCondicion,
            nuevo.NotasClinicas,
            nuevo.RegistradoEn
        });
    }

    [HttpDelete("{hallazgoId:guid}")]
    [Authorize(Roles = "ADMIN,ODONTOLOGO")]
    public async Task<IActionResult> Eliminar(Guid pacienteId, Guid hallazgoId, CancellationToken ct)
    {
        var hallazgo = await _db.RegistrosOdontograma
            .FirstOrDefaultAsync(r => r.Id == hallazgoId && r.PacienteId == pacienteId, ct);

        if (hallazgo is null)
            return NotFound(new { codigo = "HALLAZGO_NO_ENCONTRADO", mensaje = "El hallazgo indicado no existe." });

        _db.RegistrosOdontograma.Remove(hallazgo);
        await _db.SaveChangesAsync(ct);
        await _auditoria.RegistrarAsync("DELETE", "Odontograma", hallazgoId.ToString(), cancellationToken: ct);

        return NoContent();
    }

    [HttpDelete]
    [Authorize(Roles = "ADMIN,ODONTOLOGO")]
    public async Task<IActionResult> LimpiarPaciente(Guid pacienteId, CancellationToken ct)
    {
        var hallazgos = await _db.RegistrosOdontograma
            .Where(r => r.PacienteId == pacienteId)
            .ToListAsync(ct);

        if (hallazgos.Count > 0)
        {
            _db.RegistrosOdontograma.RemoveRange(hallazgos);
            await _db.SaveChangesAsync(ct);
            await _auditoria.RegistrarAsync("CLEAR", "Odontograma", pacienteId.ToString(), cancellationToken: ct);
        }

        return NoContent();
    }
}
