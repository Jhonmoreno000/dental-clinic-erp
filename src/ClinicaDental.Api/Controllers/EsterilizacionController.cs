using System.Security.Claims;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Inventario;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Api.Controllers;

public sealed record RegistrarCicloEsterilizacionSolicitud(
    string CodigoAutoclave,
    string CodigoLote,
    decimal TemperaturaC,
    decimal PresionKpa,
    bool IndicadorBiologicoOk,
    DateOnly FechaExpiracion);

[ApiController]
[Route("api/v1/esterilizacion")]
[Authorize]
public sealed class EsterilizacionController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly IServicioAuditoria _auditoria;

    public EsterilizacionController(ClinicaDbContext db, IServicioAuditoria auditoria)
    {
        _db = db;
        _auditoria = auditoria;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var ciclos = await _db.CiclosEsterilizacion
            .OrderByDescending(c => c.FechaCiclo)
            .Take(100)
            .ToListAsync(ct);

        return Ok(ciclos.Select(c => new
        {
            c.Id,
            c.CodigoAutoclave,
            c.CodigoLote,
            c.FechaCiclo,
            c.TemperaturaC,
            c.PresionKpa,
            c.IndicadorBiologicoOk,
            c.FechaExpiracion,
            Vigente = c.IndicadorBiologicoOk && c.FechaExpiracion >= hoy
        }));
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN,ODONTOLOGO,AUXILIAR")]
    public async Task<IActionResult> Registrar(
        [FromBody] RegistrarCicloEsterilizacionSolicitud solicitud,
        CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var operadorId))
            return Unauthorized();

        var loteNormalizado = (solicitud.CodigoLote ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(loteNormalizado))
            return BadRequest(new { codigo = "LOTE_REQUERIDO", mensaje = "Debe indicar el código del lote." });

        if (await _db.CiclosEsterilizacion.AnyAsync(c => c.CodigoLote == loteNormalizado, ct))
            return Conflict(new { codigo = "LOTE_DUPLICADO", mensaje = $"Ya existe un ciclo registrado para el lote {loteNormalizado}." });

        var ciclo = CicloEsterilizacion.Registrar(
            Guid.NewGuid(),
            solicitud.CodigoAutoclave,
            loteNormalizado,
            DateTimeOffset.UtcNow,
            solicitud.TemperaturaC,
            solicitud.PresionKpa,
            solicitud.IndicadorBiologicoOk,
            solicitud.FechaExpiracion,
            operadorId);

        await _db.CiclosEsterilizacion.AddAsync(ciclo, ct);
        await _db.SaveChangesAsync(ct);
        await _auditoria.RegistrarAsync("CREATE", "CicloEsterilizacion", ciclo.Id.ToString(), cancellationToken: ct);

        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        return Created($"/api/v1/esterilizacion/{ciclo.Id}", new
        {
            ciclo.Id,
            ciclo.CodigoAutoclave,
            ciclo.CodigoLote,
            ciclo.FechaCiclo,
            ciclo.TemperaturaC,
            ciclo.PresionKpa,
            ciclo.IndicadorBiologicoOk,
            ciclo.FechaExpiracion,
            Vigente = ciclo.IndicadorBiologicoOk && ciclo.FechaExpiracion >= hoy
        });
    }

    [HttpPatch("{cicloId:guid}/renovar")]
    [Authorize(Roles = "ADMIN,ODONTOLOGO,AUXILIAR")]
    public async Task<IActionResult> Renovar(Guid cicloId, CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var operadorId))
            return Unauthorized();

        var anterior = await _db.CiclosEsterilizacion.FirstOrDefaultAsync(c => c.Id == cicloId, ct);
        if (anterior is null)
            return NotFound(new { codigo = "CICLO_NO_ENCONTRADO", mensaje = "El ciclo indicado no existe." });

        var nuevoLote = $"{anterior.CodigoLote}-R{DateTime.UtcNow:MMdd}";
        var sufijo = 1;
        while (await _db.CiclosEsterilizacion.AnyAsync(c => c.CodigoLote == nuevoLote, ct))
        {
            sufijo++;
            nuevoLote = $"{anterior.CodigoLote}-R{DateTime.UtcNow:MMdd}{sufijo}";
        }

        var renovado = CicloEsterilizacion.Registrar(
            Guid.NewGuid(),
            anterior.CodigoAutoclave,
            nuevoLote,
            DateTimeOffset.UtcNow,
            anterior.TemperaturaC,
            anterior.PresionKpa,
            true,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            operadorId);

        await _db.CiclosEsterilizacion.AddAsync(renovado, ct);
        await _db.SaveChangesAsync(ct);
        await _auditoria.RegistrarAsync("RENEW", "CicloEsterilizacion", renovado.Id.ToString(), cancellationToken: ct);

        return Ok(new
        {
            renovado.Id,
            renovado.CodigoAutoclave,
            renovado.CodigoLote,
            renovado.FechaCiclo,
            renovado.TemperaturaC,
            renovado.PresionKpa,
            renovado.IndicadorBiologicoOk,
            renovado.FechaExpiracion,
            Vigente = true
        });
    }
}
