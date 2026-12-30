using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Dominio.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infraestructura.Persistencia;

public sealed class RolPg
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}

public sealed class UsuarioRolPg
{
    public Guid UsuarioId { get; set; }
    public Guid RolId { get; set; }
    public DateTimeOffset AsignadoEn { get; set; }
}

public sealed class OdontologoPg
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public string RegistroProfesional { get; set; } = string.Empty;
    public string Especialidad { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public sealed class RepositorioUsuariosPg : IRepositorioUsuarios
{
    private readonly ClinicaDbContext _db;

    public RepositorioUsuariosPg(ClinicaDbContext db) => _db = db;

    public Task<Usuario?> ObtenerPorCorreoAsync(string correoNormalizado, CancellationToken cancellationToken = default)
        => _db.Usuarios.FirstOrDefaultAsync(u => u.Correo == correoNormalizado, cancellationToken);

    public Task<Usuario?> ObtenerPorIdAsync(Guid usuarioId, CancellationToken cancellationToken = default)
        => _db.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);

    public async Task<string> ObtenerRolPrincipalAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var rol = await (
            from ur in _db.UsuariosRoles
            join r in _db.Roles on ur.RolId equals r.Id
            where ur.UsuarioId == usuarioId
            select r.Codigo
        ).FirstOrDefaultAsync(cancellationToken);

        return rol ?? "PACIENTE";
    }

    public Task<bool> ExisteCorreoAsync(string correoNormalizado, CancellationToken cancellationToken = default)
        => _db.Usuarios.AnyAsync(u => u.Correo == correoNormalizado, cancellationToken);

    public async Task AgregarAsync(Usuario usuario, string rolCodigo, CancellationToken cancellationToken = default)
    {
        await _db.Usuarios.AddAsync(usuario, cancellationToken);

        var rol = await _db.Roles.FirstOrDefaultAsync(r => r.Codigo == rolCodigo, cancellationToken);
        if (rol is not null)
        {
            await _db.UsuariosRoles.AddAsync(new UsuarioRolPg
            {
                UsuarioId = usuario.Id,
                RolId = rol.Id,
                AsignadoEn = DateTimeOffset.UtcNow
            }, cancellationToken);
        }
    }
}

public sealed class RepositorioCodigosRecuperacionPg : IRepositorioCodigosRecuperacion
{
    private readonly ClinicaDbContext _db;

    public RepositorioCodigosRecuperacionPg(ClinicaDbContext db) => _db = db;

    public Task AgregarAsync(CodigoRecuperacion codigo, CancellationToken cancellationToken = default)
        => _db.CodigosRecuperacion.AddAsync(codigo, cancellationToken).AsTask();

    public Task<CodigoRecuperacion?> ObtenerUltimoActivoAsync(Guid usuarioId, CancellationToken cancellationToken = default)
        => _db.CodigosRecuperacion
            .Where(c => c.UsuarioId == usuarioId && !c.Usado)
            .OrderByDescending(c => c.CreadoEn)
            .FirstOrDefaultAsync(cancellationToken);
}

public sealed class RepositorioCorreosPg : IRepositorioCorreos
{
    private readonly ClinicaDbContext _db;

    public RepositorioCorreosPg(ClinicaDbContext db) => _db = db;

    public Task AgregarAsync(RegistroCorreo registro, CancellationToken cancellationToken = default)
        => _db.RegistrosCorreo.AddAsync(registro, cancellationToken).AsTask();

    public async Task<IReadOnlyList<RegistroCorreo>> ListarRecientesAsync(
        int limite = 30,
        CancellationToken cancellationToken = default)
        => await _db.RegistrosCorreo
            .OrderByDescending(r => r.EnviadoEn)
            .Take(limite)
            .ToListAsync(cancellationToken);
}

public sealed class RepositorioOdontologosPg : IRepositorioOdontologos
{
    private readonly ClinicaDbContext _db;

    public RepositorioOdontologosPg(ClinicaDbContext db) => _db = db;

    public async Task<InfoOdontologo?> ObtenerPorIdAsync(Guid odontologoId, CancellationToken cancellationToken = default)
    {
        return await (
            from o in _db.Odontologos
            join u in _db.Usuarios on o.UsuarioId equals u.Id
            where o.Id == odontologoId && o.Activo
            select new InfoOdontologo(o.Id, u.NombreCompleto, u.Correo, o.Especialidad, o.RegistroProfesional)
        ).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InfoOdontologo>> ListarActivosAsync(CancellationToken cancellationToken = default)
    {
        return await (
            from o in _db.Odontologos
            join u in _db.Usuarios on o.UsuarioId equals u.Id
            where o.Activo
            orderby u.NombreCompleto
            select new InfoOdontologo(o.Id, u.NombreCompleto, u.Correo, o.Especialidad, o.RegistroProfesional)
        ).ToListAsync(cancellationToken);
    }
}
