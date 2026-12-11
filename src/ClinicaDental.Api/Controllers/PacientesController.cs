using ClinicaDental.Aplicacion.Pacientes;
using ClinicaDental.Aplicacion.Puertos;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/pacientes")]
public sealed class PacientesController : ControllerBase
{
    private readonly RegistrarPacienteManejador _registrar;
    private readonly IRepositorioPacientes _repositorio;

    public PacientesController(RegistrarPacienteManejador registrar, IRepositorioPacientes repositorio)
    {
        _registrar = registrar;
        _repositorio = repositorio;
    }

    [HttpPost]
    public async Task<IActionResult> Registrar([FromBody] RegistrarPacienteComando comando, CancellationToken ct)
    {
        var resultado = await _registrar.EjecutarAsync(comando, ct);
        return CreatedAtAction(nameof(ObtenerPorId), new { pacienteId = resultado.Id }, resultado);
    }

    [HttpGet("{pacienteId:guid}")]
    public async Task<IActionResult> ObtenerPorId(Guid pacienteId, CancellationToken ct)
    {
        var paciente = await _repositorio.ObtenerPorIdAsync(pacienteId, ct);
        if (paciente is null)
            return NotFound(new { codigo = "PACIENTE_NO_ENCONTRADO" });

        return Ok(new
        {
            paciente.Id,
            paciente.Nombres,
            paciente.Apellidos,
            paciente.FechaNacimiento,
            SexoBiologico = paciente.SexoBiologico.ToString(),
            paciente.CreadoEn
        });
    }
}
