using System.Security.Cryptography;
using System.Text;
using ClinicaDental.Aplicacion.Agenda;
using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Dominio.Seguridad;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class SeguridadAntifraudeCitasPruebas
{
    [Fact]
    public void VerificacionCita_ValidaCodigoExpiraBloqueaYMarcaUsada()
    {
        var cifrado = new CifradoShaPrueba();
        var ahora = DateTimeOffset.UtcNow;
        var hashValido = cifrado.CalcularHashSha256("123456");
        var hashMalo = cifrado.CalcularHashSha256("654321");

        var ver = VerificacionCita.Crear(Guid.NewGuid(), Guid.NewGuid(), "pac@correo.co", "+573001112233", hashValido, ahora, 10);

        Assert.True(ver.EsValida(hashValido, ahora.AddMinutes(1)));
        Assert.False(ver.EsValida(hashMalo, ahora.AddMinutes(1)));
        Assert.False(ver.EsValida(hashValido, ahora.AddMinutes(11)));

        for (var i = 0; i < 5; i++)
            ver.RegistrarIntentoFallido();

        Assert.True(ver.EstaBloqueada);
        Assert.False(ver.EsValida(hashValido, ahora.AddMinutes(1)));

        var ver2 = VerificacionCita.Crear(Guid.NewGuid(), Guid.NewGuid(), "pac@correo.co", null, hashValido, ahora, 10);
        ver2.MarcarUsada();
        Assert.False(ver2.EsValida(hashValido, ahora.AddMinutes(1)));
    }

    [Fact]
    public void Cita_RegistrarInasistencia_CambiaEstadoYBloqueaCompletada()
    {
        var inicio = DateTimeOffset.UtcNow.AddHours(-2);
        var cita = Cita.Programar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), inicio, inicio.AddMinutes(45));
        cita.RegistrarInasistencia("No asistio");

        Assert.Equal(EstadoCita.Inasistencia, cita.Estado);
        Assert.Equal("No asistio", cita.MotivoCancelacion);

        var citaCompletada = Cita.Programar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), inicio, inicio.AddMinutes(45));
        citaCompletada.RegistrarIngresoSala();
        citaCompletada.IniciarAtencion();
        citaCompletada.Completar();

        Assert.Throws<ExcepcionDominio>(() => citaCompletada.RegistrarInasistencia());
    }

    [Fact]
    public async Task SolicitarVerificacionCita_RechazaPorLimiteYPorInasistenciasYCooldown()
    {
        var citas = new RepositorioCitasMemoria();
        var verificaciones = new RepositorioVerificacionesMemoria();
        var correo = new CorreoEspia();
        var cifrado = new CifradoShaPrueba();
        var pacienteId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();

        var manejador = new SolicitarVerificacionCitaManejador(
            new VerificacionHumanaSiempreOk(),
            citas,
            verificaciones,
            cifrado,
            correo,
            new CorreosMemoria(),
            new AuditoriaFalsa(),
            new UnidadTrabajoFalsa());

        var inicio = DateTimeOffset.UtcNow.AddDays(3);

        // 2 citas activas futuras bloquean una tercera
        citas.Citas.Add(Cita.Programar(Guid.NewGuid(), pacienteId, Guid.NewGuid(), Guid.NewGuid(), inicio.AddDays(1), inicio.AddDays(1).AddMinutes(45)));
        citas.Citas.Add(Cita.Programar(Guid.NewGuid(), pacienteId, Guid.NewGuid(), Guid.NewGuid(), inicio.AddDays(2), inicio.AddDays(2).AddMinutes(45)));

        var exLimite = await Assert.ThrowsAsync<ExcepcionDominio>(() =>
            manejador.EjecutarAsync(CrearSolicitud(usuarioId, pacienteId, inicio)));
        Assert.Equal("LIMITE_CITAS_ACTIVAS", exLimite.Codigo);

        // 2 inasistencias recientes bloquean nuevas solicitudes
        citas.Citas.Clear();
        for (var i = 0; i < 2; i++)
        {
            var c = Cita.Programar(Guid.NewGuid(), pacienteId, Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(-5 - i), DateTimeOffset.UtcNow.AddDays(-5 - i).AddMinutes(30));
            c.RegistrarInasistencia("No se presento");
            citas.Citas.Add(c);
        }

        var exBloqueo = await Assert.ThrowsAsync<ExcepcionDominio>(() =>
            manejador.EjecutarAsync(CrearSolicitud(usuarioId, pacienteId, inicio)));
        Assert.Equal("BLOQUEADO_POR_INASISTENCIAS", exBloqueo.Codigo);

        // Paciente limpio recibe OTP de 6 digitos y segundo intento inmediato cae en cooldown
        citas.Citas.Clear();
        var resp = await manejador.EjecutarAsync(CrearSolicitud(usuarioId, pacienteId, inicio));
        Assert.NotNull(resp.CodigoVistaPreviaLocal);
        Assert.Equal(6, resp.CodigoVistaPreviaLocal!.Length);
        Assert.Single(correo.Enviados);

        var exCooldown = await Assert.ThrowsAsync<ExcepcionDominio>(() =>
            manejador.EjecutarAsync(CrearSolicitud(usuarioId, pacienteId, inicio.AddHours(2))));
        Assert.Equal("COOLDOWN_OTP", exCooldown.Codigo);
    }

    [Fact]
    public async Task ConfirmarYReservarCitaPaciente_ExigeCompromisoYValidaOtpYMarcaVerificada()
    {
        var citas = new RepositorioCitasMemoria();
        var verificaciones = new RepositorioVerificacionesMemoria();
        var cifrado = new CifradoShaPrueba();
        var usuarioId = Guid.NewGuid();
        var pacienteId = Guid.NewGuid();
        var codigoOtp = "482910";
        var verificacion = VerificacionCita.Crear(
            Guid.NewGuid(),
            usuarioId,
            "paciente@correo.co",
            "+573001234567",
            cifrado.CalcularHashSha256(codigoOtp),
            DateTimeOffset.UtcNow,
            10);
        await verificaciones.AgregarAsync(verificacion);

        var programar = new ProgramarCitaManejador(
            citas,
            new OdontologosMemoria(),
            new CorreoEspia(),
            new CorreosMemoria(),
            new AuditoriaFalsa(),
            new UnidadTrabajoFalsa());

        var manejador = new ConfirmarYReservarCitaPacienteManejador(
            verificaciones,
            citas,
            cifrado,
            programar,
            new ProgramarRecordatoriosCitaManejador(new NotificacionesMemoria(), new UnidadTrabajoFalsa()),
            new UnidadTrabajoFalsa());

        var inicio = DateTimeOffset.UtcNow.AddDays(2);

        var exCompromiso = await Assert.ThrowsAsync<ExcepcionDominio>(() =>
            manejador.EjecutarAsync(new ConfirmarYReservarCitaPacienteComando(
                usuarioId, verificacion.Id, codigoOtp, false, pacienteId, "Juan Perez", "paciente@correo.co", "+573001234567", null,
                Guid.NewGuid(), Guid.NewGuid(), inicio, inicio.AddMinutes(45), "Valoracion", 90000m)));
        Assert.Equal("COMPROMISO_REQUERIDO", exCompromiso.Codigo);

        var exOtp = await Assert.ThrowsAsync<ExcepcionDominio>(() =>
            manejador.EjecutarAsync(new ConfirmarYReservarCitaPacienteComando(
                usuarioId, verificacion.Id, "000000", true, pacienteId, "Juan Perez", "paciente@correo.co", "+573001234567", null,
                Guid.NewGuid(), Guid.NewGuid(), inicio, inicio.AddMinutes(45), "Valoracion", 90000m)));
        Assert.Equal("OTP_INVALIDO", exOtp.Codigo);
        Assert.Equal(1, verificacion.Intentos);

        var ok = await manejador.EjecutarAsync(new ConfirmarYReservarCitaPacienteComando(
            usuarioId, verificacion.Id, codigoOtp, true, pacienteId, "Juan Perez", "paciente@correo.co", "+573001234567", [1, 2, 3],
            Guid.NewGuid(), Guid.NewGuid(), inicio, inicio.AddMinutes(45), "Valoracion", 90000m));

        var guardada = citas.Citas.Single(c => c.Id == ok.Id);
        Assert.True(guardada.VerificadaHumano);
        Assert.Equal("OTP_EMAIL", guardada.CanalVerificacion);
        Assert.True(guardada.CompromisoAsistenciaAceptado);
        Assert.NotNull(guardada.ConfirmarAntesDe);
        Assert.True(verificacion.Usado);
    }

    [Fact]
    public async Task LiberarCitasNoConfirmadas_CancelaVencidasYGeneraAlerta()
    {
        var citas = new RepositorioCitasMemoria();
        var alertas = new AlertasMemoria();
        var vencida = Cita.Programar(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddHours(2),
            DateTimeOffset.UtcNow.AddHours(3),
            verificadaHumano: true,
            canalVerificacion: "OTP_EMAIL",
            confirmarAntesDe: DateTimeOffset.UtcNow.AddMinutes(-30),
            compromisoAsistenciaAceptado: true);
        citas.Citas.Add(vencida);

        var liberador = new LiberarCitasNoConfirmadasManejador(
            citas, alertas, new AuditoriaFalsa(), new UnidadTrabajoFalsa());

        var cantidad = await liberador.EjecutarAsync();

        Assert.Equal(1, cantidad);
        Assert.Equal(EstadoCita.Cancelada, vencida.Estado);
        Assert.Single(alertas.Items);
    }

    private static SolicitarVerificacionCitaComando CrearSolicitud(Guid usuarioId, Guid pacienteId, DateTimeOffset inicio)
        => new(
            usuarioId,
            "Juan Perez",
            "paciente@correo.co",
            pacienteId,
            "1020304050",
            "+57 300 456 7890",
            Guid.NewGuid(),
            Guid.NewGuid(),
            inicio,
            inicio.AddMinutes(45),
            "Valoracion Odontologica",
            new RespuestaDesafioHumano("ok", DateTimeOffset.UtcNow.ToUnixTimeSeconds(), "firma", "7"));

    private sealed class VerificacionHumanaSiempreOk : IServicioVerificacionHumana
    {
        public DesafioHumanoEmitido GenerarDesafio(string proposito) => new("d", "2+2", 0, "f", false, null);
        public Task ValidarAsync(RespuestaDesafioHumano respuesta, string proposito, string? ipRemota, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private sealed class RepositorioCitasMemoria : IRepositorioCitas
    {
        public List<Cita> Citas { get; } = [];
        public Task<Cita?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Citas.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Cita>> ListarRecientesAsync(int limite = 50, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Cita>>(Citas.Take(limite).ToList());
        public Task<bool> ExisteTraslapeAsync(Guid o, Guid op, DateTimeOffset i, DateTimeOffset f, CancellationToken ct = default) => Task.FromResult(false);
        public Task<bool> ExisteTraslapeExcluyendoAsync(Guid e, Guid o, Guid op, DateTimeOffset i, DateTimeOffset f, CancellationToken ct = default) => Task.FromResult(false);
        public Task<int> ContarActivasFuturasPorPacienteAsync(Guid pacienteId, DateTimeOffset ahora, CancellationToken ct = default)
            => Task.FromResult(Citas.Count(c => c.PacienteId == pacienteId && c.Estado is EstadoCita.Programada or EstadoCita.Confirmada or EstadoCita.EnSala && c.FechaFin > ahora));
        public Task<int> ContarInasistenciasRecientesAsync(Guid pacienteId, DateTimeOffset desde, CancellationToken ct = default)
            => Task.FromResult(Citas.Count(c => c.PacienteId == pacienteId && c.Estado == EstadoCita.Inasistencia && c.FechaInicio >= desde));
        public Task<IReadOnlyList<Cita>> ListarSinConfirmarVencidasAsync(DateTimeOffset ahora, TimeSpan margenAntesCita, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Cita>>(Citas.Where(c => c.Estado == EstadoCita.Programada && c.ConfirmarAntesDe <= ahora && c.FechaInicio <= ahora.Add(margenAntesCita) && c.FechaInicio > ahora).ToList());
        public Task AgregarAsync(Cita cita, CancellationToken ct = default) { Citas.Add(cita); return Task.CompletedTask; }
    }

    private sealed class RepositorioVerificacionesMemoria : IRepositorioVerificacionesCita
    {
        private readonly List<VerificacionCita> _items = [];
        public Task<VerificacionCita?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_items.FirstOrDefault(v => v.Id == id));
        public Task<VerificacionCita?> ObtenerUltimaPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default) => Task.FromResult(_items.Where(v => v.UsuarioId == usuarioId).OrderByDescending(v => v.CreadoEn).FirstOrDefault());
        public Task AgregarAsync(VerificacionCita verificacion, CancellationToken ct = default) { _items.Add(verificacion); return Task.CompletedTask; }
    }

    private sealed class CifradoShaPrueba : IServicioCifrado
    {
        public string CalcularHashSha256(string valorPlano) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(valorPlano))).ToLowerInvariant();
        public byte[] Cifrar(string valorPlano) => Encoding.UTF8.GetBytes(valorPlano);
        public string Descifrar(byte[] valorCifrado) => Encoding.UTF8.GetString(valorCifrado);
    }

    private sealed class CorreoEspia : IServicioCorreoElectronico
    {
        public List<SolicitudCorreoElectronico> Enviados { get; } = [];
        public Task<ResultadoEnvioCorreo> EnviarAsync(SolicitudCorreoElectronico s, CancellationToken ct = default)
        {
            Enviados.Add(s);
            return Task.FromResult(new ResultadoEnvioCorreo(true, true, "sim.1", null));
        }
    }

    private sealed class CorreosMemoria : IRepositorioCorreos
    {
        public Task AgregarAsync(RegistroCorreo r, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<RegistroCorreo>> ListarRecientesAsync(int limite = 30, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<RegistroCorreo>>([]);
    }

    private sealed class OdontologosMemoria : IRepositorioOdontologos
    {
        public Task<InfoOdontologo?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult<InfoOdontologo?>(null);
        public Task<IReadOnlyList<InfoOdontologo>> ListarActivosAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<InfoOdontologo>>([]);
    }

    private sealed class NotificacionesMemoria : IRepositorioNotificaciones
    {
        public Task<IReadOnlyList<NotificacionCita>> ObtenerPendientesVencidasAsync(DateTimeOffset f, int l, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<NotificacionCita>>([]);
        public Task<NotificacionCita?> ObtenerUltimaPorCitaAsync(Guid c, CancellationToken ct = default) => Task.FromResult<NotificacionCita?>(null);
        public Task AgregarAsync(NotificacionCita n, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class AlertasMemoria : IRepositorioAlertas
    {
        public List<AlertaOperativa> Items { get; } = [];
        public Task AgregarAsync(AlertaOperativa a, CancellationToken ct = default) { Items.Add(a); return Task.CompletedTask; }
    }

    private sealed class AuditoriaFalsa : IServicioAuditoria
    {
        public Task RegistrarAsync(string a, string t, string r, string? d = null, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class UnidadTrabajoFalsa : IUnidadDeTrabajo
    {
        public Task<int> GuardarCambiosAsync(CancellationToken ct = default) => Task.FromResult(1);
    }
}
