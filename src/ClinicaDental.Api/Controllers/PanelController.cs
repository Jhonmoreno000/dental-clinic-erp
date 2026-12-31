using System.Globalization;
using System.Security.Claims;
using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Facturacion;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Api.Controllers;

[ApiController]
[Route("api/v1/panel")]
[Authorize]
public sealed class PanelController : ControllerBase
{
    private readonly ClinicaDbContext _db;

    public PanelController(ClinicaDbContext db) => _db = db;

    [HttpGet("resumen")]
    public async Task<IActionResult> ObtenerResumen(CancellationToken ct)
    {
        var rol = User.FindFirstValue(ClaimTypes.Role) ?? "PACIENTE";
        var esPaciente = string.Equals(rol, "PACIENTE", StringComparison.OrdinalIgnoreCase);
        var correoUsuario = (User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email") ?? "").Trim().ToLowerInvariant();

        var ahora = DateTimeOffset.UtcNow;
        var inicioMesActual = new DateTimeOffset(ahora.Year, ahora.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var inicioSerie = inicioMesActual.AddMonths(-5);
        var cultura = CultureInfo.GetCultureInfo("es-CO");

        var citas = await _db.Citas
            .Where(c => c.FechaInicio >= inicioSerie)
            .ToListAsync(ct);

        if (esPaciente && !string.IsNullOrWhiteSpace(correoUsuario))
        {
            citas = citas.Where(c => string.Equals(c.CorreoPaciente, correoUsuario, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var pagos = esPaciente
            ? []
            : await _db.Pagos.Where(p => p.RecibidoEn >= inicioSerie).ToListAsync(ct);

        var facturasMes = esPaciente
            ? 0
            : await _db.Facturas.CountAsync(f => f.EmitidaEn >= inicioMesActual && f.Estado != EstadoFactura.Anulada, ct);

        var lineas = esPaciente
            ? []
            : await _db.LineasFactura.ToListAsync(ct);

        var serieEtiquetas = new List<string>();
        var serieIngresos = new List<decimal>();
        var serieProyeccion = new List<decimal>();

        for (var i = 0; i < 6; i++)
        {
            var mesInicio = inicioSerie.AddMonths(i);
            var mesFin = mesInicio.AddMonths(1);
            serieEtiquetas.Add(cultura.TextInfo.ToTitleCase(mesInicio.ToString("MMM", cultura).Replace(".", "")));

            var cobradoMes = pagos
                .Where(p => p.RecibidoEn >= mesInicio && p.RecibidoEn < mesFin)
                .Sum(p => p.Monto);

            var proyectadoMes = citas
                .Where(c => c.Estado != EstadoCita.Cancelada && c.Estado != EstadoCita.Inasistencia && c.FechaInicio >= mesInicio && c.FechaInicio < mesFin)
                .Sum(c => c.ValorConsulta);

            serieIngresos.Add(Math.Round(cobradoMes / 1_000_000m, 2));
            serieProyeccion.Add(Math.Round(proyectadoMes / 1_000_000m, 2));
        }

        var ingresosMesCop = pagos
            .Where(p => p.RecibidoEn >= inicioMesActual)
            .Sum(p => p.Monto);

        var proyeccionMesCop = citas
            .Where(c => c.Estado != EstadoCita.Cancelada && c.Estado != EstadoCita.Inasistencia && c.FechaInicio >= inicioMesActual)
            .Sum(c => c.ValorConsulta);

        var citasActivas = citas.Where(c => c.Estado != EstadoCita.Cancelada && c.Estado != EstadoCita.Inasistencia).ToList();
        var confirmadas = citasActivas.Count(c =>
            c.Estado is EstadoCita.Confirmada or EstadoCita.EnSala or EstadoCita.EnAtencion or EstadoCita.Completada);

        var porcentajeMeta = proyeccionMesCop > 0
            ? (int)Math.Min(100, Math.Round((ingresosMesCop / proyeccionMesCop) * 100m))
            : 0;

        var tasaConfirmacion = citasActivas.Count > 0
            ? (int)Math.Round((decimal)confirmadas / citasActivas.Count * 100m)
            : 0;

        var ticketPromedioCop = facturasMes > 0
            ? Math.Round(ingresosMesCop / facturasMes, 0)
            : 0m;

        var alertasActivas = esPaciente ? 0 : await _db.AlertasOperativas.CountAsync(a => !a.Resuelta, ct);

        var proximasCitas = citas
            .Where(c => c.Estado is EstadoCita.Programada or EstadoCita.Confirmada or EstadoCita.EnSala)
            .OrderBy(c => c.FechaInicio)
            .Take(5)
            .Select(c => new
            {
                c.Id,
                c.NombrePaciente,
                c.NombreOdontologo,
                c.Procedimiento,
                c.ValorConsulta,
                c.FechaInicio,
                Estado = c.Estado.ToString()
            })
            .ToList();

        var acumuladoEsp = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var linea in lineas)
        {
            var cat = ClasificarEspecialidad(linea.Descripcion);
            acumuladoEsp[cat] = acumuladoEsp.GetValueOrDefault(cat) + linea.TotalLinea;
        }

        if (acumuladoEsp.Count == 0 && citasActivas.Count > 0)
        {
            foreach (var c in citasActivas)
            {
                var cat = ClasificarEspecialidad(c.Procedimiento);
                acumuladoEsp[cat] = acumuladoEsp.GetValueOrDefault(cat) + c.ValorConsulta;
            }
        }

        var totalEsp = acumuladoEsp.Values.Sum();
        var espLabels = acumuladoEsp.Keys.ToList();
        var espValores = totalEsp > 0
            ? espLabels.Select(k => (int)Math.Round(acumuladoEsp[k] / totalEsp * 100m)).ToList()
            : [];

        return Ok(new
        {
            ingresosMesCop,
            proyeccionMesCop,
            porcentajeMeta,
            tasaConfirmacion,
            ticketPromedioCop,
            facturasEmitidas = facturasMes,
            alertasActivas,
            totalPacientes = esPaciente ? 1 : await _db.Pacientes.CountAsync(ct),
            totalCitasPendientes = citas.Count(c => c.Estado is EstadoCita.Programada or EstadoCita.Confirmada),
            lotesPorVencer = esPaciente
                ? 0
                : await _db.CiclosEsterilizacion.CountAsync(
                    c => !c.IndicadorBiologicoOk || c.FechaExpiracion < DateOnly.FromDateTime(DateTime.UtcNow), ct),
            serie = new
            {
                etiquetas = serieEtiquetas,
                ingresos = serieIngresos,
                proyeccion = serieProyeccion
            },
            distribucionEspecialidades = new
            {
                labels = espLabels,
                valores = espValores
            },
            proximasCitas
        });
    }

    private static string ClasificarEspecialidad(string texto)
    {
        var t = (texto ?? string.Empty).ToLowerInvariant();
        if (t.Contains("implant") || t.Contains("ósea") || t.Contains("osea")) return "Implantología";
        if (t.Contains("diseño") || t.Contains("diseno") || t.Contains("carilla") || t.Contains("corona")) return "Prostodoncia / Estética";
        if (t.Contains("endodon") || t.Contains("conduct")) return "Endodoncia";
        if (t.Contains("ortodon")) return "Ortodoncia";
        if (t.Contains("periodon") || t.Contains("profilaxis")) return "Periodoncia";
        if (t.Contains("cirug") || t.Contains("exodon")) return "Cirugía Oral";
        return "Operatoria / Preventiva";
    }
}
