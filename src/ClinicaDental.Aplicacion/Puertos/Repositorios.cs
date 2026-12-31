using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Clinica;
using ClinicaDental.Dominio.Facturacion;

namespace ClinicaDental.Aplicacion.Puertos;

public interface IUnidadDeTrabajo
{
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}

public interface IRepositorioPacientes
{
    Task<bool> ExistePorDocumentoHashAsync(string documentoHash, CancellationToken cancellationToken = default);
    Task<Paciente?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Paciente>> ListarRecientesAsync(int limite = 50, CancellationToken cancellationToken = default);
    Task AgregarAsync(Paciente paciente, CancellationToken cancellationToken = default);
}

public interface IRepositorioCitas
{
    Task<Cita?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Cita>> ListarRecientesAsync(int limite = 50, CancellationToken cancellationToken = default);
    Task<bool> ExisteTraslapeAsync(Guid odontologoId, Guid operatorioId, DateTimeOffset inicio, DateTimeOffset fin, CancellationToken cancellationToken = default);
    Task<bool> ExisteTraslapeExcluyendoAsync(Guid citaIdExcluir, Guid odontologoId, Guid operatorioId, DateTimeOffset inicio, DateTimeOffset fin, CancellationToken cancellationToken = default);
    Task<int> ContarActivasFuturasPorPacienteAsync(Guid pacienteId, DateTimeOffset ahora, CancellationToken cancellationToken = default);
    Task<int> ContarInasistenciasRecientesAsync(Guid pacienteId, DateTimeOffset desde, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Cita>> ListarSinConfirmarVencidasAsync(DateTimeOffset ahora, TimeSpan margenAntesCita, CancellationToken cancellationToken = default);
    Task AgregarAsync(Cita cita, CancellationToken cancellationToken = default);
}

public interface IRepositorioEncuentros
{
    Task<EncuentroClinico?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AgregarAsync(EncuentroClinico encuentro, CancellationToken cancellationToken = default);
}

public interface IRepositorioFacturas
{
    Task<Factura?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AgregarAsync(Factura factura, CancellationToken cancellationToken = default);
}

public interface IServicioCifrado
{
    string CalcularHashSha256(string valorPlano);
    byte[] Cifrar(string valorPlano);
    string Descifrar(byte[] valorCifrado);
}

public interface IServicioAuditoria
{
    Task RegistrarAsync(string accion, string tipoRecurso, string recursoId, string? detalleJson = null, CancellationToken cancellationToken = default);
}
