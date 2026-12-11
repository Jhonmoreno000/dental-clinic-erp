using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Inventario;

public sealed class CicloEsterilizacion : EntidadBase
{
    public string CodigoAutoclave { get; private set; } = string.Empty;
    public string CodigoLote { get; private set; } = string.Empty;
    public DateTimeOffset FechaCiclo { get; private set; }
    public decimal TemperaturaC { get; private set; }
    public decimal PresionKpa { get; private set; }
    public bool IndicadorBiologicoOk { get; private set; }
    public DateOnly FechaExpiracion { get; private set; }
    public Guid UsuarioOperadorId { get; private set; }

    private CicloEsterilizacion() { }

    public static CicloEsterilizacion Registrar(
        Guid id,
        string codigoAutoclave,
        string codigoLote,
        DateTimeOffset fechaCiclo,
        decimal temperaturaC,
        decimal presionKpa,
        bool indicadorBiologicoOk,
        DateOnly fechaExpiracion,
        Guid usuarioOperadorId)
    {
        return new CicloEsterilizacion
        {
            Id = id,
            CodigoAutoclave = codigoAutoclave.Trim(),
            CodigoLote = codigoLote.Trim().ToUpperInvariant(),
            FechaCiclo = fechaCiclo,
            TemperaturaC = temperaturaC,
            PresionKpa = presionKpa,
            IndicadorBiologicoOk = indicadorBiologicoOk,
            FechaExpiracion = fechaExpiracion,
            UsuarioOperadorId = usuarioOperadorId
        };
    }

    public void ValidarParaUsoClinico(DateOnly fechaActual)
    {
        if (!IndicadorBiologicoOk)
            throw new ExcepcionDominio("INDICADOR_BIOLOGICO_FALLIDO", "RN-06: El ciclo de esterilizacion fallo el control biologico.");

        if (FechaExpiracion < fechaActual)
            throw new ExcepcionDominio("STERILIZATION_EXPIRED", "RN-06: El lote de esterilizacion se encuentra vencido.");
    }
}
