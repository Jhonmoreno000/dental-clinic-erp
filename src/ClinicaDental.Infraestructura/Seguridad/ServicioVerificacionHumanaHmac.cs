using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Comun;
using Microsoft.Extensions.Options;

namespace ClinicaDental.Infraestructura.Seguridad;

public sealed class OpcionesVerificacionHumana
{
    public const string Seccion = "Seguridad";
    public string? TurnstileSiteKey { get; set; }
    public string? TurnstileSecretKey { get; set; }
    public int TiempoMinimoSegundos { get; set; } = 2;
    public int TiempoMaximoMinutos { get; set; } = 15;
}

public sealed class ServicioVerificacionHumanaHmac : IServicioVerificacionHumana
{
    private readonly byte[] _claveHmac;
    private readonly OpcionesVerificacionHumana _opciones;
    private readonly HttpClient _http;
    private static readonly ConcurrentDictionary<string, DateTimeOffset> DesafiosUsados = new();

    public ServicioVerificacionHumanaHmac(
        IOptions<OpcionesJwt> opcionesJwt,
        IOptions<OpcionesVerificacionHumana> opciones,
        HttpClient http)
    {
        var secreto = opcionesJwt.Value.ClaveSecreta;
        _claveHmac = Encoding.UTF8.GetBytes(string.IsNullOrWhiteSpace(secreto)
            ? "clave-desarrollo-verificacion-humana-clinica-medellin"
            : secreto);
        _opciones = opciones.Value;
        _http = http;
    }

    public DesafioHumanoEmitido GenerarDesafio(string proposito)
    {
        var prop = NormalizarProposito(proposito);
        var a = RandomNumberGenerator.GetInt32(2, 10);
        var b = RandomNumberGenerator.GetInt32(2, 10);
        var respuesta = (a + b).ToString();
        var desafioId = Guid.NewGuid().ToString("N");
        var emitidoEnUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var firma = CalcularFirma(prop, desafioId, emitidoEnUnix, respuesta);
        var turnstileActivo = !string.IsNullOrWhiteSpace(_opciones.TurnstileSecretKey)
                              && !string.IsNullOrWhiteSpace(_opciones.TurnstileSiteKey);

        return new DesafioHumanoEmitido(
            desafioId,
            $"¿Cuánto es {a} + {b}?",
            emitidoEnUnix,
            firma,
            turnstileActivo,
            turnstileActivo ? _opciones.TurnstileSiteKey : null);
    }

    public async Task ValidarAsync(
        RespuestaDesafioHumano respuesta,
        string proposito,
        string? ipRemota,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(respuesta.CampoTrampa))
            throw new ExcepcionDominio("BOT_DETECTADO", "Solicitud bloqueada por control automatizado de seguridad.");

        if (string.IsNullOrWhiteSpace(respuesta.DesafioId)
            || string.IsNullOrWhiteSpace(respuesta.FirmaHmac)
            || string.IsNullOrWhiteSpace(respuesta.Respuesta))
        {
            throw new ExcepcionDominio("DESAFIO_INVALIDO", "Completa la verificacion de seguridad humana antes de continuar.");
        }

        var ahora = DateTimeOffset.UtcNow;
        PurgarExpirados(ahora);

        var emitido = DateTimeOffset.FromUnixTimeSeconds(respuesta.EmitidoEnUnix);
        var edadSegundos = (ahora - emitido).TotalSeconds;
        var minSeg = Math.Max(0, _opciones.TiempoMinimoSegundos);
        var maxSeg = Math.Max(60, _opciones.TiempoMaximoMinutos * 60);

        if (edadSegundos < minSeg)
            throw new ExcepcionDominio("ENVIO_AUTOMATIZADO", "El formulario fue enviado demasiado rapido. Verifica los datos e intenta nuevamente.");

        if (edadSegundos > maxSeg)
            throw new ExcepcionDominio("DESAFIO_EXPIRADO", "La verificacion de seguridad expiro. Actualiza la pregunta e intenta de nuevo.");

        var prop = NormalizarProposito(proposito);
        var firmaEsperadaHex = CalcularFirma(prop, respuesta.DesafioId.Trim(), respuesta.EmitidoEnUnix, respuesta.Respuesta.Trim());

        var esperadaBytes = Encoding.UTF8.GetBytes(firmaEsperadaHex);
        var recibidaBytes = Encoding.UTF8.GetBytes(respuesta.FirmaHmac.Trim().ToLowerInvariant());
        if (esperadaBytes.Length != recibidaBytes.Length || !CryptographicOperations.FixedTimeEquals(esperadaBytes, recibidaBytes))
            throw new ExcepcionDominio("DESAFIO_INVALIDO", "La respuesta de verificacion humana no es correcta.");

        var expiraReplay = ahora.AddMinutes(Math.Max(5, _opciones.TiempoMaximoMinutos));
        if (!DesafiosUsados.TryAdd(respuesta.DesafioId.Trim(), expiraReplay))
            throw new ExcepcionDominio("DESAFIO_INVALIDO", "Esta verificacion ya fue utilizada. Solicita una nueva.");

        if (!string.IsNullOrWhiteSpace(_opciones.TurnstileSecretKey))
        {
            await ValidarTurnstileAsync(respuesta.TurnstileToken, ipRemota, cancellationToken);
        }
    }

    private async Task ValidarTurnstileAsync(string? token, string? ipRemota, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new ExcepcionDominio("BOT_DETECTADO", "Completa la verificacion antibot para continuar.");

        var contenido = new Dictionary<string, string>
        {
            ["secret"] = _opciones.TurnstileSecretKey!,
            ["response"] = token.Trim()
        };
        if (!string.IsNullOrWhiteSpace(ipRemota))
            contenido["remoteip"] = ipRemota;

        using var respuestaHttp = await _http.PostAsync(
            "https://challenges.cloudflare.com/turnstile/v0/siteverify",
            new FormUrlEncodedContent(contenido),
            cancellationToken);

        if (!respuestaHttp.IsSuccessStatusCode)
            throw new ExcepcionDominio("BOT_DETECTADO", "No fue posible validar la verificacion antibot.");

        var cuerpo = await respuestaHttp.Content.ReadFromJsonAsync<RespuestaTurnstile>(cancellationToken: cancellationToken);
        if (cuerpo?.Success != true)
            throw new ExcepcionDominio("BOT_DETECTADO", "La verificacion antibot no fue aprobada.");
    }

    private string CalcularFirma(string proposito, string desafioId, long emitidoEnUnix, string respuesta)
    {
        var payload = $"{proposito}|{desafioId}|{emitidoEnUnix}|{respuesta}";
        var hash = HMACSHA256.HashData(_claveHmac, Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static void PurgarExpirados(DateTimeOffset ahora)
    {
        if (DesafiosUsados.Count < 500)
            return;

        foreach (var kv in DesafiosUsados)
        {
            if (kv.Value <= ahora)
                DesafiosUsados.TryRemove(kv.Key, out _);
        }
    }

    private static string NormalizarProposito(string proposito)
    {
        var limpio = (proposito ?? "general").Trim().ToLowerInvariant();
        return limpio is "registro" or "cita" or "pqrs" ? limpio : "general";
    }

    private sealed record RespuestaTurnstile([property: JsonPropertyName("success")] bool Success);
}
