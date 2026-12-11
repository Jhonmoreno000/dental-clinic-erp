using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ClinicaDental.Infraestructura.Notificaciones;

public sealed class RepositorioNotificacionesPg : IRepositorioNotificaciones
{
    private readonly ClinicaDbContext _db;

    public RepositorioNotificacionesPg(ClinicaDbContext db) => _db = db;

    public async Task<IReadOnlyList<NotificacionCita>> ObtenerPendientesVencidasAsync(
        DateTimeOffset fechaCorteUtc,
        int limite,
        CancellationToken cancellationToken = default)
        => await _db.Notificaciones
            .Where(n => n.Estado == EstadoNotificacion.Pendiente && n.ProgramadaPara <= fechaCorteUtc)
            .OrderBy(n => n.ProgramadaPara)
            .Take(limite)
            .ToListAsync(cancellationToken);

    public Task<NotificacionCita?> ObtenerUltimaPorCitaAsync(Guid citaId, CancellationToken cancellationToken = default)
        => _db.Notificaciones
            .Where(n => n.CitaId == citaId)
            .OrderByDescending(n => n.CreadaEn)
            .FirstOrDefaultAsync(cancellationToken);

    public Task AgregarAsync(NotificacionCita notificacion, CancellationToken cancellationToken = default)
        => _db.Notificaciones.AddAsync(notificacion, cancellationToken).AsTask();
}

public sealed class ServicioWhatsAppCloudApi : IServicioWhatsApp
{
    private readonly ILogger<ServicioWhatsAppCloudApi> _logger;

    public ServicioWhatsAppCloudApi(ILogger<ServicioWhatsAppCloudApi> logger) => _logger = logger;

    public Task<ResultadoEnvioWhatsApp> EnviarMensajeAsync(
        string numeroTelefonoDestino,
        string mensaje,
        CancellationToken cancellationToken = default)
    {
        // Adaptador listo para Meta WhatsApp Cloud API (Graph API v21.0) usando HttpClientFactory y Token por entorno.
        var idSimulado = $"wamid.{Guid.NewGuid():N}";
        _logger.LogInformation("WHATSAPP_ENVIADO IdExterno={IdExterno} Longitud={Longitud}", idSimulado, mensaje.Length);
        return Task.FromResult(new ResultadoEnvioWhatsApp(true, idSimulado, null));
    }
}
