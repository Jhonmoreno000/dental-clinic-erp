using ClinicaDental.Dominio.Clinica;
using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class EncuentroClinicoPruebas
{
    [Fact]
    public void Firmar_ProcedimientoInvasivoSinConsentimiento_DebeBloquearRN02()
    {
        var encuentro = EncuentroClinico.Iniciar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Dolor", "Caries", "Pulpitis", "Endodoncia");

        var ex = Assert.Throws<ExcepcionDominio>(() => encuentro.Firmar(true, "hash_firma_123"));

        Assert.Equal("CONSENT_REQUIRED", ex.Codigo);
        Assert.False(encuentro.EstaFirmado);
    }

    [Fact]
    public void RegistrarHallazgoOdontograma_CodigoFdiInvalido_DebeLanzarExcepcionRN04()
    {
        var encuentro = EncuentroClinico.Iniciar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "S", "O", "A", "P");

        var ex = Assert.Throws<ExcepcionDominio>(() =>
            encuentro.RegistrarHallazgoOdontograma(Guid.NewGuid(), 99, SuperficieDental.O, "CARIES", null));

        Assert.Equal("FDI_INVALIDO", ex.Codigo);
    }

    [Fact]
    public void ModificarDespuesDeFirmar_DebeLanzarExcepcionInmutabilidadRN03()
    {
        var encuentro = EncuentroClinico.Iniciar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "S", "O", "A", "P");
        encuentro.AdjuntarConsentimiento(Guid.NewGuid(), "doc_hash", "Ana Perez", "Paciente");
        encuentro.Firmar(true, "hash_firma_ok");

        var ex = Assert.Throws<ExcepcionDominio>(() =>
            encuentro.RegistrarHallazgoOdontograma(Guid.NewGuid(), 11, SuperficieDental.M, "RESINA", null));

        Assert.Equal("ENCUENTRO_INMUTABLE", ex.Codigo);
    }
}
