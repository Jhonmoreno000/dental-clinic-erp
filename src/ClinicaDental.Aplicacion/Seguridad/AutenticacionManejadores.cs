using System.Security.Cryptography;
using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Dominio.Seguridad;

namespace ClinicaDental.Aplicacion.Seguridad;

public sealed record RegistrarUsuarioComando(
    string NombreCompleto,
    string Correo,
    string Contrasena,
    string? TelefonoWhatsapp = null,
    string RolCodigo = "PACIENTE",
    bool PermitirRolPrivilegiado = false);

public sealed record IniciarSesionComando(
    string Correo,
    string Contrasena);

public sealed record SolicitarRecuperacionComando(string Correo);

public sealed record RestablecerContrasenaComando(
    string Correo,
    string CodigoVerificacion,
    string NuevaContrasena);

public sealed record SesionAutenticadaResultado(
    Guid UsuarioId,
    string NombreCompleto,
    string Correo,
    string Rol,
    string TokenJwt,
    DateTimeOffset ExpiraEnUtc);

public sealed record RecuperacionSolicitadaResultado(
    bool Enviado,
    string Mensaje,
    string? CodigoVistaPreviaLocal = null);

public sealed class RegistrarUsuarioManejador
{
    private static readonly HashSet<string> RolesPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "PACIENTE", "ODONTOLOGO", "RECEPCION", "AUXILIAR", "ADMIN", "FACTURACION"
    };

    private readonly IRepositorioUsuarios _usuarios;
    private readonly IHashContrasena _hashContrasena;
    private readonly IGeneradorTokenJwt _generadorJwt;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public RegistrarUsuarioManejador(
        IRepositorioUsuarios usuarios,
        IHashContrasena hashContrasena,
        IGeneradorTokenJwt generadorJwt,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _usuarios = usuarios;
        _hashContrasena = hashContrasena;
        _generadorJwt = generadorJwt;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<SesionAutenticadaResultado> EjecutarAsync(
        RegistrarUsuarioComando comando,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(comando.Contrasena) || comando.Contrasena.Length < 8)
            throw new ExcepcionDominio("CONTRASENA_DEBIL", "La contrasena debe tener al menos 8 caracteres.");

        var correoNormalizado = comando.Correo.Trim().ToLowerInvariant();
        if (await _usuarios.ExisteCorreoAsync(correoNormalizado, cancellationToken))
            throw new ExcepcionDominio("CORREO_DUPLICADO", "Ya existe una cuenta registrada con este correo electronico.");

        var rolCodigo = comando.PermitirRolPrivilegiado && RolesPermitidos.Contains(comando.RolCodigo)
            ? comando.RolCodigo.Trim().ToUpperInvariant()
            : "PACIENTE";

        var hash = _hashContrasena.GenerarHash(comando.Contrasena);
        var usuario = Usuario.Crear(
            Guid.NewGuid(),
            correoNormalizado,
            comando.NombreCompleto,
            hash,
            comando.TelefonoWhatsapp);

        await _usuarios.AgregarAsync(usuario, rolCodigo, cancellationToken);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        await _auditoria.RegistrarAsync("REGISTER", "Usuario", usuario.Id.ToString(), cancellationToken: cancellationToken);

        var token = _generadorJwt.Generar(usuario, rolCodigo);
        return new SesionAutenticadaResultado(
            usuario.Id,
            usuario.NombreCompleto,
            usuario.Correo,
            rolCodigo,
            token.Token,
            token.ExpiraEnUtc);
    }
}

public sealed class IniciarSesionManejador
{
    private readonly IRepositorioUsuarios _usuarios;
    private readonly IHashContrasena _hashContrasena;
    private readonly IGeneradorTokenJwt _generadorJwt;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public IniciarSesionManejador(
        IRepositorioUsuarios usuarios,
        IHashContrasena hashContrasena,
        IGeneradorTokenJwt generadorJwt,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _usuarios = usuarios;
        _hashContrasena = hashContrasena;
        _generadorJwt = generadorJwt;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<SesionAutenticadaResultado> EjecutarAsync(
        IniciarSesionComando comando,
        CancellationToken cancellationToken = default)
    {
        var correoNormalizado = comando.Correo.Trim().ToLowerInvariant();
        var usuario = await _usuarios.ObtenerPorCorreoAsync(correoNormalizado, cancellationToken);

        if (usuario is null || !usuario.Activo)
            throw new ExcepcionDominio("CREDENCIALES_INVALIDAS", "Correo o contrasena incorrectos.");

        var ahora = DateTimeOffset.UtcNow;
        if (usuario.EstaBloqueado(ahora))
            throw new ExcepcionDominio("CUENTA_BLOQUEADA", "Cuenta bloqueada temporalmente por multiples intentos fallidos. Intente en 15 minutos.");

        if (!_hashContrasena.Verificar(comando.Contrasena, usuario.ContrasenaHash))
        {
            usuario.RegistrarIntentoFallido(ahora);
            await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
            throw new ExcepcionDominio("CREDENCIALES_INVALIDAS", "Correo o contrasena incorrectos.");
        }

        usuario.RegistrarAccesoExitoso();
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        var rolCodigo = await _usuarios.ObtenerRolPrincipalAsync(usuario.Id, cancellationToken);
        await _auditoria.RegistrarAsync("LOGIN", "Usuario", usuario.Id.ToString(), cancellationToken: cancellationToken);

        var token = _generadorJwt.Generar(usuario, rolCodigo);
        return new SesionAutenticadaResultado(
            usuario.Id,
            usuario.NombreCompleto,
            usuario.Correo,
            rolCodigo,
            token.Token,
            token.ExpiraEnUtc);
    }
}

public sealed class SolicitarRecuperacionManejador
{
    private const int MinutosValidez = 15;

