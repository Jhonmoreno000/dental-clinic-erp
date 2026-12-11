using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Notificaciones;

namespace ClinicaDental.Aplicacion.Notificaciones;

public sealed record ProgramarRecordatoriosCitaComando(
    Guid CitaId,
    Guid PacienteId,
    string NombrePaciente,
    byte[] TelefonoDestinoCifrado,
    DateTimeOffset FechaCita,
    string NombreOdontologo,
    string NombreOperatorio);

public sealed class ProgramarRecordatoriosCitaManejador
{
    private readonly IRepositorioNotificaciones _repositorio;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public ProgramarRecordatoriosCitaManejador(
        IRepositorioNotificaciones repositorio,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _repositorio = repositorio;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task EjecutarAsync(
        ProgramarRecordatoriosCitaComando comando,
        CancellationToken cancellationToken = default)
    {
        var mensaje = PlantillaRecordatorioWhatsApp.GenerarRecordatorioCita(
            comando.NombrePaciente,
            comando.FechaCita,
            comando.NombreOdontologo,
            comando.NombreOperatorio);

        var recordatorio24h = NotificacionCita.Programar(
            Guid.NewGuid(),
            comando.CitaId,
            comando.PacienteId,
            TipoAutomatizacion.Recordatorio24h,
            CanalNotificacion.WhatsApp,
            comando.TelefonoDestinoCifrado,
            mensaje,
            comando.FechaCita.AddHours(-24));

        var recordatorio2h = NotificacionCita.Programar(
            Guid.NewGuid(),
            comando.CitaId,
            comando.PacienteId,
            TipoAutomatizacion.Recordatorio2h,
            CanalNotificacion.WhatsApp,
            comando.TelefonoDestinoCifrado,
            mensaje,
            comando.FechaCita.AddHours(-2));

        await _repositorio.AgregarAsync(recordatorio24h, cancellationToken);
        await _repositorio.AgregarAsync(recordatorio2h, cancellationToken);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }
}
