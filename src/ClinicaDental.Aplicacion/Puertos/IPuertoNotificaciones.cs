using ClinicaDental.Dominio.Notificaciones;

namespace ClinicaDental.Aplicacion.Puertos;

public sealed record ResultadoEnvioWhatsApp(bool Exitoso, string? IdMensajeExterno, string? Error);

public interface IServicioWhatsApp
{
    Task<ResultadoEnvioWhatsApp> EnviarMensajeAsync(
        string numeroTelefonoDestino,
        string mensaje,
        CancellationToken cancellationToken = default);
}

public interface IRepositorioNotificaciones
{
    Task<IReadOnlyList<NotificacionCita>> ObtenerPendientesVencidasAsync(
        DateTimeOffset fechaCorteUtc,
        int limite,
        CancellationToken cancellationToken = default);

    Task<NotificacionCita?> ObtenerUltimaPorCitaAsync(
        Guid citaId,
        CancellationToken cancellationToken = default);

    Task AgregarAsync(NotificacionCita notificacion, CancellationToken cancellationToken = default);
}

public interface IRepositorioAlertas
{
    Task AgregarAsync(AlertaOperativa alerta, CancellationToken cancellationToken = default);
}
