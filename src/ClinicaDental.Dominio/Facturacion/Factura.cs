using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Facturacion;

public enum EstadoFactura
{
    Borrador,
    Emitida,
    PagoParcial,
    Pagada,
    Anulada
}

public enum MetodoPago
{
    Efectivo,
    Tarjeta,
    Transferencia,
    Aseguradora
}

public sealed class LineaFactura : EntidadBase
{
    public Guid FacturaId { get; private set; }
    public Guid? ItemPlanId { get; private set; }
    public string Descripcion { get; private set; } = string.Empty;
    public short Cantidad { get; private set; }
    public decimal PrecioUnitario { get; private set; }
    public decimal TotalLinea { get; private set; }

    private LineaFactura() { }

    internal static LineaFactura Crear(Guid id, Guid facturaId, Guid? itemPlanId, string descripcion, short cantidad, decimal precioUnitario)
    {
        if (cantidad <= 0)
            throw new ExcepcionDominio("CANTIDAD_INVALIDA", "La cantidad de la linea debe ser mayor que cero.");
        if (precioUnitario < 0)
            throw new ExcepcionDominio("PRECIO_INVALIDO", "El precio unitario no puede ser negativo.");

        return new LineaFactura
        {
            Id = id,
            FacturaId = facturaId,
            ItemPlanId = itemPlanId,
            Descripcion = descripcion.Trim(),
            Cantidad = cantidad,
            PrecioUnitario = precioUnitario,
            TotalLinea = cantidad * precioUnitario
        };
    }
}

public sealed class Pago : EntidadBase
{
    public Guid FacturaId { get; private set; }
    public MetodoPago Metodo { get; private set; }
    public decimal Monto { get; private set; }
    public string? CodigoReferencia { get; private set; }
    public Guid RecibidoPor { get; private set; }
    public DateTimeOffset RecibidoEn { get; private set; }

    private Pago() { }

    internal static Pago Crear(Guid id, Guid facturaId, MetodoPago metodo, decimal monto, string? codigoReferencia, Guid recibidoPor)
    {
        if (monto <= 0)
            throw new ExcepcionDominio("MONTO_INVALIDO", "El monto del pago debe ser mayor que cero.");

        return new Pago
        {
            Id = id,
            FacturaId = facturaId,
            Metodo = metodo,
            Monto = monto,
            CodigoReferencia = codigoReferencia?.Trim(),
            RecibidoPor = recibidoPor,
            RecibidoEn = DateTimeOffset.UtcNow
        };
    }
}

public sealed class Factura : RaizAgregado
{
    private readonly List<LineaFactura> _lineas = [];
    private readonly List<Pago> _pagos = [];

    public string NumeroFactura { get; private set; } = string.Empty;
    public Guid PacienteId { get; private set; }
    public EstadoFactura Estado { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal Impuestos { get; private set; }
    public decimal Total { get; private set; }
    public decimal MontoPagado { get; private set; }
    public DateTimeOffset? EmitidaEn { get; private set; }

    public IReadOnlyCollection<LineaFactura> Lineas => _lineas.AsReadOnly();
    public IReadOnlyCollection<Pago> Pagos => _pagos.AsReadOnly();

    private Factura() { }

    public static Factura CrearBorrador(Guid id, string numeroFactura, Guid pacienteId)
    {
        if (string.IsNullOrWhiteSpace(numeroFactura))
            throw new ExcepcionDominio("NUMERO_FACTURA_REQUERIDO", "El numero de factura es obligatorio.");

        return new Factura
        {
            Id = id,
            NumeroFactura = numeroFactura.Trim().ToUpperInvariant(),
            PacienteId = pacienteId,
            Estado = EstadoFactura.Borrador
        };
    }

    public void AgregarLinea(Guid lineaId, Guid? itemPlanId, string descripcion, short cantidad, decimal precioUnitario, decimal porcentajeImpuesto = 0m)
    {
        if (Estado != EstadoFactura.Borrador)
            throw new ExcepcionDominio("FACTURA_NO_EDITABLE", "Solo se pueden agregar lineas a una factura en Borrador.");

        var linea = LineaFactura.Crear(lineaId, Id, itemPlanId, descripcion, cantidad, precioUnitario);
        _lineas.Add(linea);

        Subtotal += linea.TotalLinea;
        Impuestos += Math.Round(linea.TotalLinea * porcentajeImpuesto, 2, MidpointRounding.AwayFromZero);
        Total = Subtotal + Impuestos;
    }

    public void Emitir()
    {
        if (Estado != EstadoFactura.Borrador || _lineas.Count == 0)
            throw new ExcepcionDominio("EMISION_INVALIDA", "La factura debe estar en Borrador y tener al menos una linea.");

        Estado = EstadoFactura.Emitida;
        EmitidaEn = DateTimeOffset.UtcNow;
        Version++;
    }

    public Pago RegistrarPago(Guid pagoId, MetodoPago metodo, decimal monto, string? codigoReferencia, Guid recibidoPor)
    {
        if (Estado is not (EstadoFactura.Emitida or EstadoFactura.PagoParcial))
            throw new ExcepcionDominio("ESTADO_FACTURA_INVALIDO", "Solo se aceptan pagos sobre facturas Emitidas o en PagoParcial.");

        if (MontoPagado + monto > Total)
            throw new ExcepcionDominio("SOBREPAGO_NO_PERMITIDO", "RN-08: El monto aplicado supera el saldo pendiente de la factura.");

        var pago = Pago.Crear(pagoId, Id, metodo, monto, codigoReferencia, recibidoPor);
        _pagos.Add(pago);
        MontoPagado += monto;
        Estado = MontoPagado == Total ? EstadoFactura.Pagada : EstadoFactura.PagoParcial;
        Version++;

        return pago;
    }
}
