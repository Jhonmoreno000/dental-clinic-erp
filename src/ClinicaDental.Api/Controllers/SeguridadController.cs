using ClinicaDental.Aplicacion.Puertos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/seguridad")]
public sealed class SeguridadController : ControllerBase
{
    private readonly IServicioVerificacionHumana _verificacionHumana;

    public SeguridadController(IServicioVerificacionHumana verificacionHumana)
        => _verificacionHumana = verificacionHumana;

    [HttpGet("desafio-humano")]
    [AllowAnonymous]
    [EnableRateLimiting("anti-bot-publico")]
    public IActionResult ObtenerDesafio([FromQuery] string proposito = "registro")
    {
        var desafio = _verificacionHumana.GenerarDesafio(proposito);
        return Ok(desafio);
    }
}
