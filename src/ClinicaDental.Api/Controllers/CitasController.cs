using ClinicaDental.Aplicacion.Agenda;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/citas")]
public sealed class CitasController : ControllerBase
{
    private readonly ProgramarCitaManejador _programar;

    public CitasController(ProgramarCitaManejador programar) => _programar = programar;

    [HttpPost]
    public async Task<IActionResult> Programar([FromBody] ProgramarCitaComando comando, CancellationToken ct)
    {
        var resultado = await _programar.EjecutarAsync(comando, ct);
        return Created($"/api/v1/citas/{resultado.Id}", resultado);
    }
}
