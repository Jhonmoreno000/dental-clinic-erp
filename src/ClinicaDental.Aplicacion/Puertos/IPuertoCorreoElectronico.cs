using ClinicaDental.Dominio.Notificaciones;

namespace ClinicaDental.Aplicacion.Puertos;

public sealed record SolicitudCorreoElectronico(
    string CorreoDestino,
    string NombreDestino,
    string Asunto,
    string CuerpoHtml,
    string CuerpoTexto);

public sealed record ResultadoEnvioCorreo(
    bool Exitoso,
    bool FueSimulado,
    string? IdMensaje,
    string? Error);

public sealed record InfoOdontologo(
    Guid Id,
    string NombreCompleto,
    string Correo,
    string Especialidad,
    string RegistroProfesional);

public interface IServicioCorreoElectronico
{
    Task<ResultadoEnvioCorreo> EnviarAsync(
        SolicitudCorreoElectronico solicitud,
        CancellationToken cancellationToken = default);
}

public interface IRepositorioCorreos
{
    Task AgregarAsync(RegistroCorreo registro, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RegistroCorreo>> ListarRecientesAsync(int limite = 30, CancellationToken cancellationToken = default);
}

public interface IRepositorioOdontologos
{
    Task<InfoOdontologo?> ObtenerPorIdAsync(Guid odontologoId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InfoOdontologo>> ListarActivosAsync(CancellationToken cancellationToken = default);
}
