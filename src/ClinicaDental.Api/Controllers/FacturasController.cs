using System.Security.Claims;
using ClinicaDental.Aplicacion.Facturacion;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Facturacion;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Api.Controllers;

public sealed record CrearFacturaSolicitud(
    Guid PacienteId,
    string Procedimiento,
    decimal Monto,
    MetodoPago MetodoPago,
    string? CodigoReferencia = null,
    bool RegistrarPagoInmediato = true);

public sealed record RegistrarPagoSolicitud(MetodoPago Metodo, decimal Monto, string? CodigoReferencia, Guid RecibidoPor);

[ApiController]
[Route("api/v1/facturas")]
[Authorize]
public sealed class FacturasController : ControllerBase
{
    private readonly RegistrarPagoManejador _registrarPago;
    private readonly ClinicaDbContext _db;
    private readonly IServicioCifrado _cifrado;
    private readonly IServicioAuditoria _auditoria;

    public FacturasController(
        RegistrarPagoManejador registrarPago,
        ClinicaDbContext db,
        IServicioCifrado cifrado,
        IServicioAuditoria auditoria)
    {
        _registrarPago = registrarPago;
        _db = db;
        _cifrado = cifrado;
        _auditoria = auditoria;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var rol = User.FindFirstValue(ClaimTypes.Role) ?? "PACIENTE";
        var esPaciente = string.Equals(rol, "PACIENTE", StringComparison.OrdinalIgnoreCase);
        var correoUsuario = (User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email") ?? "").Trim().ToLowerInvariant();

        var pacientes = await _db.Pacientes.ToDictionaryAsync(p => p.Id, ct);
        var facturas = await _db.Facturas
            .OrderByDescending(f => f.EmitidaEn)
            .Take(100)
            .ToListAsync(ct);

        if (esPaciente && !string.IsNullOrWhiteSpace(correoUsuario))
        {
            facturas = facturas.Where(f =>
            {
                if (!pacientes.TryGetValue(f.PacienteId, out var pac) || pac.CorreoCifrado is null) return false;
                return string.Equals(_cifrado.Descifrar(pac.CorreoCifrado), correoUsuario, StringComparison.OrdinalIgnoreCase);
            }).ToList();
        }

        var facturaIds = facturas.Select(f => f.Id).ToList();
        var lineas = await _db.LineasFactura
            .Where(l => facturaIds.Contains(l.FacturaId))
            .ToListAsync(ct);
        var pagos = await _db.Pagos
            .Where(p => facturaIds.Contains(p.FacturaId))
            .OrderByDescending(p => p.RecibidoEn)
            .ToListAsync(ct);

        return Ok(facturas.Select(f =>
        {
            var nombrePaciente = pacientes.TryGetValue(f.PacienteId, out var p)
                ? $"{p.Nombres} {p.Apellidos}".Trim()
                : "Paciente";
            var procedimiento = lineas.FirstOrDefault(l => l.FacturaId == f.Id)?.Descripcion ?? "Servicio odontológico";
            var metodo = pagos.FirstOrDefault(pg => pg.FacturaId == f.Id)?.Metodo.ToString() ?? "Pendiente";

            return new
            {
                f.Id,
                f.NumeroFactura,
                f.PacienteId,
                Paciente = nombrePaciente,
                Procedimiento = procedimiento,
                MetodoPago = metodo,
                f.Subtotal,
                f.Impuestos,
                f.Total,
                f.MontoPagado,
                Estado = f.Estado.ToString(),
                f.EmitidaEn
            };
        }));
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN,FACTURACION,RECEPCION,ODONTOLOGO")]
    public async Task<IActionResult> Crear([FromBody] CrearFacturaSolicitud solicitud, CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var usuarioId))
            return Unauthorized();

        var paciente = await _db.Pacientes.FirstOrDefaultAsync(p => p.Id == solicitud.PacienteId, ct);
        if (paciente is null)
            return NotFound(new { codigo = "PACIENTE_NO_ENCONTRADO", mensaje = "El paciente indicado no existe." });

        if (solicitud.Monto <= 0)
            return BadRequest(new { codigo = "MONTO_INVALIDO", mensaje = "El monto debe ser mayor que cero." });

        var correlativo = await _db.Facturas.CountAsync(ct) + 1001;
        var numero = $"FAC-{DateTime.UtcNow:yyyy}-{correlativo}";
        while (await _db.Facturas.AnyAsync(f => f.NumeroFactura == numero, ct))
        {
            correlativo++;
            numero = $"FAC-{DateTime.UtcNow:yyyy}-{correlativo}";
        }

        var factura = Factura.CrearBorrador(Guid.NewGuid(), numero, solicitud.PacienteId);
        factura.AgregarLinea(Guid.NewGuid(), null, solicitud.Procedimiento, 1, solicitud.Monto);
        factura.Emitir();

        var lineas = factura.Lineas.ToList();
        var pagos = new List<Pago>();
        if (solicitud.RegistrarPagoInmediato)
        {
            var pago = factura.RegistrarPago(
                Guid.NewGuid(),
                solicitud.MetodoPago,
                solicitud.Monto,
                solicitud.CodigoReferencia,
                usuarioId);
            pagos.Add(pago);
        }

        await _db.Facturas.AddAsync(factura, ct);
        await _db.LineasFactura.AddRangeAsync(lineas, ct);
        if (pagos.Count > 0)
            await _db.Pagos.AddRangeAsync(pagos, ct);

        await _db.SaveChangesAsync(ct);
        await _auditoria.RegistrarAsync("CREATE", "Factura", factura.Id.ToString(), cancellationToken: ct);

        return Created($"/api/v1/facturas/{factura.Id}", new
        {
            factura.Id,
            factura.NumeroFactura,
            factura.PacienteId,
            Paciente = $"{paciente.Nombres} {paciente.Apellidos}".Trim(),
            Procedimiento = solicitud.Procedimiento.Trim(),
            MetodoPago = solicitud.RegistrarPagoInmediato ? solicitud.MetodoPago.ToString() : "Pendiente",
            factura.Total,
            factura.MontoPagado,
            Estado = factura.Estado.ToString(),
            factura.EmitidaEn
        });
    }

    [HttpPost("{facturaId:guid}/pagos")]
    [Authorize(Roles = "ADMIN,FACTURACION,RECEPCION")]
    public async Task<IActionResult> RegistrarPago(
        Guid facturaId,
        [FromBody] RegistrarPagoSolicitud solicitud,
        CancellationToken ct)
    {
        var resultado = await _registrarPago.EjecutarAsync(
            new RegistrarPagoComando(facturaId, solicitud.Metodo, solicitud.Monto, solicitud.CodigoReferencia, solicitud.RecibidoPor),
            ct);
        return Ok(resultado);
    }
}
