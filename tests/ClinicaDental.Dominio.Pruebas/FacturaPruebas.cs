using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Facturacion;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class FacturaPruebas
{
    [Fact]
    public void RegistrarPago_MontoSuperaTotal_DebeLanzarExcepcionRN08()
    {
        var factura = Factura.CrearBorrador(Guid.NewGuid(), "FAC-0001", Guid.NewGuid());
        factura.AgregarLinea(Guid.NewGuid(), null, "Endodoncia unirradicular", 1, 420000m);
        factura.Emitir();

        var ex = Assert.Throws<ExcepcionDominio>(() =>
            factura.RegistrarPago(Guid.NewGuid(), MetodoPago.Tarjeta, 500000m, "REF-1", Guid.NewGuid()));

        Assert.Equal("SOBREPAGO_NO_PERMITIDO", ex.Codigo);
    }

    [Fact]
    public void RegistrarPago_PagosParcialesYSaldoFinal_DebeMarcarPagada()
    {
        var factura = Factura.CrearBorrador(Guid.NewGuid(), "FAC-0002", Guid.NewGuid());
        factura.AgregarLinea(Guid.NewGuid(), null, "Profilaxis", 1, 110000m);
        factura.Emitir();

        factura.RegistrarPago(Guid.NewGuid(), MetodoPago.Efectivo, 50000m, null, Guid.NewGuid());
        Assert.Equal(EstadoFactura.PagoParcial, factura.Estado);

        factura.RegistrarPago(Guid.NewGuid(), MetodoPago.Tarjeta, 60000m, "AUTH-99", Guid.NewGuid());
        Assert.Equal(EstadoFactura.Pagada, factura.Estado);
        Assert.Equal(110000m, factura.MontoPagado);
    }
}
