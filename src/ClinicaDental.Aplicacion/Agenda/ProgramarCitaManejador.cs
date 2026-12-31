using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Notificaciones;

namespace ClinicaDental.Aplicacion.Agenda;

public sealed record ProgramarCitaComando(
    Guid PacienteId,
    Guid OdontologoId,
    Guid OperatorioId,
    DateTimeOffset FechaInicio,
    DateTimeOffset FechaFin,
    string Procedimiento = "Valoracion Odontologica",
    decimal ValorConsulta = 80000m,
    string? NombrePaciente = null,
    string? CorreoPaciente = null,
    string? TelefonoPaciente = null,
    string? NombreOdontologo = null,
    string? CorreoOdontologo = null,
    string? EspecialidadOdontologo = null,
    string? NombreOperatorio = null,
    bool VerificadaHumano = false,
    string CanalVerificacion = "PERSONAL_CLINICO",
    DateTimeOffset? ConfirmarAntesDe = null,
    bool CompromisoAsistenciaAceptado = false);

public sealed record DetalleEnvioCorreoCita(
    string CorreoDestino,
    bool Enviado,
    string Estado,
    string? IdMensaje,
    string? Error);

public sealed record CitaProgramadaResultado(
    Guid Id,
    EstadoCita Estado,
    string Procedimiento,
    decimal ValorConsulta,
    DetalleEnvioCorreoCita? CorreoPaciente,
    DetalleEnvioCorreoCita? CorreoOdontologo);

public sealed class ProgramarCitaManejador
{
    private readonly IRepositorioCitas _repositorio;
    private readonly IRepositorioOdontologos _odontologos;
    private readonly IServicioCorreoElectronico _servicioCorreo;
    private readonly IRepositorioCorreos _registroCorreos;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public ProgramarCitaManejador(
        IRepositorioCitas repositorio,
        IRepositorioOdontologos odontologos,
        IServicioCorreoElectronico servicioCorreo,
        IRepositorioCorreos registroCorreos,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _repositorio = repositorio;
        _odontologos = odontologos;
        _servicioCorreo = servicioCorreo;
        _registroCorreos = registroCorreos;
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

        var infoOdontologo = await _odontologos.ObtenerPorIdAsync(comando.OdontologoId, cancellationToken);
        var nombreOdontologo = !string.IsNullOrWhiteSpace(comando.NombreOdontologo)
            ? comando.NombreOdontologo.Trim()
            : infoOdontologo?.NombreCompleto ?? "Especialista Asignado";
        var correoOdontologo = !string.IsNullOrWhiteSpace(comando.CorreoOdontologo)
            ? comando.CorreoOdontologo.Trim().ToLowerInvariant()
            : infoOdontologo?.Correo;
        var especialidad = !string.IsNullOrWhiteSpace(comando.EspecialidadOdontologo)
            ? comando.EspecialidadOdontologo.Trim()
            : infoOdontologo?.Especialidad ?? "Odontologia Integral";

        var nombrePaciente = !string.IsNullOrWhiteSpace(comando.NombrePaciente)
            ? comando.NombrePaciente.Trim()
            : "Paciente del Consultorio";
        var correoPaciente = string.IsNullOrWhiteSpace(comando.CorreoPaciente)
            ? null
            : comando.CorreoPaciente.Trim().ToLowerInvariant();
        var nombreOperatorio = !string.IsNullOrWhiteSpace(comando.NombreOperatorio)
            ? comando.NombreOperatorio.Trim()
            : "Operatorio Asignado";

        var cita = Cita.Programar(
            Guid.NewGuid(),
            comando.PacienteId,
            comando.OdontologoId,
            comando.OperatorioId,
            comando.FechaInicio,
            comando.FechaFin,
            comando.Procedimiento,
            comando.ValorConsulta,
            nombrePaciente,
            correoPaciente,
            nombreOdontologo,
            correoOdontologo,
            comando.VerificadaHumano,
            comando.CanalVerificacion,
            comando.ConfirmarAntesDe,
            comando.CompromisoAsistenciaAceptado);

        await _repositorio.AgregarAsync(cita, cancellationToken);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        await _auditoria.RegistrarAsync("CREATE", "Cita", cita.Id.ToString(), cancellationToken: cancellationToken);

        var datosCorreo = new DatosCorreoCita(
            cita.Id,
            nombrePaciente,
            correoPaciente ?? "sin-correo@consultorio.local",
            comando.TelefonoPaciente,
            nombreOdontologo,
            correoOdontologo ?? "agenda@consultorioodontologia.co",
            especialidad,
            cita.Procedimiento,
            cita.ValorConsulta,
            cita.FechaInicio,
            cita.FechaFin,
            nombreOperatorio,
            ConfirmarAntesDe: cita.ConfirmarAntesDe);

        DetalleEnvioCorreoCita? resultadoPaciente = null;
        if (!string.IsNullOrWhiteSpace(correoPaciente))
        {
            var solicitudPaciente = PlantillasCorreoCita.ConstruirConfirmacionPaciente(datosCorreo);
            resultadoPaciente = await EnviarYRegistrarAsync(
                cita.Id,
                TipoDestinatarioCorreo.Paciente,
                solicitudPaciente,
                cancellationToken);
        }

        DetalleEnvioCorreoCita? resultadoOdontologo = null;
        if (!string.IsNullOrWhiteSpace(correoOdontologo))
        {
            var solicitudOdontologo = PlantillasCorreoCita.ConstruirNotificacionOdontologo(datosCorreo);
            resultadoOdontologo = await EnviarYRegistrarAsync(
                cita.Id,
                TipoDestinatarioCorreo.Odontologo,
                solicitudOdontologo,
                cancellationToken);
        }

        if (resultadoPaciente is not null || resultadoOdontologo is not null)
        {
            await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        }

        return new CitaProgramadaResultado(
            cita.Id,
            cita.Estado,
            cita.Procedimiento,
            cita.ValorConsulta,
            resultadoPaciente,
            resultadoOdontologo);
    }

    private async Task<DetalleEnvioCorreoCita> EnviarYRegistrarAsync(
        Guid citaId,
        TipoDestinatarioCorreo tipo,
        SolicitudCorreoElectronico solicitud,
        CancellationToken cancellationToken)
    {
        var envio = await _servicioCorreo.EnviarAsync(solicitud, cancellationToken);
        var estado = !envio.Exitoso
            ? EstadoEnvioCorreo.Fallido
            : envio.FueSimulado ? EstadoEnvioCorreo.Simulado : EstadoEnvioCorreo.Enviado;

        await _registroCorreos.AgregarAsync(
            RegistroCorreo.Registrar(
                Guid.NewGuid(),
                citaId,
                tipo,
                solicitud.CorreoDestino,
                solicitud.Asunto,
                estado,
                envio.IdMensaje,
                envio.Error),
            cancellationToken);

        return new DetalleEnvioCorreoCita(
            solicitud.CorreoDestino,
            envio.Exitoso,
            estado.ToString(),
            envio.IdMensaje,
            envio.Error);
    }
}
