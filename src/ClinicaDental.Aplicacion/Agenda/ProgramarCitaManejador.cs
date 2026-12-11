using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Aplicacion.Agenda;

public sealed record ProgramarCitaComando(
    Guid PacienteId,
    Guid OdontologoId,
    Guid OperatorioId,
    DateTimeOffset FechaInicio,
    DateTimeOffset FechaFin);

public sealed record CitaProgramadaResultado(Guid Id, EstadoCita Estado);

public sealed class ProgramarCitaManejador
{
    private readonly IRepositorioCitas _repositorio;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public ProgramarCitaManejador(
        IRepositorioCitas repositorio,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _repositorio = repositorio;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<CitaProgramadaResultado> EjecutarAsync(
        ProgramarCitaComando comando,
        CancellationToken cancellationToken = default)
    {
        if (await _repositorio.ExisteTraslapeAsync(
            comando.OdontologoId,
            comando.OperatorioId,
            comando.FechaInicio,
            comando.FechaFin,
            cancellationToken))
        {
            throw new ExcepcionDominio("HORARIO_OCUPADO", "Existe un traslape de horario para el odontologo o el operatorio seleccionado.");
        }

        var cita = Cita.Programar(
            Guid.NewGuid(),
            comando.PacienteId,
            comando.OdontologoId,
            comando.OperatorioId,
            comando.FechaInicio,
            comando.FechaFin);

        await _repositorio.AgregarAsync(cita, cancellationToken);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        await _auditoria.RegistrarAsync("CREATE", "Cita", cita.Id.ToString(), cancellationToken: cancellationToken);

        return new CitaProgramadaResultado(cita.Id, cita.Estado);
    }
}
