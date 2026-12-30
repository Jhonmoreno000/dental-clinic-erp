using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Notificaciones;

public enum TipoDestinatarioCorreo
{
    Paciente,
    Odontologo,
    Usuario
}

public enum EstadoEnvioCorreo
{
    Enviado,
    Simulado,
    Fallido
}

public sealed class RegistroCorreo : EntidadBase
{
    public Guid? CitaId { get; private set; }
    public TipoDestinatarioCorreo TipoDestinatario { get; private set; }
    public string CorreoDestino { get; private set; } = string.Empty;
    public string Asunto { get; private set; } = string.Empty;
    public EstadoEnvioCorreo Estado { get; private set; }
    public string? IdMensaje { get; private set; }
    public string? DetalleError { get; private set; }
    public DateTimeOffset EnviadoEn { get; private set; }

    private RegistroCorreo() { }

    public static RegistroCorreo Registrar(
        Guid id,
        Guid? citaId,
        TipoDestinatarioCorreo tipoDestinatario,
        string correoDestino,
        string asunto,
        EstadoEnvioCorreo estado,
        string? idMensaje = null,
        string? detalleError = null)
    {
        if (string.IsNullOrWhiteSpace(correoDestino) || !correoDestino.Contains('@'))
            throw new ExcepcionDominio("CORREO_DESTINO_INVALIDO", "El correo de destino debe ser valido.");

        if (string.IsNullOrWhiteSpace(asunto))
            throw new ExcepcionDominio("ASUNTO_REQUERIDO", "El asunto del correo es obligatorio.");

        return new RegistroCorreo
        {
            Id = id,
            CitaId = citaId,
            TipoDestinatario = tipoDestinatario,
            CorreoDestino = correoDestino.Trim().ToLowerInvariant(),
            Asunto = asunto.Trim(),
            Estado = estado,
            IdMensaje = idMensaje,
            DetalleError = detalleError,
            EnviadoEn = DateTimeOffset.UtcNow
        };
    }
}
