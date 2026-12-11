using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Notificaciones;

public enum CanalNotificacion
{
    WhatsApp,
    Correo,
    SMS
}

public enum TipoAutomatizacion
{
    Recordatorio24h,
    Recordatorio2h,
    ConfirmacionCita,
    SeguimientoPostOperatorio,
    SeguimientoInasistencia,
    AlertaBioseguridad
}

public enum EstadoNotificacion
{
    Pendiente,
    Enviada,
    Fallida,
    Cancelada,
    ConfirmadaPorPaciente,
    PosponerSolicitado,
    RechazadaPorPaciente
}

public sealed class NotificacionCita : RaizAgregado
{
    public Guid? CitaId { get; private set; }
    public Guid PacienteId { get; private set; }
    public TipoAutomatizacion TipoAutomatizacion { get; private set; }
    public CanalNotificacion Canal { get; private set; }
    public byte[] TelefonoDestinoCifrado { get; private set; } = [];
    public string MensajeRenderizado { get; private set; } = string.Empty;
    public DateTimeOffset ProgramadaPara { get; private set; }
    public EstadoNotificacion Estado { get; private set; }
    public short Intentos { get; private set; }
    public short MaxIntentos { get; private set; } = 3;
    public string? IdExternoProveedor { get; private set; }
    public string? UltimoError { get; private set; }
    public DateTimeOffset CreadaEn { get; private set; }
    public DateTimeOffset? EnviadaEn { get; private set; }

    private NotificacionCita() { }

    public static NotificacionCita Programar(
        Guid id,
        Guid? citaId,
        Guid pacienteId,
        TipoAutomatizacion tipo,
        CanalNotificacion canal,
        byte[] telefonoDestinoCifrado,
        string mensajeRenderizado,
        DateTimeOffset programadaPara)
    {
        if (telefonoDestinoCifrado is null || telefonoDestinoCifrado.Length == 0)
            throw new ExcepcionDominio("TELEFONO_DESTINO_REQUERIDO", "El telefono destino cifrado es obligatorio.");

        if (string.IsNullOrWhiteSpace(mensajeRenderizado))
            throw new ExcepcionDominio("MENSAJE_REQUERIDO", "El mensaje de notificacion no puede estar vacio.");

        return new NotificacionCita
        {
            Id = id,
            CitaId = citaId,
            PacienteId = pacienteId,
            TipoAutomatizacion = tipo,
            Canal = canal,
            TelefonoDestinoCifrado = telefonoDestinoCifrado,
            MensajeRenderizado = mensajeRenderizado.Trim(),
            ProgramadaPara = programadaPara,
            Estado = EstadoNotificacion.Pendiente,
            Intentos = 0,
            CreadaEn = DateTimeOffset.UtcNow
        };
    }

    public void MarcarEnviada(string idExternoProveedor)
    {
        if (Estado != EstadoNotificacion.Pendiente)
            throw new ExcepcionDominio("ESTADO_NOTIFICACION_INVALIDO", "Solo una notificacion Pendiente puede marcarse como Enviada.");

        Intentos++;
        Estado = EstadoNotificacion.Enviada;
        IdExternoProveedor = idExternoProveedor;
        EnviadaEn = DateTimeOffset.UtcNow;
        UltimoError = null;
        Version++;
    }

    public void RegistrarIntentoFallido(string error, TimeSpan retrasoReintento)
    {
        if (Estado != EstadoNotificacion.Pendiente)
            return;

        Intentos++;
        UltimoError = error;

        if (Intentos >= MaxIntentos)
        {
            Estado = EstadoNotificacion.Fallida;
        }
        else
        {
            ProgramadaPara = DateTimeOffset.UtcNow.Add(retrasoReintento);
        }

        Version++;
    }

    public void ConfirmarPorPaciente()
    {
        if (Estado is not (EstadoNotificacion.Enviada or EstadoNotificacion.Pendiente))
            throw new ExcepcionDominio("ESTADO_NOTIFICACION_INVALIDO", "No se puede confirmar una notificacion cancelada o fallida.");

        Estado = EstadoNotificacion.ConfirmadaPorPaciente;
        Version++;
    }

    public void MarcarPosponerSolicitado()
    {
        if (Estado is not (EstadoNotificacion.Enviada or EstadoNotificacion.Pendiente))
            throw new ExcepcionDominio("ESTADO_NOTIFICACION_INVALIDO", "No se puede posponer una notificacion cancelada o fallida.");

        Estado = EstadoNotificacion.PosponerSolicitado;
        Version++;
    }

    public void MarcarRechazadaPorPaciente()
    {
        if (Estado is not (EstadoNotificacion.Enviada or EstadoNotificacion.Pendiente))
            throw new ExcepcionDominio("ESTADO_NOTIFICACION_INVALIDO", "No se puede rechazar una notificacion cancelada o fallida.");

        Estado = EstadoNotificacion.RechazadaPorPaciente;
        Version++;
    }

    public void Cancelar()
    {
        if (Estado == EstadoNotificacion.Enviada)
            return;

        Estado = EstadoNotificacion.Cancelada;
        Version++;
    }
}

public static class PlantillaRecordatorioWhatsApp
{
    public static string GenerarRecordatorioCita(
        string nombrePaciente,
        DateTimeOffset fechaCitaLocal,
        string nombreOdontologo,
        string nombreOperatorio)
    {
        var fecha = fechaCitaLocal.ToString("dd/MM/yyyy");
        var hora = fechaCitaLocal.ToString("HH:mm");
        return $"Hola {nombrePaciente}, le recordamos su cita odontologica el {fecha} a las {hora} con {nombreOdontologo} en {nombreOperatorio}. Responda CONFIRMAR para validar su asistencia.";
    }
}
