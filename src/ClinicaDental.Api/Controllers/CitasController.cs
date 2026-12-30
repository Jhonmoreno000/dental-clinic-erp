using ClinicaDental.Aplicacion.Agenda;
using ClinicaDental.Aplicacion.Puertos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/citas")]
public sealed class CitasController : ControllerBase
{
    private readonly ProgramarCitaManejador _programar;
    private readonly IRepositorioCitas _citas;
    private readonly IRepositorioOdontologos _odontologos;
    private readonly IRepositorioCorreos _correos;

    public CitasController(
        ProgramarCitaManejador programar,
        IRepositorioCitas citas,
        IRepositorioOdontologos odontologos,
        IRepositorioCorreos correos)
    {
        _programar = programar;
        _citas = citas;
        _odontologos = odontologos;
        _correos = correos;
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var lista = await _citas.ListarRecientesAsync(50, ct);
        return Ok(lista.Select(c => new
        {
            c.Id,
            c.PacienteId,
            c.OdontologoId,
            c.OperatorioId,
            c.NombrePaciente,
            c.CorreoPaciente,
            c.NombreOdontologo,
            c.CorreoOdontologo,
            c.Procedimiento,
            c.ValorConsulta,
            c.FechaInicio,
            c.FechaFin,
            Estado = c.Estado.ToString()
        }));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Programar([FromBody] ProgramarCitaComando comando, CancellationToken ct)
    {
        var resultado = await _programar.EjecutarAsync(comando, ct);
        return Created($"/api/v1/citas/{resultado.Id}", resultado);
    }

    [HttpGet("odontologos")]
    [AllowAnonymous]
    public async Task<IActionResult> ListarOdontologos(CancellationToken ct)
    {
        var lista = await _odontologos.ListarActivosAsync(ct);
        return Ok(lista);
    }

    [HttpGet("correos")]
    [Authorize]
    public async Task<IActionResult> ListarCorreos(CancellationToken ct)
    {
        var lista = await _correos.ListarRecientesAsync(30, ct);
        return Ok(lista.Select(r => new
        {
            r.Id,
            r.CitaId,
            TipoDestinatario = r.TipoDestinatario.ToString(),
            r.CorreoDestino,
            r.Asunto,
            Estado = r.Estado.ToString(),
            r.IdMensaje,
            r.DetalleError,
            r.EnviadoEn
        }));
    }
}
