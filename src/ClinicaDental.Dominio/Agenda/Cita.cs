using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Agenda;

public enum EstadoCita
{
    Programada,
    Confirmada,
    EnSala,
    EnAtencion,
    Completada,
    Cancelada,
    Inasistencia
}

public sealed class Cita : RaizAgregado
{
    public Guid PacienteId { get; private set; }
    public Guid OdontologoId { get; private set; }
    public Guid OperatorioId { get; private set; }
    public DateTimeOffset FechaInicio { get; private set; }
    public DateTimeOffset FechaFin { get; private set; }
    public string Procedimiento { get; private set; } = "Valoracion Odontologica";
    public decimal ValorConsulta { get; private set; }
    public string? NombrePaciente { get; private set; }
    public string? CorreoPaciente { get; private set; }
    public string? NombreOdontologo { get; private set; }
    public string? CorreoOdontologo { get; private set; }
    public EstadoCita Estado { get; private set; }
    public string? MotivoCancelacion { get; private set; }
    public bool VerificadaHumano { get; private set; }
    public string CanalVerificacion { get; private set; } = "PERSONAL_CLINICO";
    public DateTimeOffset? ConfirmarAntesDe { get; private set; }
    public bool CompromisoAsistenciaAceptado { get; private set; }
    public DateTimeOffset? ConfirmadaEn { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    private Cita() { }

    public static Cita Programar(
        Guid id,
        Guid pacienteId,
        Guid odontologoId,
        Guid operatorioId,
        DateTimeOffset fechaInicio,
        DateTimeOffset fechaFin,
        string procedimiento = "Valoracion Odontologica",
        decimal valorConsulta = 80000m,
        string? nombrePaciente = null,
        string? correoPaciente = null,
        string? nombreOdontologo = null,
        string? correoOdontologo = null,
        bool verificadaHumano = false,
        string canalVerificacion = "PERSONAL_CLINICO",
        DateTimeOffset? confirmarAntesDe = null,
        bool compromisoAsistenciaAceptado = false)
    {
        if (fechaFin <= fechaInicio)
            throw new ExcepcionDominio("RANGO_HORARIO_INVALIDO", "RN-05: La fecha de fin debe ser posterior a la fecha de inicio.");

        if (valorConsulta < 0)
            throw new ExcepcionDominio("VALOR_CONSULTA_INVALIDO", "El valor de la consulta no puede ser negativo.");

        return new Cita
        {
            Id = id,
            PacienteId = pacienteId,
            OdontologoId = odontologoId,
            OperatorioId = operatorioId,
            FechaInicio = fechaInicio,
            FechaFin = fechaFin,
            Procedimiento = string.IsNullOrWhiteSpace(procedimiento) ? "Valoracion Odontologica" : procedimiento.Trim(),
            ValorConsulta = valorConsulta,
            NombrePaciente = string.IsNullOrWhiteSpace(nombrePaciente) ? null : nombrePaciente.Trim(),
            CorreoPaciente = string.IsNullOrWhiteSpace(correoPaciente) ? null : correoPaciente.Trim().ToLowerInvariant(),
            NombreOdontologo = string.IsNullOrWhiteSpace(nombreOdontologo) ? null : nombreOdontologo.Trim(),
            CorreoOdontologo = string.IsNullOrWhiteSpace(correoOdontologo) ? null : correoOdontologo.Trim().ToLowerInvariant(),
            Estado = EstadoCita.Programada,
            VerificadaHumano = verificadaHumano,
            CanalVerificacion = string.IsNullOrWhiteSpace(canalVerificacion) ? "PERSONAL_CLINICO" : canalVerificacion.Trim().ToUpperInvariant(),
            ConfirmarAntesDe = confirmarAntesDe,
            CompromisoAsistenciaAceptado = compromisoAsistenciaAceptado,
            CreadoEn = DateTimeOffset.UtcNow
        };
    }

    public void Confirmar()
    {
        if (Estado != EstadoCita.Programada)
            throw new ExcepcionDominio("TRANSICION_INVALIDA", "Solo una cita Programada puede confirmarse.");
        Estado = EstadoCita.Confirmada;
        ConfirmadaEn = DateTimeOffset.UtcNow;
        Version++;
    }

    public void RegistrarIngresoSala()
    {
        if (Estado is not (EstadoCita.Programada or EstadoCita.Confirmada))
            throw new ExcepcionDominio("TRANSICION_INVALIDA", "La cita debe estar Programada o Confirmada para ingresar a sala.");
        Estado = EstadoCita.EnSala;
        Version++;
    }

    public void IniciarAtencion()
    {
        if (Estado != EstadoCita.EnSala)
            throw new ExcepcionDominio("TRANSICION_INVALIDA", "El paciente debe estar EnSala para iniciar la atencion.");
        Estado = EstadoCita.EnAtencion;
        Version++;
    }

    public void Completar()
    {
        if (Estado != EstadoCita.EnAtencion)
            throw new ExcepcionDominio("TRANSICION_INVALIDA", "La cita debe estar EnAtencion para completarse.");
        Estado = EstadoCita.Completada;
        Version++;
    }

    public void Reprogramar(
        DateTimeOffset nuevaFechaInicio,
        DateTimeOffset nuevaFechaFin,
        Guid? nuevoOdontologoId = null,
        string? nombreOdontologo = null,
        string? correoOdontologo = null,
        Guid? nuevoOperatorioId = null)
    {
        if (Estado is EstadoCita.Completada or EstadoCita.Cancelada)
            throw new ExcepcionDominio("TRANSICION_INVALIDA", "No se puede reprogramar una cita completada o cancelada.");
        if (nuevaFechaFin <= nuevaFechaInicio)
            throw new ExcepcionDominio("RANGO_HORARIO_INVALIDO", "RN-05: La fecha de fin debe ser posterior a la fecha de inicio.");

        FechaInicio = nuevaFechaInicio;
        FechaFin = nuevaFechaFin;
        if (nuevoOdontologoId.HasValue && nuevoOdontologoId.Value != Guid.Empty)
            OdontologoId = nuevoOdontologoId.Value;
        if (!string.IsNullOrWhiteSpace(nombreOdontologo))
            NombreOdontologo = nombreOdontologo.Trim();
        if (!string.IsNullOrWhiteSpace(correoOdontologo))
            CorreoOdontologo = correoOdontologo.Trim().ToLowerInvariant();
        if (nuevoOperatorioId.HasValue && nuevoOperatorioId.Value != Guid.Empty)
            OperatorioId = nuevoOperatorioId.Value;

        Estado = EstadoCita.Programada;
        Version++;
    }

    public void Cancelar(string motivo)
    {
        if (Estado is EstadoCita.Completada or EstadoCita.Cancelada)
            throw new ExcepcionDominio("TRANSICION_INVALIDA", "No se puede cancelar una cita completada o ya cancelada.");
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ExcepcionDominio("MOTIVO_REQUERIDO", "Debe especificar el motivo de cancelacion.");

        Estado = EstadoCita.Cancelada;
        MotivoCancelacion = motivo.Trim();
        Version++;
    }

    public void RegistrarInasistencia(string? observacion = null)
    {
        if (Estado is not (EstadoCita.Programada or EstadoCita.Confirmada or EstadoCita.EnSala))
            throw new ExcepcionDominio("TRANSICION_INVALIDA", "Solo una cita Programada, Confirmada o EnSala puede marcarse como inasistencia.");

        Estado = EstadoCita.Inasistencia;
        MotivoCancelacion = string.IsNullOrWhiteSpace(observacion)
            ? "Inasistencia registrada en consultorio"
            : observacion.Trim();
        Version++;
    }
}
