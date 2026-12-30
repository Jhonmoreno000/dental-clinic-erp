using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Clinica;
using ClinicaDental.Dominio.Facturacion;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infraestructura.Persistencia;

public sealed class RepositorioPacientesPg : IRepositorioPacientes
{
    private readonly ClinicaDbContext _db;

    public RepositorioPacientesPg(ClinicaDbContext db) => _db = db;

    public Task<bool> ExistePorDocumentoHashAsync(string documentoHash, CancellationToken cancellationToken = default)
        => _db.Pacientes.AnyAsync(p => p.DocumentoIdentidadHash == documentoHash, cancellationToken);

    public Task<Paciente?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Pacientes.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Paciente>> ListarRecientesAsync(int limite = 50, CancellationToken cancellationToken = default)
        => await _db.Pacientes.OrderByDescending(p => p.CreadoEn).Take(limite).ToListAsync(cancellationToken);

    public Task AgregarAsync(Paciente paciente, CancellationToken cancellationToken = default)
        => _db.Pacientes.AddAsync(paciente, cancellationToken).AsTask();
}

public sealed class RepositorioCitasPg : IRepositorioCitas
{
    private readonly ClinicaDbContext _db;

    public RepositorioCitasPg(ClinicaDbContext db) => _db = db;

    public Task<Cita?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Citas.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Cita>> ListarRecientesAsync(int limite = 50, CancellationToken cancellationToken = default)
        => await _db.Citas.OrderByDescending(c => c.FechaInicio).Take(limite).ToListAsync(cancellationToken);

    public Task<bool> ExisteTraslapeAsync(
        Guid odontologoId,
        Guid operatorioId,
        DateTimeOffset inicio,
        DateTimeOffset fin,
        CancellationToken cancellationToken = default)
        => _db.Citas.AnyAsync(
            c => c.Estado != EstadoCita.Cancelada
                 && c.Estado != EstadoCita.Inasistencia
                 && (c.OdontologoId == odontologoId || c.OperatorioId == operatorioId)
                 && c.FechaInicio < fin
                 && c.FechaFin > inicio,
            cancellationToken);

    public Task AgregarAsync(Cita cita, CancellationToken cancellationToken = default)
        => _db.Citas.AddAsync(cita, cancellationToken).AsTask();
}

public sealed class RepositorioEncuentrosPg : IRepositorioEncuentros
{
    private readonly ClinicaDbContext _db;

    public RepositorioEncuentrosPg(ClinicaDbContext db) => _db = db;

    public Task<EncuentroClinico?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.EncuentrosClinicos.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task AgregarAsync(EncuentroClinico encuentro, CancellationToken cancellationToken = default)
        => _db.EncuentrosClinicos.AddAsync(encuentro, cancellationToken).AsTask();
}

public sealed class RepositorioFacturasPg : IRepositorioFacturas
{
    private readonly ClinicaDbContext _db;

    public RepositorioFacturasPg(ClinicaDbContext db) => _db = db;

    public Task<Factura?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Facturas.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

    public Task AgregarAsync(Factura factura, CancellationToken cancellationToken = default)
        => _db.Facturas.AddAsync(factura, cancellationToken).AsTask();
}
