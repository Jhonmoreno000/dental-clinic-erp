using System.Security.Cryptography;
using System.Text;
using ClinicaDental.Aplicacion.Puertos;
using Microsoft.Extensions.Logging;

namespace ClinicaDental.Infraestructura.Seguridad;

public sealed class ServicioCifradoSha : IServicioCifrado
{
    public string CalcularHashSha256(string valorPlano)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(valorPlano));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public byte[] Cifrar(string valorPlano)
    {
        // En produccion delegar a KMS / AES-256-GCM con llave maestra por entorno.
        return Encoding.UTF8.GetBytes(valorPlano);
    }
}

public sealed class ServicioAuditoriaLog : IServicioAuditoria
{
    private readonly ILogger<ServicioAuditoriaLog> _logger;

    public ServicioAuditoriaLog(ILogger<ServicioAuditoriaLog> logger) => _logger = logger;

    public Task RegistrarAsync(
        string accion,
        string tipoRecurso,
        string recursoId,
        string? detalleJson = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "AUDITORIA Accion={Accion} Recurso={TipoRecurso} Id={RecursoId}",
            accion,
            tipoRecurso,
            recursoId);
        return Task.CompletedTask;
    }
}
