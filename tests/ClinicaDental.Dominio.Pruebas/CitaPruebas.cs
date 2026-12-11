using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class CitaPruebas
{
    [Fact]
    public void Programar_FechaFinMenorOIgualAInicio_DebeLanzarExcepcionRN05()
    {
        var inicio = DateTimeOffset.UtcNow.AddHours(1);

        var ex = Assert.Throws<ExcepcionDominio>(() =>
            Cita.Programar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), inicio, inicio));

        Assert.Equal("RANGO_HORARIO_INVALIDO", ex.Codigo);
    }

    [Fact]
    public void TransicionesDeEstado_FlujoCompleto_DebeCompletarCita()
    {
        var inicio = DateTimeOffset.UtcNow.AddHours(1);
        var cita = Cita.Programar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), inicio, inicio.AddMinutes(30));

        cita.Confirmar();
        cita.RegistrarIngresoSala();
        cita.IniciarAtencion();
        cita.Completar();

        Assert.Equal(EstadoCita.Completada, cita.Estado);
    }
}
