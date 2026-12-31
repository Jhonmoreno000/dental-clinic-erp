using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Notificaciones;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class ProcesarRespuestaWhatsAppPruebas
{
    [Fact]
    public async Task EjecutarAsync_Confirmar_DebeConfirmarCitaYNotificacion()
    {
        var cita = CrearCitaProgramada();
        var notificacion = CrearNotificacionEnviada(cita.Id, cita.PacienteId);
        var alertas = new AlertaMemoria();
        var manejador = CrearManejador(cita, notificacion, alertas);

        var resultado = await manejador.EjecutarAsync(
            new RespuestaWhatsAppComando(cita.Id, "573001112233", "CONFIRMAR"));

        Assert.Equal(AccionRespuestaWhatsApp.Confirmar, resultado.Accion);
        Assert.Equal(EstadoCita.Confirmada, cita.Estado);
        Assert.Equal(EstadoNotificacion.ConfirmadaPorPaciente, notificacion.Estado);
        Assert.Empty(alertas.Elementos);
    }

    [Fact]
    public async Task EjecutarAsync_Posponer_DebeCrearAlertaReprogramacion()
    {
        var cita = CrearCitaProgramada();
        var notificacion = CrearNotificacionEnviada(cita.Id, cita.PacienteId);
        var alertas = new AlertaMemoria();
        var manejador = CrearManejador(cita, notificacion, alertas);

        var resultado = await manejador.EjecutarAsync(
            new RespuestaWhatsAppComando(cita.Id, "573001112233", "POSPONER"));

        Assert.Equal(AccionRespuestaWhatsApp.Posponer, resultado.Accion);
        Assert.Equal(EstadoNotificacion.PosponerSolicitado, notificacion.Estado);
        Assert.Single(alertas.Elementos);
        Assert.Equal(TipoAlertaOperativa.SolicitudReprogramacion, alertas.Elementos[0].TipoAlerta);
    }

    [Fact]
    public async Task EjecutarAsync_Rechazar_DebeCancelarCitaYCrearAlerta()
    {
        var cita = CrearCitaProgramada();
        var notificacion = CrearNotificacionEnviada(cita.Id, cita.PacienteId);
        var alertas = new AlertaMemoria();
        var manejador = CrearManejador(cita, notificacion, alertas);

        var resultado = await manejador.EjecutarAsync(
            new RespuestaWhatsAppComando(cita.Id, "573001112233", "RECHAZAR"));

        Assert.Equal(AccionRespuestaWhatsApp.Rechazar, resultado.Accion);
        Assert.Equal(EstadoCita.Cancelada, cita.Estado);
        Assert.Equal(EstadoNotificacion.RechazadaPorPaciente, notificacion.Estado);
        Assert.Single(alertas.Elementos);
        Assert.Equal(TipoAlertaOperativa.CitaRechazadaPorPaciente, alertas.Elementos[0].TipoAlerta);
    }

    private static Cita CrearCitaProgramada()
    {
        var inicio = DateTimeOffset.UtcNow.AddDays(1);
        return Cita.Programar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), inicio, inicio.AddMinutes(30));
    }

    private static NotificacionCita CrearNotificacionEnviada(Guid citaId, Guid pacienteId)
    {
        var n = NotificacionCita.Programar(
            Guid.NewGuid(),
            citaId,
            pacienteId,
            TipoAutomatizacion.Recordatorio24h,
            CanalNotificacion.WhatsApp,
            [1, 2],
            "Recordatorio",
            DateTimeOffset.UtcNow);
        n.MarcarEnviada("wamid.test");
        return n;
    }

    private static ProcesarRespuestaWhatsAppManejador CrearManejador(
        Cita cita,
        NotificacionCita notificacion,
        AlertaMemoria alertas)
        => new(
            new CitaMemoria(cita),
            new NotificacionMemoria(notificacion),
            alertas,
            new WhatsAppFalso(),
            new AuditoriaFalsa(),
            new UnidadTrabajoFalsa());

    private sealed class CitaMemoria(Cita cita) : IRepositorioCitas
    {
        public Task<Cita?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult(id == cita.Id ? cita : null);
        public Task<IReadOnlyList<Cita>> ListarRecientesAsync(int limite = 50, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Cita>>([cita]);
        public Task<bool> ExisteTraslapeAsync(Guid o, Guid op, DateTimeOffset i, DateTimeOffset f, CancellationToken ct = default)
            => Task.FromResult(false);
        public Task<bool> ExisteTraslapeExcluyendoAsync(Guid e, Guid o, Guid op, DateTimeOffset i, DateTimeOffset f, CancellationToken ct = default)
            => Task.FromResult(false);
        public Task<int> ContarActivasFuturasPorPacienteAsync(Guid pacienteId, DateTimeOffset ahora, CancellationToken ct = default)
            => Task.FromResult(0);
        public Task<int> ContarInasistenciasRecientesAsync(Guid pacienteId, DateTimeOffset desde, CancellationToken ct = default)
            => Task.FromResult(0);
        public Task<IReadOnlyList<Cita>> ListarSinConfirmarVencidasAsync(DateTimeOffset ahora, TimeSpan margenAntesCita, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Cita>>([]);
        public Task AgregarAsync(Cita c, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class NotificacionMemoria(NotificacionCita notificacion) : IRepositorioNotificaciones
    {
        public Task<IReadOnlyList<NotificacionCita>> ObtenerPendientesVencidasAsync(DateTimeOffset f, int l, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<NotificacionCita>>([]);
        public Task<NotificacionCita?> ObtenerUltimaPorCitaAsync(Guid citaId, CancellationToken ct = default)
            => Task.FromResult(citaId == notificacion.CitaId ? notificacion : null);
        public Task AgregarAsync(NotificacionCita n, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class AlertaMemoria : IRepositorioAlertas
    {
        public List<AlertaOperativa> Elementos { get; } = [];
        public Task AgregarAsync(AlertaOperativa alerta, CancellationToken ct = default)
        {
            Elementos.Add(alerta);
            return Task.CompletedTask;
        }
    }

    private sealed class WhatsAppFalso : IServicioWhatsApp
    {
        public Task<ResultadoEnvioWhatsApp> EnviarMensajeAsync(string t, string m, CancellationToken ct = default)
            => Task.FromResult(new ResultadoEnvioWhatsApp(true, "wamid.reply", null));
    }

    private sealed class AuditoriaFalsa : IServicioAuditoria
    {
        public Task RegistrarAsync(string a, string t, string r, string? d = null, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private sealed class UnidadTrabajoFalsa : IUnidadDeTrabajo
    {
        public Task<int> GuardarCambiosAsync(CancellationToken ct = default) => Task.FromResult(1);
    }
}
