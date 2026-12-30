using ClinicaDental.Aplicacion.Facturacion;
using ClinicaDental.Dominio.Facturacion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/facturas")]
[Authorize(Roles = "ADMIN,FACTURACION,RECEPCION")]
public sealed class FacturasController : ControllerBase
{
    private readonly RegistrarPagoManejador _registrarPago;

    public FacturasController(RegistrarPagoManejador registrarPago) => _registrarPago = registrarPago;

    [HttpPost("{facturaId:guid}/pagos")]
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

public sealed record RegistrarPagoSolicitud(MetodoPago Metodo, decimal Monto, string? CodigoReferencia, Guid RecibidoPor);
