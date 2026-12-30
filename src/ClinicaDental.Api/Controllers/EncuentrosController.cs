using ClinicaDental.Aplicacion.Clinica;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/encuentros")]
[Authorize(Roles = "ADMIN,ODONTOLOGO")]
public sealed class EncuentrosController : ControllerBase
{
    private readonly FirmarEncuentroManejador _firmar;

    public EncuentrosController(FirmarEncuentroManejador firmar) => _firmar = firmar;

    [HttpPost("{encuentroId:guid}/firmar")]
    public async Task<IActionResult> Firmar(
        Guid encuentroId,
        [FromBody] FirmarEncuentroSolicitud solicitud,
        CancellationToken ct)
    {
        await _firmar.EjecutarAsync(
            new FirmarEncuentroComando(encuentroId, solicitud.RequiereConsentimientoInvasivo, solicitud.HashFirma),
            ct);
        return Ok(new { encuentroId, estado = "FirmadoInmutable" });
    }
}

public sealed record FirmarEncuentroSolicitud(bool RequiereConsentimientoInvasivo, string HashFirma);
