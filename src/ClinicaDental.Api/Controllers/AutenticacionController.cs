using System.Security.Claims;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Aplicacion.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicaDental.Api.Controllers;

public sealed record RegistrarCuentaPublicaSolicitud(
    string NombreCompleto,
    string Correo,
    string Contrasena,
    string? TelefonoWhatsapp = null,
    string? DesafioId = null,
    long DesafioEmitidoEn = 0,
    string? DesafioFirma = null,
    string? RespuestaDesafio = null,
    string? CampoTrampa = null,
    string? TurnstileToken = null);

public sealed record CrearUsuarioPersonalSolicitud(
    string NombreCompleto,
    string Correo,
    string Contrasena,
    string RolCodigo,
    string? TelefonoWhatsapp = null);

[ApiController]
[Route("api/v1/autenticacion")]
public sealed class AutenticacionController : ControllerBase
{
    private readonly RegistrarUsuarioManejador _registrar;
    private readonly IniciarSesionManejador _iniciarSesion;
    private readonly SolicitarRecuperacionManejador _solicitarRecuperacion;
    private readonly RestablecerContrasenaManejador _restablecer;
    private readonly IRepositorioUsuarios _usuarios;
    private readonly IServicioVerificacionHumana _verificacionHumana;

    public AutenticacionController(
        RegistrarUsuarioManejador registrar,
        IniciarSesionManejador iniciarSesion,
        SolicitarRecuperacionManejador solicitarRecuperacion,
        RestablecerContrasenaManejador restablecer,
        IRepositorioUsuarios usuarios,
        IServicioVerificacionHumana verificacionHumana)
    {
        _registrar = registrar;
        _iniciarSesion = iniciarSesion;
        _solicitarRecuperacion = solicitarRecuperacion;
        _restablecer = restablecer;
        _usuarios = usuarios;
        _verificacionHumana = verificacionHumana;
    }

    [HttpPost("registrar")]
    [AllowAnonymous]
    [EnableRateLimiting("anti-bot-publico")]
    public async Task<IActionResult> Registrar([FromBody] RegistrarCuentaPublicaSolicitud solicitud, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        await _verificacionHumana.ValidarAsync(
            new RespuestaDesafioHumano(
                solicitud.DesafioId,
                solicitud.DesafioEmitidoEn,
                solicitud.DesafioFirma,
                solicitud.RespuestaDesafio,
                solicitud.CampoTrampa,
                solicitud.TurnstileToken),
            "registro",
            ip,
            ct);

        var comando = new RegistrarUsuarioComando(
            solicitud.NombreCompleto,
            solicitud.Correo,
            solicitud.Contrasena,
            solicitud.TelefonoWhatsapp,
            RolCodigo: "PACIENTE",
            PermitirRolPrivilegiado: false);

        var resultado = await _registrar.EjecutarAsync(comando, ct);
        return Created("/api/v1/autenticacion/perfil", resultado);
    }

    [HttpPost("usuarios")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> CrearUsuarioPersonal([FromBody] CrearUsuarioPersonalSolicitud solicitud, CancellationToken ct)
    {
        var comando = new RegistrarUsuarioComando(
            solicitud.NombreCompleto,
            solicitud.Correo,
            solicitud.Contrasena,
            solicitud.TelefonoWhatsapp,
            RolCodigo: solicitud.RolCodigo,
            PermitirRolPrivilegiado: true);

        var resultado = await _registrar.EjecutarAsync(comando, ct);
        return Created($"/api/v1/autenticacion/usuarios/{resultado.UsuarioId}", resultado);
    }

    [HttpPost("iniciar-sesion")]
    [AllowAnonymous]
    [EnableRateLimiting("anti-bot-publico")]
    public async Task<IActionResult> IniciarSesion([FromBody] IniciarSesionComando comando, CancellationToken ct)
    {
        var resultado = await _iniciarSesion.EjecutarAsync(comando, ct);
        return Ok(resultado);
    }

    [HttpPost("recuperar")]
    [AllowAnonymous]
    [EnableRateLimiting("anti-bot-publico")]
    public async Task<IActionResult> SolicitarRecuperacion([FromBody] SolicitarRecuperacionComando comando, CancellationToken ct)
    {
        var resultado = await _solicitarRecuperacion.EjecutarAsync(comando, ct);
        return Ok(resultado);
    }

    [HttpPost("restablecer")]
    [AllowAnonymous]
    [EnableRateLimiting("anti-bot-publico")]
    public async Task<IActionResult> Restablecer([FromBody] RestablecerContrasenaComando comando, CancellationToken ct)
    {
        await _restablecer.EjecutarAsync(comando, ct);
        return Ok(new { mensaje = "Contrasena actualizada correctamente." });
    }

    [HttpGet("perfil")]
    [Authorize]
    public async Task<IActionResult> ObtenerPerfil(CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var usuarioId))
            return Unauthorized();

        var usuario = await _usuarios.ObtenerPorIdAsync(usuarioId, ct);
        if (usuario is null)
            return NotFound();

        var rol = await _usuarios.ObtenerRolPrincipalAsync(usuarioId, ct);
        return Ok(new
        {
            usuario.Id,
            usuario.NombreCompleto,
            usuario.Correo,
            usuario.TelefonoWhatsapp,
            Rol = rol,
            usuario.CreadoEn
        });
    }
}
