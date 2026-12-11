using ClinicaDental.Dominio.Notificaciones;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class NotificacionCitaPruebas
{
    [Fact]
    public void GenerarRecordatorioCita_DebeIncluirFechaHoraYConfirmacion()
    {
        var fecha = new DateTimeOffset(2026, 12, 15, 14, 30, 0, TimeSpan.FromHours(-5));

        var mensaje = PlantillaRecordatorioWhatsApp.GenerarRecordatorioCita(
            "Laura Martinez",
            fecha,
            "Dr. Andres Rojas",
            "Operatorio 2");

        Assert.Contains("Laura Martinez", mensaje);
        Assert.Contains("15/12/2026", mensaje);
        Assert.Contains("14:30", mensaje);
        Assert.Contains("CONFIRMAR", mensaje);
    }

    [Fact]
    public void RegistrarIntentoFallido_AlAlcanzarMaximo_DebeMarcarFallida()
    {
        var notificacion = NotificacionCita.Programar(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            TipoAutomatizacion.Recordatorio24h,
            CanalNotificacion.WhatsApp,
            [1, 2, 3],
            "Recordatorio de cita",
            DateTimeOffset.UtcNow);

        notificacion.RegistrarIntentoFallido("Timeout 1", TimeSpan.FromMinutes(2));
        Assert.Equal(EstadoNotificacion.Pendiente, notificacion.Estado);

        notificacion.RegistrarIntentoFallido("Timeout 2", TimeSpan.FromMinutes(4));
        Assert.Equal(EstadoNotificacion.Pendiente, notificacion.Estado);

        notificacion.RegistrarIntentoFallido("Timeout 3", TimeSpan.FromMinutes(8));
        Assert.Equal(EstadoNotificacion.Fallida, notificacion.Estado);
    }

    [Fact]
    public void ConfirmarPorPaciente_CuandoFueEnviada_DebeCambiarAConfirmadaPorPaciente()
    {
        var notificacion = NotificacionCita.Programar(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            TipoAutomatizacion.Recordatorio24h,
            CanalNotificacion.WhatsApp,
            [1, 2, 3],
            "Recordatorio de cita",
            DateTimeOffset.UtcNow);

        notificacion.MarcarEnviada("wamid.abc123");
        notificacion.ConfirmarPorPaciente();

        Assert.Equal(EstadoNotificacion.ConfirmadaPorPaciente, notificacion.Estado);
    }
}
