using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/catalogo")]
public sealed class CatalogoController : ControllerBase
{
    private readonly ClinicaDbContext _db;

    public CatalogoController(ClinicaDbContext db) => _db = db;

    [HttpGet("procedimientos")]
    [AllowAnonymous]
    public async Task<IActionResult> ListarProcedimientos(CancellationToken ct)
    {
        var items = await _db.CatalogoProcedimientos
            .Where(p => p.Activo)
            .OrderBy(p => p.Especialidad)
            .ThenBy(p => p.CodigoEstandar)
            .Select(p => new
            {
                p.Id,
                p.CodigoEstandar,
                p.Especialidad,
                p.Nombre,
                p.DuracionBaseMin,
                p.TarifaBase,
                p.RequiereConsentimiento
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("operatorios")]
    [AllowAnonymous]
    public async Task<IActionResult> ListarOperatorios(CancellationToken ct)
    {
        var items = await _db.Operatorios
            .Where(o => o.Activo)
            .OrderBy(o => o.Codigo)
            .Select(o => new { o.Id, o.Codigo, o.Nombre })
            .ToListAsync(ct);

        return Ok(items);
    }
}
