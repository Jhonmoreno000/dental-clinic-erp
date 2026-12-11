using System.Text;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Notificaciones;

namespace ClinicaDental.Aplicacion.Notificaciones;

public sealed class ProcesarColaNotificacionesManejador
{
    private readonly IRepositorioNotificaciones _repositorio;
    private readonly IServicioWhatsApp _whatsApp;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public ProcesarColaNotificacionesManejador(
        IRepositorioNotificaciones repositorio,
        IServicioWhatsApp whatsApp,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _repositorio = repositorio;
        _whatsApp = whatsApp;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<int> EjecutarLoteAsync(int tamanoLote = 50, CancellationToken cancellationToken = default)
    {
        var pendientes = await _repositorio.ObtenerPendientesVencidasAsync(
            DateTimeOffset.UtcNow,
            tamanoLote,
            cancellationToken);

        var procesadas = 0;

        foreach (var notificacion in pendientes)
        {
            if (notificacion.Canal != CanalNotificacion.WhatsApp)
                continue;

            var telefono = Encoding.UTF8.GetString(notificacion.TelefonoDestinoCifrado);
            var resultado = await _whatsApp.EnviarMensajeAsync(
                telefono,
                notificacion.MensajeRenderizado,
                cancellationToken);

            if (resultado.Exitoso && !string.IsNullOrWhiteSpace(resultado.IdMensajeExterno))
            {
                notificacion.MarcarEnviada(resultado.IdMensajeExterno);
                await _auditoria.RegistrarAsync(
                    "SEND_WHATSAPP",
                    "NotificacionCita",
                    notificacion.Id.ToString(),
                    cancellationToken: cancellationToken);
            }
            else
            {
                var retraso = TimeSpan.FromMinutes(Math.Pow(2, notificacion.Intentos + 1));
                notificacion.RegistrarIntentoFallido(resultado.Error ?? "Error desconocido", retraso);
            }

            procesadas++;
        }

        if (procesadas > 0)
            await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return procesadas;
    }
}
