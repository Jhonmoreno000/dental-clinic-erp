using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Aplicacion.Seguridad;
using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Dominio.Seguridad;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class AutenticacionPruebas
{
    [Fact]
    public async Task RegistrarUsuario_Valido_DebePersistirYRetornarTokenJwt()
    {
        var usuarios = new RepositorioUsuariosMemoria();
        var manejador = new RegistrarUsuarioManejador(
            usuarios,
            new HashFalso(),
            new GeneradorJwtFalso(),
            new AuditoriaFalsa(),
            new UnidadDeTrabajoFalsa());

        var resultado = await manejador.EjecutarAsync(
            new RegistrarUsuarioComando("Camila Restrepo", "camila@ejemplo.co", "ClaveSegura2026!", "+573001112233", "PACIENTE"));

        Assert.Equal("camila@ejemplo.co", resultado.Correo);
        Assert.Equal("PACIENTE", resultado.Rol);
        Assert.False(string.IsNullOrWhiteSpace(resultado.TokenJwt));
        Assert.True(await usuarios.ExisteCorreoAsync("camila@ejemplo.co"));
    }

    [Fact]
    public async Task RegistrarUsuario_PublicoIntentandoRolAdmin_DebeForzarRolPaciente()
    {
        var usuarios = new RepositorioUsuariosMemoria();
        var manejador = new RegistrarUsuarioManejador(
            usuarios,
            new HashFalso(),
            new GeneradorJwtFalso(),
            new AuditoriaFalsa(),
            new UnidadDeTrabajoFalsa());

        var resultado = await manejador.EjecutarAsync(
            new RegistrarUsuarioComando("Atacante", "atacante@ejemplo.co", "ClaveSegura2026!", null, RolCodigo: "ADMIN", PermitirRolPrivilegiado: false));

        Assert.Equal("PACIENTE", resultado.Rol);
    }

    [Fact]
    public async Task IniciarSesion_CincoIntentosFallidos_DebeBloquearCuenta()
    {
        var usuarios = new RepositorioUsuariosMemoria();
        var hash = new HashFalso();
        var usuario = Usuario.Crear(Guid.NewGuid(), "odontologo@clinica.co", "Dr. Rojas", hash.GenerarHash("Correcta2026!"));
        await usuarios.AgregarAsync(usuario, "ODONTOLOGO");

        var manejador = new IniciarSesionManejador(
            usuarios,
            hash,
            new GeneradorJwtFalso(),
            new AuditoriaFalsa(),
            new UnidadDeTrabajoFalsa());

        for (var i = 0; i < 5; i++)
        {
            await Assert.ThrowsAsync<ExcepcionDominio>(() =>
                manejador.EjecutarAsync(new IniciarSesionComando("odontologo@clinica.co", "Incorrecta")));
        }

        var ex = await Assert.ThrowsAsync<ExcepcionDominio>(() =>
            manejador.EjecutarAsync(new IniciarSesionComando("odontologo@clinica.co", "Correcta2026!")));

        Assert.Equal("CUENTA_BLOQUEADA", ex.Codigo);
    }

    [Fact]
    public async Task RecuperarYRestablecer_FlujoCompleto_DebeEnviarCorreoYActualizarContrasena()
    {
        var usuarios = new RepositorioUsuariosMemoria();
        var codigos = new RepositorioCodigosMemoria();
        var correos = new RepositorioCorreosMemoria();
        var servicioCorreo = new ServicioCorreoEspia();
        var hash = new HashFalso();
        var cifrado = new CifradoFalso();
        var uow = new UnidadDeTrabajoFalsa();

        var usuario = Usuario.Crear(Guid.NewGuid(), "paciente@clinica.co", "Laura Martinez", hash.GenerarHash("Anterior2026!"));
        await usuarios.AgregarAsync(usuario, "PACIENTE");

        var solicitar = new SolicitarRecuperacionManejador(usuarios, codigos, cifrado, servicioCorreo, correos, uow);
        var resp = await solicitar.EjecutarAsync(new SolicitarRecuperacionComando("paciente@clinica.co"));

        Assert.True(resp.Enviado);
        Assert.False(string.IsNullOrWhiteSpace(resp.CodigoVistaPreviaLocal));
        Assert.Single(servicioCorreo.Enviados);
        Assert.Single(correos.Registros);

        var restablecer = new RestablecerContrasenaManejador(usuarios, codigos, cifrado, hash, new AuditoriaFalsa(), uow);
        await restablecer.EjecutarAsync(new RestablecerContrasenaComando(
            "paciente@clinica.co",
            resp.CodigoVistaPreviaLocal!,
            "NuevaClaveSegura2026!"));

        Assert.True(hash.Verificar("NuevaClaveSegura2026!", usuario.ContrasenaHash));
    }

    private sealed class RepositorioUsuariosMemoria : IRepositorioUsuarios
    {
        private readonly Dictionary<Guid, Usuario> _items = new();
        private readonly Dictionary<Guid, string> _roles = new();

        public Task<Usuario?> ObtenerPorCorreoAsync(string correoNormalizado, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Values.FirstOrDefault(u => u.Correo == correoNormalizado));

        public Task<Usuario?> ObtenerPorIdAsync(Guid usuarioId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.TryGetValue(usuarioId, out var u) ? u : null);

        public Task<string> ObtenerRolPrincipalAsync(Guid usuarioId, CancellationToken cancellationToken = default)
            => Task.FromResult(_roles.TryGetValue(usuarioId, out var r) ? r : "PACIENTE");

        public Task<bool> ExisteCorreoAsync(string correoNormalizado, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Values.Any(u => u.Correo == correoNormalizado));

        public Task AgregarAsync(Usuario usuario, string rolCodigo, CancellationToken cancellationToken = default)
        {
            _items[usuario.Id] = usuario;
            _roles[usuario.Id] = rolCodigo;
            return Task.CompletedTask;
        }
    }

    private sealed class RepositorioCodigosMemoria : IRepositorioCodigosRecuperacion
    {
        private readonly List<CodigoRecuperacion> _lista = [];
        public Task AgregarAsync(CodigoRecuperacion codigo, CancellationToken cancellationToken = default)
        {
            _lista.Add(codigo);
            return Task.CompletedTask;
        }

        public Task<CodigoRecuperacion?> ObtenerUltimoActivoAsync(Guid usuarioId, CancellationToken cancellationToken = default)
            => Task.FromResult(_lista.LastOrDefault(c => c.UsuarioId == usuarioId && !c.Usado));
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
            return Task.FromResult(new ResultadoEnvioCorreo(true, true, "mail.test.1", null));
        }
    }

    private sealed class HashFalso : IHashContrasena
    {
        public string GenerarHash(string contrasenaPlana) => $"HASH::{contrasenaPlana}";
        public bool Verificar(string contrasenaPlana, string hashAlmacenado) => hashAlmacenado == $"HASH::{contrasenaPlana}";
    }

    private sealed class GeneradorJwtFalso : IGeneradorTokenJwt
    {
        public ResultadoTokenJwt Generar(Usuario usuario, string rolCodigo)
            => new("jwt.simulado.valido", DateTimeOffset.UtcNow.AddHours(8), rolCodigo);
    }

    private sealed class CifradoFalso : IServicioCifrado
    {
        public string CalcularHashSha256(string valorPlano) => $"SHA::{valorPlano}";
        public byte[] Cifrar(string valorPlano) => System.Text.Encoding.UTF8.GetBytes(valorPlano);
        public string Descifrar(byte[] valorCifrado) => System.Text.Encoding.UTF8.GetString(valorCifrado);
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
