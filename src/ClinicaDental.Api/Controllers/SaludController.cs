using Microsoft.AspNetCore.Mvc;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/salud")]
public sealed class SaludController : ControllerBase
{
    [HttpGet]
    public IActionResult ObtenerEstado()
        => Ok(new { estado = "Operativo", servicio = "ClinicaDental.Api", fechaUtc = DateTimeOffset.UtcNow });
}
