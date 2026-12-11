using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Facturacion;

namespace ClinicaDental.Aplicacion.Facturacion;

public sealed record RegistrarPagoComando(
    Guid FacturaId,
    MetodoPago Metodo,
    decimal Monto,
    string? CodigoReferencia,
    Guid RecibidoPor);

public sealed record PagoRegistradoResultado(Guid PagoId, EstadoFactura EstadoFactura, decimal SaldoPendiente);

public sealed class RegistrarPagoManejador
{
    private readonly IRepositorioFacturas _repositorio;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public RegistrarPagoManejador(
        IRepositorioFacturas repositorio,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _repositorio = repositorio;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<PagoRegistradoResultado> EjecutarAsync(
        RegistrarPagoComando comando,
        CancellationToken cancellationToken = default)
    {
        var factura = await _repositorio.ObtenerPorIdAsync(comando.FacturaId, cancellationToken)
            ?? throw new ExcepcionDominio("FACTURA_NO_ENCONTRADA", "La factura solicitada no existe.");

        var pago = factura.RegistrarPago(
            Guid.NewGuid(),
            comando.Metodo,
            comando.Monto,
            comando.CodigoReferencia,
            comando.RecibidoPor);

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        await _auditoria.RegistrarAsync("CREATE", "Pago", pago.Id.ToString(), cancellationToken: cancellationToken);

        return new PagoRegistradoResultado(pago.Id, factura.Estado, factura.Total - factura.MontoPagado);
    }
}
