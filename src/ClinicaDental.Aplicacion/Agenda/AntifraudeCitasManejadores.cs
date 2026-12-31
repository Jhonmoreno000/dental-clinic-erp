using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Dominio.Seguridad;

namespace ClinicaDental.Aplicacion.Agenda;

public static partial class PoliticaAntifraudeCitas
{
    public const int MaxCitasActivasPorPaciente = 2;
    public const int MaxInasistenciasUltimos90Dias = 2;
    public const int CooldownSegundosOtp = 60;
    public const int MinutosValidezOtp = 10;
    public const int MinutosAnticipacionMinima = 30;
    public const int DiasAnticipacionMaxima = 90;

    [GeneratedRegex(@"^[A-Za-z0-9\-]{6,20}$")]
    public static partial Regex RegexDocumento();

    public static string LimpiarDigitosTelefono(string? telefono)
        => string.IsNullOrWhiteSpace(telefono) ? string.Empty : new string(telefono.Where(char.IsDigit).ToArray());

    public static DateTimeOffset CalcularPlazoConfirmacion(DateTimeOffset fechaInicio, DateTimeOffset ahora)
    {
        var ideal = fechaInicio.AddHours(-12);
        var minimo = ahora.AddHours(2);
        var candidato = ideal > minimo ? ideal : minimo;
        return candidato < fechaInicio ? candidato : fechaInicio;
    }
}

public sealed record SolicitarVerificacionCitaComando(
    Guid UsuarioId,
    string NombreUsuario,
    string CorreoUsuario,
    Guid? PacienteIdExistente,
    string DocumentoIdentidad,
    string TelefonoWhatsapp,
    Guid OdontologoId,
    Guid OperatorioId,
    DateTimeOffset FechaInicio,
    DateTimeOffset FechaFin,
    string Procedimiento,
    RespuestaDesafioHumano Desafio,
    string? IpOrigen = null);

public sealed record VerificacionCitaSolicitadaResultado(
    Guid VerificacionId,
    DateTimeOffset ExpiraEnUtc,
    string Mensaje,
    string? CodigoVistaPreviaLocal = null);

public sealed record ConfirmarYReservarCitaPacienteComando(
    Guid UsuarioId,
    Guid VerificacionId,
    string CodigoOtp,
    bool AceptaCompromisoAsistencia,
    Guid PacienteId,
    string NombrePaciente,
    string CorreoPaciente,
    string? TelefonoPaciente,
    byte[]? TelefonoDestinoCifrado,
    Guid OdontologoId,
    Guid OperatorioId,
    DateTimeOffset FechaInicio,
    DateTimeOffset FechaFin,
    string Procedimiento,
    decimal ValorConsulta,
    string? NombreOdontologo = null,
    string? CorreoOdontologo = null,
    string? EspecialidadOdontologo = null,
    string? NombreOperatorio = null);

