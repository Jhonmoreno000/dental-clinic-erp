using ClinicaDental.Dominio.Seguridad;

namespace ClinicaDental.Aplicacion.Puertos;

public sealed record ResultadoTokenJwt(
    string Token,
    DateTimeOffset ExpiraEnUtc,
    string RolCodigo);

public interface IRepositorioUsuarios
{
    Task<Usuario?> ObtenerPorCorreoAsync(string correoNormalizado, CancellationToken cancellationToken = default);
    Task<Usuario?> ObtenerPorIdAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<string> ObtenerRolPrincipalAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<bool> ExisteCorreoAsync(string correoNormalizado, CancellationToken cancellationToken = default);
    Task AgregarAsync(Usuario usuario, string rolCodigo, CancellationToken cancellationToken = default);
}

public interface IRepositorioCodigosRecuperacion
{
    Task AgregarAsync(CodigoRecuperacion codigo, CancellationToken cancellationToken = default);
    Task<CodigoRecuperacion?> ObtenerUltimoActivoAsync(Guid usuarioId, CancellationToken cancellationToken = default);
}

public interface IHashContrasena
{
    string GenerarHash(string contrasenaPlana);
    bool Verificar(string contrasenaPlana, string hashAlmacenado);
}

public interface IGeneradorTokenJwt
{
    ResultadoTokenJwt Generar(Usuario usuario, string rolCodigo);
}
