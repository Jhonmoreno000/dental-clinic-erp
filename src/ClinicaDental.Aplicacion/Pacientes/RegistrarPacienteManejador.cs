using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Clinica;
using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Aplicacion.Pacientes;

public sealed record RegistrarPacienteComando(
    string DocumentoIdentidad,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    SexoBiologico SexoBiologico,
    string Telefono,
    string? Correo,
    string? NombreAcudiente,
    string? TelefonoAcudiente);

public sealed record PacienteRegistradoResultado(Guid Id, string Nombres, string Apellidos);

public sealed class RegistrarPacienteManejador
{
    private readonly IRepositorioPacientes _repositorio;
    private readonly IServicioCifrado _cifrado;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public RegistrarPacienteManejador(
        IRepositorioPacientes repositorio,
        IServicioCifrado cifrado,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _repositorio = repositorio;
        _cifrado = cifrado;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<PacienteRegistradoResultado> EjecutarAsync(
        RegistrarPacienteComando comando,
        CancellationToken cancellationToken = default)
    {
        var documentoHash = _cifrado.CalcularHashSha256(comando.DocumentoIdentidad.Trim());
        if (await _repositorio.ExistePorDocumentoHashAsync(documentoHash, cancellationToken))
            throw new ExcepcionDominio("DOCUMENTO_DUPLICADO", "Ya existe un paciente registrado con ese documento nacional.");

        var paciente = Paciente.Registrar(
            Guid.NewGuid(),
            documentoHash,
            _cifrado.Cifrar(comando.DocumentoIdentidad.Trim()),
            comando.Nombres,
            comando.Apellidos,
            comando.FechaNacimiento,
            comando.SexoBiologico,
            _cifrado.Cifrar(comando.Telefono.Trim()),
            string.IsNullOrWhiteSpace(comando.Correo) ? null : _cifrado.Cifrar(comando.Correo.Trim()),
            comando.NombreAcudiente,
            string.IsNullOrWhiteSpace(comando.TelefonoAcudiente) ? null : _cifrado.Cifrar(comando.TelefonoAcudiente.Trim()),
            DateOnly.FromDateTime(DateTime.UtcNow));

        await _repositorio.AgregarAsync(paciente, cancellationToken);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        await _auditoria.RegistrarAsync("CREATE", "Paciente", paciente.Id.ToString(), cancellationToken: cancellationToken);

        return new PacienteRegistradoResultado(paciente.Id, paciente.Nombres, paciente.Apellidos);
    }
}
