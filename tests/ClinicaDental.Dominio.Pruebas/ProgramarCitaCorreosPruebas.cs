using ClinicaDental.Aplicacion.Agenda;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Notificaciones;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class ProgramarCitaCorreosPruebas
{
    [Fact]
    public async Task ProgramarCita_ConPacienteYOdontologo_DebeEnviarCorreoAlPacienteYAlOdontologo()
    {
        var citas = new RepositorioCitasMemoria();
        var odontologos = new RepositorioOdontologosMemoria();
        var servicioCorreo = new ServicioCorreoEspia();
        var registroCorreos = new RepositorioCorreosMemoria();

        var odontologoId = Guid.NewGuid();
        odontologos.Registrar(new InfoOdontologo(
            odontologoId,
            "Dra. Carolina Valencia",
            "dra.valencia@consultorioodontologia.co",
            "Rehabilitacion Oral",
            "RM-COL-48210"));

        var manejador = new ProgramarCitaManejador(
            citas,
            odontologos,
            servicioCorreo,
            registroCorreos,
            new AuditoriaFalsa(),
            new UnidadDeTrabajoFalsa());

        var inicio = DateTimeOffset.UtcNow.AddDays(2);
        var resultado = await manejador.EjecutarAsync(new ProgramarCitaComando(
            Guid.NewGuid(),
            odontologoId,
            Guid.NewGuid(),
            inicio,
            inicio.AddMinutes(45),
            Procedimiento: "Micro-Diseno Estetico",
            ValorConsulta: 1250000m,
            NombrePaciente: "Sofia Ramirez",
            CorreoPaciente: "sofia.ramirez@correo.co",
            TelefonoPaciente: "+57 315 802 4412",
            NombreOperatorio: "Operatorio 2 - Rehabilitacion"));

        Assert.Equal(EstadoCita.Programada, resultado.Estado);
        Assert.NotNull(resultado.CorreoPaciente);
        Assert.NotNull(resultado.CorreoOdontologo);
        Assert.True(resultado.CorreoPaciente!.Enviado);
        Assert.True(resultado.CorreoOdontologo!.Enviado);

        Assert.Equal(2, servicioCorreo.Enviados.Count);

        var correoPaciente = servicioCorreo.Enviados.Single(c => c.CorreoDestino == "sofia.ramirez@correo.co");
        Assert.Contains("Confirmacion de cita agendada", correoPaciente.Asunto);
        Assert.Contains("agendada satisfactoriamente", correoPaciente.CuerpoHtml);
        Assert.Contains("Micro-Diseno Estetico", correoPaciente.CuerpoHtml);
        Assert.Contains("Dra. Carolina Valencia", correoPaciente.CuerpoHtml);

        var correoOdontologo = servicioCorreo.Enviados.Single(c => c.CorreoDestino == "dra.valencia@consultorioodontologia.co");
        Assert.Contains("Nueva cita asignada", correoOdontologo.Asunto);
        Assert.Contains("Sofia Ramirez", correoOdontologo.CuerpoHtml);
        Assert.Contains("sofia.ramirez@correo.co", correoOdontologo.CuerpoHtml);
        Assert.Contains("Micro-Diseno Estetico", correoOdontologo.CuerpoHtml);

        Assert.Equal(2, registroCorreos.Registros.Count);
        Assert.Contains(registroCorreos.Registros, r => r.TipoDestinatario == TipoDestinatarioCorreo.Paciente);
        Assert.Contains(registroCorreos.Registros, r => r.TipoDestinatario == TipoDestinatarioCorreo.Odontologo);
    }

    [Fact]
    public async Task ProgramarCita_ConTraslape_NoDebeEnviarCorreos()
    {
        var citas = new RepositorioCitasMemoria { SimularTraslape = true };
        var servicioCorreo = new ServicioCorreoEspia();

        var manejador = new ProgramarCitaManejador(
            citas,
            new RepositorioOdontologosMemoria(),
            servicioCorreo,
            new RepositorioCorreosMemoria(),
            new AuditoriaFalsa(),
            new UnidadDeTrabajoFalsa());

        var inicio = DateTimeOffset.UtcNow.AddDays(1);
        var ex = await Assert.ThrowsAsync<ExcepcionDominio>(() =>
            manejador.EjecutarAsync(new ProgramarCitaComando(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                inicio,
                inicio.AddMinutes(30),
                CorreoPaciente: "paciente@correo.co",
                CorreoOdontologo: "odontologo@correo.co")));

        Assert.Equal("HORARIO_OCUPADO", ex.Codigo);
        Assert.Empty(servicioCorreo.Enviados);
    }

    private sealed class RepositorioCitasMemoria : IRepositorioCitas
    {
        public bool SimularTraslape { get; set; }
        private readonly List<Cita> _lista = [];

        public Task<Cita?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_lista.FirstOrDefault(c => c.Id == id));

        public Task<IReadOnlyList<Cita>> ListarRecientesAsync(int limite = 50, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Cita>>(_lista.Take(limite).ToList());

        public Task<bool> ExisteTraslapeAsync(Guid odontologoId, Guid operatorioId, DateTimeOffset inicio, DateTimeOffset fin, CancellationToken cancellationToken = default)
            => Task.FromResult(SimularTraslape);

        public Task<bool> ExisteTraslapeExcluyendoAsync(Guid citaIdExcluir, Guid odontologoId, Guid operatorioId, DateTimeOffset inicio, DateTimeOffset fin, CancellationToken cancellationToken = default)
            => Task.FromResult(SimularTraslape);

        public Task<int> ContarActivasFuturasPorPacienteAsync(Guid pacienteId, DateTimeOffset ahora, CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<int> ContarInasistenciasRecientesAsync(Guid pacienteId, DateTimeOffset desde, CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<IReadOnlyList<Cita>> ListarSinConfirmarVencidasAsync(DateTimeOffset ahora, TimeSpan margenAntesCita, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Cita>>([]);

        public Task AgregarAsync(Cita cita, CancellationToken cancellationToken = default)
        {
            _lista.Add(cita);
            return Task.CompletedTask;
        }
    }

    private sealed class RepositorioOdontologosMemoria : IRepositorioOdontologos
    {
        private readonly Dictionary<Guid, InfoOdontologo> _items = new();
        public void Registrar(InfoOdontologo info) => _items[info.Id] = info;

        public Task<InfoOdontologo?> ObtenerPorIdAsync(Guid odontologoId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.TryGetValue(odontologoId, out var info) ? info : null);

        public Task<IReadOnlyList<InfoOdontologo>> ListarActivosAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<InfoOdontologo>>(_items.Values.ToList());
    }

    private sealed class RepositorioCorreosMemoria : IRepositorioCorreos
    {
        public List<RegistroCorreo> Registros { get; } = [];
        public Task AgregarAsync(RegistroCorreo registro, CancellationToken cancellationToken = default)
        {
            Registros.Add(registro);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<RegistroCorreo>> ListarRecientesAsync(int limite = 30, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RegistroCorreo>>(Registros.Take(limite).ToList());
    }

    private sealed class ServicioCorreoEspia : IServicioCorreoElectronico
    {
        public List<SolicitudCorreoElectronico> Enviados { get; } = [];
        public Task<ResultadoEnvioCorreo> EnviarAsync(SolicitudCorreoElectronico solicitud, CancellationToken cancellationToken = default)
        {
            Enviados.Add(solicitud);
            return Task.FromResult(new ResultadoEnvioCorreo(true, false, $"mail.{Enviados.Count}", null));
        }
    }

    private sealed class AuditoriaFalsa : IServicioAuditoria
    {
        public Task RegistrarAsync(string accion, string tipoRecurso, string recursoId, string? detalleJson = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class UnidadDeTrabajoFalsa : IUnidadDeTrabajo
    {
        public Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }
}