public sealed class SolicitarVerificacionCitaManejador
{
    private readonly IServicioVerificacionHumana _verificacionHumana;
    private readonly IRepositorioCitas _citas;
    private readonly IRepositorioVerificacionesCita _verificaciones;
    private readonly IServicioCifrado _cifrado;
    private readonly IServicioCorreoElectronico _correo;
    private readonly IRepositorioCorreos _registroCorreos;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public SolicitarVerificacionCitaManejador(
        IServicioVerificacionHumana verificacionHumana,
        IRepositorioCitas citas,
        IRepositorioVerificacionesCita verificaciones,
        IServicioCifrado cifrado,
        IServicioCorreoElectronico correo,
        IRepositorioCorreos registroCorreos,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _verificacionHumana = verificacionHumana;
        _citas = citas;
        _verificaciones = verificaciones;
        _cifrado = cifrado;
        _correo = correo;
        _registroCorreos = registroCorreos;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<VerificacionCitaSolicitadaResultado> EjecutarAsync(
        SolicitarVerificacionCitaComando comando,
        CancellationToken cancellationToken = default)
    {
        await _verificacionHumana.ValidarAsync(comando.Desafio, "cita", comando.IpOrigen, cancellationToken);

        var documento = comando.DocumentoIdentidad.Trim();
        if (!PoliticaAntifraudeCitas.RegexDocumento().IsMatch(documento))
            throw new ExcepcionDominio("DOCUMENTO_INVALIDO", "El documento de identidad debe tener entre 6 y 20 caracteres alfanumericos.");

        var digitosTel = PoliticaAntifraudeCitas.LimpiarDigitosTelefono(comando.TelefonoWhatsapp);
        if (digitosTel.Length is < 10 or > 15)
            throw new ExcepcionDominio("TELEFONO_INVALIDO", "Ingresa un numero de WhatsApp valido (10 a 15 digitos con indicativo).");

        var ahora = DateTimeOffset.UtcNow;
        if (comando.FechaFin <= comando.FechaInicio)
            throw new ExcepcionDominio("RANGO_HORARIO_INVALIDO", "La fecha de fin debe ser posterior a la fecha de inicio.");

        if (comando.FechaInicio < ahora.AddMinutes(PoliticaAntifraudeCitas.MinutosAnticipacionMinima))
            throw new ExcepcionDominio("FECHA_INVALIDA", "Debes agendar con al menos 30 minutos de anticipacion.");

        if (comando.FechaInicio > ahora.AddDays(PoliticaAntifraudeCitas.DiasAnticipacionMaxima))
            throw new ExcepcionDominio("FECHA_INVALIDA", "Solo se pueden programar citas con hasta 90 dias de anticipacion.");

        if (await _citas.ExisteTraslapeAsync(
            comando.OdontologoId,
            comando.OperatorioId,
            comando.FechaInicio,
            comando.FechaFin,
            cancellationToken))
        {
            throw new ExcepcionDominio("HORARIO_OCUPADO", "Existe un traslape de horario para el odontologo o el operatorio seleccionado.");
        }

        if (comando.PacienteIdExistente.HasValue)
        {
            await ValidarPoliticasPacienteAsync(_citas, comando.PacienteIdExistente.Value, ahora, cancellationToken);
        }

        var ultima = await _verificaciones.ObtenerUltimaPorUsuarioAsync(comando.UsuarioId, cancellationToken);
        if (ultima is not null && (ahora - ultima.CreadoEn).TotalSeconds < PoliticaAntifraudeCitas.CooldownSegundosOtp)
        {
            throw new ExcepcionDominio("COOLDOWN_OTP", "Espera al menos 60 segundos antes de solicitar un nuevo codigo de verificacion.");
        }

        var codigoPlano = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var codigoHash = _cifrado.CalcularHashSha256(codigoPlano);

        var verificacion = VerificacionCita.Crear(
            Guid.NewGuid(),
            comando.UsuarioId,
            comando.CorreoUsuario,
            comando.TelefonoWhatsapp,
            codigoHash,
            ahora,
            PoliticaAntifraudeCitas.MinutosValidezOtp,
            comando.IpOrigen);

        await _verificaciones.AgregarAsync(verificacion, cancellationToken);

        var solicitudCorreo = PlantillasCorreoCita.ConstruirCorreoVerificacionCita(
            comando.CorreoUsuario,
            comando.NombreUsuario,
            codigoPlano,
            PoliticaAntifraudeCitas.MinutosValidezOtp,
            comando.Procedimiento,
            comando.FechaInicio);

        var envio = await _correo.EnviarAsync(solicitudCorreo, cancellationToken);
        var estado = !envio.Exitoso
            ? EstadoEnvioCorreo.Fallido
            : envio.FueSimulado ? EstadoEnvioCorreo.Simulado : EstadoEnvioCorreo.Enviado;

        await _registroCorreos.AgregarAsync(
            RegistroCorreo.Registrar(
                Guid.NewGuid(),
                null,
                TipoDestinatarioCorreo.Usuario,
                comando.CorreoUsuario,
                solicitudCorreo.Asunto,
                estado,
                envio.IdMensaje,
                envio.Error),
            cancellationToken);

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        await _auditoria.RegistrarAsync("OTP_REQUEST", "VerificacionCita", verificacion.Id.ToString(), cancellationToken: cancellationToken);

        return new VerificacionCitaSolicitadaResultado(
            verificacion.Id,
            verificacion.ExpiraEn,
            "Enviamos un codigo de verificacion de 6 digitos a tu correo registrado.",
            envio.FueSimulado ? codigoPlano : null);
    }

    internal static async Task ValidarPoliticasPacienteAsync(
        IRepositorioCitas citas,
        Guid pacienteId,
        DateTimeOffset ahora,
        CancellationToken cancellationToken)
    {
        var inasistencias = await citas.ContarInasistenciasRecientesAsync(pacienteId, ahora.AddDays(-90), cancellationToken);
        if (inasistencias >= PoliticaAntifraudeCitas.MaxInasistenciasUltimos90Dias)
        {
            throw new ExcepcionDominio(
                "BLOQUEADO_POR_INASISTENCIAS",
                "Tu cuenta presenta 2 o mas inasistencias recientes. Comunicate con recepcion en Medellin para reactivar tu agenda.");
        }

        var activas = await citas.ContarActivasFuturasPorPacienteAsync(pacienteId, ahora, cancellationToken);
        if (activas >= PoliticaAntifraudeCitas.MaxCitasActivasPorPaciente)
        {
            throw new ExcepcionDominio(
                "LIMITE_CITAS_ACTIVAS",
                "Ya tienes 2 citas activas programadas. Confirma, completa o cancela una cita antes de agendar otra.");
        }
    }
}

public sealed class ConfirmarYReservarCitaPacienteManejador
{
    private readonly IRepositorioVerificacionesCita _verificaciones;
    private readonly IRepositorioCitas _citas;
    private readonly IServicioCifrado _cifrado;
    private readonly ProgramarCitaManejador _programarCita;
    private readonly ProgramarRecordatoriosCitaManejador _recordatorios;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public ConfirmarYReservarCitaPacienteManejador(
        IRepositorioVerificacionesCita verificaciones,
        IRepositorioCitas citas,
        IServicioCifrado cifrado,
        ProgramarCitaManejador programarCita,
        ProgramarRecordatoriosCitaManejador recordatorios,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _verificaciones = verificaciones;
        _citas = citas;
        _cifrado = cifrado;
        _programarCita = programarCita;
        _recordatorios = recordatorios;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<CitaProgramadaResultado> EjecutarAsync(
        ConfirmarYReservarCitaPacienteComando comando,
        CancellationToken cancellationToken = default)
    {
        if (!comando.AceptaCompromisoAsistencia)
        {
            throw new ExcepcionDominio(
                "COMPROMISO_REQUERIDO",
                "Debes aceptar el compromiso de asistencia y cancelacion oportuna para reservar tu cita.");
        }

        var ahora = DateTimeOffset.UtcNow;
        var verificacion = await _verificaciones.ObtenerPorIdAsync(comando.VerificacionId, cancellationToken)
            ?? throw new ExcepcionDominio("OTP_INVALIDO", "No se encontro una solicitud de verificacion vigente.");

        if (verificacion.UsuarioId != comando.UsuarioId)
            throw new ExcepcionDominio("ACCESO_DENEGADO", "El codigo de verificacion no pertenece a tu sesion.");

        if (verificacion.EstaBloqueada)
            throw new ExcepcionDominio("OTP_BLOQUEADO", "Demasiados intentos fallidos. Solicita un nuevo codigo de verificacion.");

        var hashIngresado = _cifrado.CalcularHashSha256((comando.CodigoOtp ?? string.Empty).Trim());
        if (!verificacion.EsValida(hashIngresado, ahora))
        {
            verificacion.RegistrarIntentoFallido();
            await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
            throw new ExcepcionDominio("OTP_INVALIDO", "El codigo de verificacion no es valido o ha expirado.");
        }

        await SolicitarVerificacionCitaManejador.ValidarPoliticasPacienteAsync(_citas, comando.PacienteId, ahora, cancellationToken);

        verificacion.MarcarUsada();
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        var confirmarAntesDe = PoliticaAntifraudeCitas.CalcularPlazoConfirmacion(comando.FechaInicio, ahora);
        var resultado = await _programarCita.EjecutarAsync(
            new ProgramarCitaComando(
                comando.PacienteId,
                comando.OdontologoId,
                comando.OperatorioId,
                comando.FechaInicio,
                comando.FechaFin,
                comando.Procedimiento,
                comando.ValorConsulta,
                comando.NombrePaciente,
                comando.CorreoPaciente,
                comando.TelefonoPaciente,
                comando.NombreOdontologo,
                comando.CorreoOdontologo,
                comando.EspecialidadOdontologo,
                comando.NombreOperatorio,
                VerificadaHumano: true,
                CanalVerificacion: "OTP_EMAIL",
                ConfirmarAntesDe: confirmarAntesDe,
                CompromisoAsistenciaAceptado: true),
            cancellationToken);

        if (comando.TelefonoDestinoCifrado is { Length: > 0 })
        {
            await _recordatorios.EjecutarAsync(
                new ProgramarRecordatoriosCitaComando(
                    resultado.Id,
                    comando.PacienteId,
                    comando.NombrePaciente,
                    comando.TelefonoDestinoCifrado,
                    comando.FechaInicio,
                    comando.NombreOdontologo ?? "Especialista Asignado",
                    comando.NombreOperatorio ?? "Operatorio Asignado"),
                cancellationToken);
        }

        return resultado;
    }
}

public sealed class LiberarCitasNoConfirmadasManejador
{
    private readonly IRepositorioCitas _citas;
    private readonly IRepositorioAlertas _alertas;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public LiberarCitasNoConfirmadasManejador(
        IRepositorioCitas citas,
        IRepositorioAlertas alertas,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _citas = citas;
        _alertas = alertas;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<int> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var ahora = DateTimeOffset.UtcNow;
        var vencidas = await _citas.ListarSinConfirmarVencidasAsync(ahora, TimeSpan.FromHours(4), cancellationToken);
        if (vencidas.Count == 0)
            return 0;

        foreach (var cita in vencidas)
        {
            cita.Cancelar("Liberada automaticamente por falta de confirmacion previa de asistencia.");
            await _alertas.AgregarAsync(
                AlertaOperativa.Crear(
                    Guid.NewGuid(),
                    TipoAlertaOperativa.CitaRechazadaPorPaciente,
                    SeveridadAlerta.Media,
                    "Cita",
                    cita.Id,
                    "Cupo liberado sin confirmacion",
                    $"La cita de {cita.NombrePaciente ?? "paciente"} ({cita.FechaInicio:dd/MM HH:mm}) se libero automaticamente al vencer el plazo de confirmacion."),
                cancellationToken);
            await _auditoria.RegistrarAsync("AUTO_RELEASE", "Cita", cita.Id.ToString(), cancellationToken: cancellationToken);
        }

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        return vencidas.Count;
    }
}