    private readonly IRepositorioUsuarios _usuarios;
    private readonly IRepositorioCodigosRecuperacion _codigos;
    private readonly IServicioCifrado _cifrado;
    private readonly IServicioCorreoElectronico _correo;
    private readonly IRepositorioCorreos _registroCorreos;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public SolicitarRecuperacionManejador(
        IRepositorioUsuarios usuarios,
        IRepositorioCodigosRecuperacion codigos,
        IServicioCifrado cifrado,
        IServicioCorreoElectronico correo,
        IRepositorioCorreos registroCorreos,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _usuarios = usuarios;
        _codigos = codigos;
        _cifrado = cifrado;
        _correo = correo;
        _registroCorreos = registroCorreos;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<RecuperacionSolicitadaResultado> EjecutarAsync(
        SolicitarRecuperacionComando comando,
        CancellationToken cancellationToken = default)
    {
        var correoNormalizado = comando.Correo.Trim().ToLowerInvariant();
        var usuario = await _usuarios.ObtenerPorCorreoAsync(correoNormalizado, cancellationToken);

        if (usuario is null)
        {
            return new RecuperacionSolicitadaResultado(
                true,
                "Si el correo existe en el sistema, recibiras un codigo de verificacion de 6 digitos.");
        }

        var codigoPlano = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        var codigoHash = _cifrado.CalcularHashSha256(codigoPlano);
        var entidad = CodigoRecuperacion.Crear(Guid.NewGuid(), usuario.Id, codigoHash, DateTimeOffset.UtcNow, MinutosValidez);

        await _codigos.AgregarAsync(entidad, cancellationToken);

        var solicitudCorreo = PlantillasCorreoCita.ConstruirCorreoRecuperacion(
            usuario.Correo,
            usuario.NombreCompleto,
            codigoPlano,
            MinutosValidez);

        var resultadoEnvio = await _correo.EnviarAsync(solicitudCorreo, cancellationToken);
        var estadoEnvio = !resultadoEnvio.Exitoso
            ? EstadoEnvioCorreo.Fallido
            : resultadoEnvio.FueSimulado ? EstadoEnvioCorreo.Simulado : EstadoEnvioCorreo.Enviado;

        await _registroCorreos.AgregarAsync(
            RegistroCorreo.Registrar(
                Guid.NewGuid(),
                null,
                TipoDestinatarioCorreo.Usuario,
                usuario.Correo,
                solicitudCorreo.Asunto,
                estadoEnvio,
                resultadoEnvio.IdMensaje,
                resultadoEnvio.Error),
            cancellationToken);

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return new RecuperacionSolicitadaResultado(
            resultadoEnvio.Exitoso,
            "Se envio un codigo de verificacion de 6 digitos a tu correo registrado.",
            resultadoEnvio.FueSimulado ? codigoPlano : null);
    }
}

public sealed class RestablecerContrasenaManejador
{
    private readonly IRepositorioUsuarios _usuarios;
    private readonly IRepositorioCodigosRecuperacion _codigos;
    private readonly IServicioCifrado _cifrado;
    private readonly IHashContrasena _hashContrasena;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public RestablecerContrasenaManejador(
        IRepositorioUsuarios usuarios,
        IRepositorioCodigosRecuperacion codigos,
        IServicioCifrado cifrado,
        IHashContrasena hashContrasena,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _usuarios = usuarios;
        _codigos = codigos;
        _cifrado = cifrado;
        _hashContrasena = hashContrasena;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task EjecutarAsync(
        RestablecerContrasenaComando comando,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(comando.NuevaContrasena) || comando.NuevaContrasena.Length < 8)
            throw new ExcepcionDominio("CONTRASENA_DEBIL", "La nueva contrasena debe tener al menos 8 caracteres.");

        var correoNormalizado = comando.Correo.Trim().ToLowerInvariant();
        var usuario = await _usuarios.ObtenerPorCorreoAsync(correoNormalizado, cancellationToken)
            ?? throw new ExcepcionDominio("CODIGO_INVALIDO", "El codigo de verificacion no es valido o ha expirado.");

        var codigo = await _codigos.ObtenerUltimoActivoAsync(usuario.Id, cancellationToken);
        var hashIngresado = _cifrado.CalcularHashSha256(comando.CodigoVerificacion.Trim());

        if (codigo is null || !codigo.EsValido(hashIngresado, DateTimeOffset.UtcNow))
            throw new ExcepcionDominio("CODIGO_INVALIDO", "El codigo de verificacion no es valido o ha expirado.");

        codigo.MarcarUsado();
        usuario.ActualizarContrasena(_hashContrasena.GenerarHash(comando.NuevaContrasena));

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        await _auditoria.RegistrarAsync("PASSWORD_RESET", "Usuario", usuario.Id.ToString(), cancellationToken: cancellationToken);
    }
}
