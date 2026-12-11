using ClinicaDental.Dominio.Clinica;
using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class PacientePruebas
{
    [Fact]
    public void Registrar_MenorSinAcudiente_DebeLanzarExcepcionRN01()
    {
        var hoy = new DateOnly(2026, 12, 11);
        var nacimientoMenor = new DateOnly(2015, 5, 10);

        var ex = Assert.Throws<ExcepcionDominio>(() =>
            Paciente.Registrar(
                Guid.NewGuid(),
                "hash123",
                [1, 2],
                "Lucia",
                "Gomez",
                nacimientoMenor,
                SexoBiologico.Femenino,
                [3, 4],
                null,
                null,
                null,
                hoy));

        Assert.Equal("ACUDIENTE_REQUERIDO", ex.Codigo);
    }

    [Fact]
    public void Registrar_MenorConAcudiente_DebeCrearPaciente()
    {
        var hoy = new DateOnly(2026, 12, 11);
        var nacimientoMenor = new DateOnly(2015, 5, 10);

        var paciente = Paciente.Registrar(
            Guid.NewGuid(),
            "hash123",
            [1, 2],
            "Lucia",
            "Gomez",
            nacimientoMenor,
            SexoBiologico.Femenino,
            [3, 4],
            null,
            "Carlos Gomez",
            [5, 6],
            hoy);

        Assert.Equal("Lucia", paciente.Nombres);
        Assert.Equal("Carlos Gomez", paciente.NombreAcudiente);
    }
}
