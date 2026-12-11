using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Notificaciones;

namespace ClinicaDental.Aplicacion.Notificaciones;

public enum AccionRespuestaWhatsApp
{
    Confirmar,
    Posponer,
    Rechazar
}

public sealed record RespuestaWhatsAppComando(
    Guid CitaId,
    string TelefonoRemitente,
    string TextoRespuesta);

public sealed record RespuestaWhatsAppResultado(
    Guid CitaId,
    AccionRespuestaWhatsApp Accion,
    string EstadoCitaActual,
    string MensajeConfirmacionEnviado);

public sealed class ProcesarRespuestaWhatsAppManejador
{
    private readonly IRepositorioCitas _repositorioCitas;
    private readonly IRepositorioNotificaciones _repositorioNotificaciones;
    private readonly IRepositorioAlertas _repositorioAlertas;
    private readonly IServicioWhatsApp _servicioWhatsApp;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public ProcesarRespuestaWhatsAppManejador(
        IRepositorioCitas repositorioCitas,
        IRepositorioNotificaciones repositorioNotificaciones,
        IRepositorioAlertas repositorioAlertas,
        IServicioWhatsApp servicioWhatsApp,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _repositorioCitas = repositorioCitas;
        _repositorioNotificaciones = repositorioNotificaciones;
        _repositorioAlertas = repositorioAlertas;
        _servicioWhatsApp = servicioWhatsApp;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<RespuestaWhatsAppResultado> EjecutarAsync(
        RespuestaWhatsAppComando comando,
        CancellationToken cancellationToken = default)
    {
        var accion = InterpretarAccion(comando.TextoRespuesta);
        var cita = await _repositorioCitas.ObtenerPorIdAsync(comando.CitaId, cancellationToken)
            ?? throw new ExcepcionDominio("CITA_NO_ENCONTRADA", "La cita referenciada por el mensaje no existe.");

        var notificacion = await _repositorioNotificaciones.ObtenerUltimaPorCitaAsync(comando.CitaId, cancellationToken);
        string mensajeRespuesta;

        switch (accion)
        {
            case AccionRespuestaWhatsApp.Confirmar:
                cita.Confirmar();
                notificacion?.ConfirmarPorPaciente();
                mensajeRespuesta = "Su cita odontologica ha sido CONFIRMADA. Lo esperamos 10 minutos antes de la hora programada.";
                break;

            case AccionRespuestaWhatsApp.Posponer:
                notificacion?.MarcarPosponerSolicitado();
                var alertaPosponer = AlertaOperativa.Crear(
                    Guid.NewGuid(),
                    TipoAlertaOperativa.SolicitudReprogramacion,
                    SeveridadAlerta.Alta,
                    "Cita",
                    cita.Id,
                    "Paciente solicito posponer cita por WhatsApp",
                    $"La cita {cita.Id} programada para {cita.FechaInicio:dd/MM/yyyy HH:mm} requiere reprogramacion.");
                await _repositorioAlertas.AgregarAsync(alertaPosponer, cancellationToken);
                mensajeRespuesta = "Hemos recibido su solicitud para POSPONER la cita. Nuestro equipo de recepcion se comunicara pronto con nuevos horarios.";
                break;

            case AccionRespuestaWhatsApp.Rechazar:
                cita.Cancelar("Rechazada por el paciente via WhatsApp");
                notificacion?.MarcarRechazadaPorPaciente();
                var alertaRechazar = AlertaOperativa.Crear(
                    Guid.NewGuid(),
                    TipoAlertaOperativa.CitaRechazadaPorPaciente,
                    SeveridadAlerta.Media,
                    "Cita",
                    cita.Id,
                    "Paciente rechazo la cita por WhatsApp",
                    $"La cita {cita.Id} fue cancelada automaticamente y el sillon quedo liberado.");
                await _repositorioAlertas.AgregarAsync(alertaRechazar, cancellationToken);
                mensajeRespuesta = "Su cita ha sido CANCELADA segun su solicitud. Si desea agendar nuevamente, escribanos por este medio.";
                break;

            default:
                throw new ExcepcionDominio("ACCION_WHATSAPP_NO_SOPORTADA", "Accion no soportada.");
        }

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(comando.TelefonoRemitente))
            await _servicioWhatsApp.EnviarMensajeAsync(comando.TelefonoRemitente, mensajeRespuesta, cancellationToken);

        await _auditoria.RegistrarAsync("WHATSAPP_REPLY_" + accion.ToString().ToUpperInvariant(), "Cita", cita.Id.ToString(), cancellationToken: cancellationToken);

        return new RespuestaWhatsAppResultado(cita.Id, accion, cita.Estado.ToString(), mensajeRespuesta);
    }

    public static AccionRespuestaWhatsApp InterpretarAccion(string texto)
    {
        var normalizado = texto.Trim().ToUpperInvariant();
        if (normalizado.Contains("CONFIRMAR") || normalizado == "1" || normalizado == "SI")
            return AccionRespuestaWhatsApp.Confirmar;
        if (normalizado.Contains("POSPONER") || normalizado.Contains("REPROGRAMAR") || normalizado == "2")
            return AccionRespuestaWhatsApp.Posponer;
        if (normalizado.Contains("RECHAZAR") || normalizado.Contains("CANCELAR") || normalizado == "3" || normalizado == "NO")
            return AccionRespuestaWhatsApp.Rechazar;

        throw new ExcepcionDominio(
            "RESPUESTA_WHATSAPP_NO_RECONOCIDA",
            "Responda CONFIRMAR, POSPONER o RECHAZAR para gestionar su cita.");
    }
}
