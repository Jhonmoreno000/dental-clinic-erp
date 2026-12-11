using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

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

public sealed class RepositorioAlertasPg : IRepositorioAlertas
{
    private readonly ClinicaDbContext _db;

    public RepositorioAlertasPg(ClinicaDbContext db) => _db = db;

    public Task AgregarAsync(AlertaOperativa alerta, CancellationToken cancellationToken = default)
        => _db.AlertasOperativas.AddAsync(alerta, cancellationToken).AsTask();
}

public sealed class ServicioWhatsAppCloudApi : IServicioWhatsApp
{
    private readonly HttpClient _httpClient;
    private readonly OpcionesWhatsApp _opciones;
    private readonly ILogger<ServicioWhatsAppCloudApi> _logger;

    public ServicioWhatsAppCloudApi(
        HttpClient httpClient,
        IOptions<OpcionesWhatsApp> opciones,
        ILogger<ServicioWhatsAppCloudApi> logger)
    {
        _httpClient = httpClient;
        _opciones = opciones.Value;
        _logger = logger;
    }

    public async Task<ResultadoEnvioWhatsApp> EnviarMensajeAsync(
        string numeroTelefonoDestino,
        string mensaje,
        CancellationToken cancellationToken = default)
    {
        if (!_opciones.UsarModoReal)
        {
            var idSimulado = $"wamid.sim.{Guid.NewGuid():N}";
            _logger.LogInformation("WHATSAPP_SIMULADO IdExterno={IdExterno} Longitud={Longitud}", idSimulado, mensaje.Length);
            return new ResultadoEnvioWhatsApp(true, idSimulado, null);
        }

        if (string.IsNullOrWhiteSpace(_opciones.PhoneNumberId) || string.IsNullOrWhiteSpace(_opciones.AccessToken))
            return new ResultadoEnvioWhatsApp(false, null, "Faltan credenciales PhoneNumberId o AccessToken de Meta WhatsApp.");

        var url = $"https://graph.facebook.com/{_opciones.GraphApiVersion}/{_opciones.PhoneNumberId}/messages";
        var payload = new
        {
            messaging_product = "whatsapp",
            recipient_type = "individual",
            to = numeroTelefonoDestino.Trim().Replace("+", string.Empty),
            type = "text",
            text = new { preview_url = false, body = mensaje }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _opciones.AccessToken);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Meta WhatsApp API rechazo envio HTTP {StatusCode}: {Body}", (int)response.StatusCode, body);
            return new ResultadoEnvioWhatsApp(false, null, $"HTTP {(int)response.StatusCode}: {body}");
        }

        using var doc = JsonDocument.Parse(body);
        var idExterno = doc.RootElement.TryGetProperty("messages", out var msgs) && msgs.GetArrayLength() > 0
            ? msgs[0].GetProperty("id").GetString()
            : $"wamid.{Guid.NewGuid():N}";

        return new ResultadoEnvioWhatsApp(true, idExterno, null);
    }
}
