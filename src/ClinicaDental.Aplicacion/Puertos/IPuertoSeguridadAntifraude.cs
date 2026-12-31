using ClinicaDental.Dominio.Seguridad;

namespace ClinicaDental.Aplicacion.Puertos;

public sealed record DesafioHumanoEmitido(
    string DesafioId,
    string Pregunta,
    long EmitidoEnUnix,
    string FirmaHmac,
    bool TurnstileHabilitado,
    string? TurnstileSiteKey);

public sealed record RespuestaDesafioHumano(
    string? DesafioId,
    long EmitidoEnUnix,
    string? FirmaHmac,
    string? Respuesta,
    string? CampoTrampa = null,
    string? TurnstileToken = null);

public interface IServicioVerificacionHumana
{
    DesafioHumanoEmitido GenerarDesafio(string proposito);
    Task ValidarAsync(RespuestaDesafioHumano respuesta, string proposito, string? ipRemota, CancellationToken cancellationToken = default);
}

public interface IRepositorioVerificacionesCita
{
    Task<VerificacionCita?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<VerificacionCita?> ObtenerUltimaPorUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task AgregarAsync(VerificacionCita verificacion, CancellationToken cancellationToken = default);
}
