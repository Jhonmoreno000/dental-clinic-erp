using ClinicaDental.Aplicacion.Puertos;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ClinicaDental.Infraestructura.Notificaciones;

public sealed class ServicioCorreoSmtp : IServicioCorreoElectronico
{
    private readonly OpcionesCorreo _opciones;
    private readonly ILogger<ServicioCorreoSmtp> _logger;

    public ServicioCorreoSmtp(
        IOptions<OpcionesCorreo> opciones,
        ILogger<ServicioCorreoSmtp> logger)
    {
        _opciones = opciones.Value;
        _logger = logger;
    }

    public async Task<ResultadoEnvioCorreo> EnviarAsync(
        SolicitudCorreoElectronico solicitud,
        CancellationToken cancellationToken = default)
    {
        var idMensaje = $"mail.{Guid.NewGuid():N}@consultorioodontologia.co";

        if (!_opciones.UsarModoReal)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(_opciones.DirectorioSalidaLocal))
                {
                    Directory.CreateDirectory(_opciones.DirectorioSalidaLocal);
                    var seguro = solicitud.CorreoDestino.Replace("@", "_at_").Replace(".", "_");
                    var ruta = Path.Combine(_opciones.DirectorioSalidaLocal, $"{DateTimeOffset.UtcNow:yyyyMMdd_HHmmss}_{seguro}.html");
                    await File.WriteAllTextAsync(ruta, solicitud.CuerpoHtml, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No fue posible guardar copia local del correo simulado.");
            }

            _logger.LogInformation(
                "CORREO_SIMULADO Destino={Destino} Asunto={Asunto} IdMensaje={IdMensaje}",
                solicitud.CorreoDestino,
                solicitud.Asunto,
                idMensaje);

            return new ResultadoEnvioCorreo(true, true, idMensaje, null);
        }

        if (string.IsNullOrWhiteSpace(_opciones.ServidorSmtp) || string.IsNullOrWhiteSpace(_opciones.UsuarioSmtp) || string.IsNullOrWhiteSpace(_opciones.ContrasenaSmtp))
        {
            return new ResultadoEnvioCorreo(false, false, null, "Faltan credenciales SMTP (ServidorSmtp, UsuarioSmtp o ContrasenaSmtp).");
        }

        try
        {
            var mensaje = new MimeMessage();
            mensaje.MessageId = idMensaje;
            mensaje.From.Add(new MailboxAddress(_opciones.NombreRemitente, _opciones.CorreoRemitente));
            mensaje.To.Add(new MailboxAddress(solicitud.NombreDestino, solicitud.CorreoDestino));
            mensaje.Subject = solicitud.Asunto;

            var constructor = new BodyBuilder
            {
                HtmlBody = solicitud.CuerpoHtml,
                TextBody = solicitud.CuerpoTexto
            };
            mensaje.Body = constructor.ToMessageBody();

            using var cliente = new SmtpClient();
            var modoSeguridad = _opciones.UsarStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.SslOnConnect;

            await cliente.ConnectAsync(_opciones.ServidorSmtp, _opciones.Puerto, modoSeguridad, cancellationToken);
            await cliente.AuthenticateAsync(_opciones.UsuarioSmtp, _opciones.ContrasenaSmtp, cancellationToken);
            await cliente.SendAsync(new SendRequest(mensaje), cancellationToken);
            await cliente.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation(
                "CORREO_SMTP_ENVIADO Destino={Destino} Asunto={Asunto} IdMensaje={IdMensaje}",
                solicitud.CorreoDestino,
                solicitud.Asunto,
                idMensaje);

            return new ResultadoEnvioCorreo(true, false, idMensaje, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar correo SMTP hacia {Destino}", solicitud.CorreoDestino);
            return new ResultadoEnvioCorreo(false, false, null, ex.Message);
        }
    }
}
