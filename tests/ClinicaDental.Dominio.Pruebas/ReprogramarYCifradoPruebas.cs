using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class ReprogramarYCifradoPruebas
{
    [Fact]
    public void Reprogramar_CitaConfirmada_DebeActualizarHorarioYVolverAProgramada()
    {
        var inicio = DateTimeOffset.UtcNow.AddDays(1);
        var cita = Cita.Programar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), inicio, inicio.AddMinutes(45));
        cita.Confirmar();

        var nuevoInicio = inicio.AddDays(2);
        var nuevoOdontologoId = Guid.NewGuid();
        cita.Reprogramar(nuevoInicio, nuevoInicio.AddMinutes(60), nuevoOdontologoId, "Dr. Nuevo", "dr.nuevo@clinica.co");

        Assert.Equal(EstadoCita.Programada, cita.Estado);
        Assert.Equal(nuevoInicio, cita.FechaInicio);
        Assert.Equal(nuevoOdontologoId, cita.OdontologoId);
        Assert.Equal("dr.nuevo@clinica.co", cita.CorreoOdontologo);
    }

    [Fact]
    public void Reprogramar_RangoInvalido_DebeLanzarExcepcionDominio()
    {
        var inicio = DateTimeOffset.UtcNow.AddDays(1);
        var cita = Cita.Programar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), inicio, inicio.AddMinutes(45));

        Assert.Throws<ExcepcionDominio>(() => cita.Reprogramar(inicio, inicio.AddMinutes(-10)));
    }

    [Fact]
    public void Reprogramar_CitaCancelada_DebeLanzarExcepcionDominio()
    {
        var inicio = DateTimeOffset.UtcNow.AddDays(1);
        var cita = Cita.Programar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), inicio, inicio.AddMinutes(45));
        cita.Cancelar("Paciente solicitó cancelación");

        Assert.Throws<ExcepcionDominio>(() => cita.Reprogramar(inicio.AddDays(1), inicio.AddDays(1).AddMinutes(45)));
    }
}
