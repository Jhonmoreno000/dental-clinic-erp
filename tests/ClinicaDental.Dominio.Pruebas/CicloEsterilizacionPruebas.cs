using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Inventario;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class CicloEsterilizacionPruebas
{
    [Fact]
    public void ValidarParaUsoClinico_LoteVencido_DebeLanzarExcepcionRN06()
    {
        var ciclo = CicloEsterilizacion.Registrar(
            Guid.NewGuid(),
            "AUTO-01",
            "BATCH-2026-001",
            DateTimeOffset.UtcNow.AddDays(-10),
            134.0m,
            210.0m,
            true,
            new DateOnly(2026, 12, 1),
            Guid.NewGuid());

        var ex = Assert.Throws<ExcepcionDominio>(() => ciclo.ValidarParaUsoClinico(new DateOnly(2026, 12, 11)));

        Assert.Equal("STERILIZATION_EXPIRED", ex.Codigo);
    }

    [Fact]
    public void ValidarParaUsoClinico_IndicadorBiologicoFallido_DebeLanzarExcepcionRN06()
    {
        var ciclo = CicloEsterilizacion.Registrar(
            Guid.NewGuid(),
            "AUTO-01",
            "BATCH-2026-002",
            DateTimeOffset.UtcNow,
            134.0m,
            210.0m,
            false,
            new DateOnly(2026, 12, 30),
            Guid.NewGuid());

        var ex = Assert.Throws<ExcepcionDominio>(() => ciclo.ValidarParaUsoClinico(new DateOnly(2026, 12, 11)));

        Assert.Equal("INDICADOR_BIOLOGICO_FALLIDO", ex.Codigo);
    }
}
