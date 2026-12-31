using ClinicaDental.Aplicacion.Agenda;
using ClinicaDental.Aplicacion.Notificaciones;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ClinicaDental.Infraestructura.Notificaciones;

public sealed class WorkerRecordatoriosWhatsApp : BackgroundService
{
    private static readonly TimeSpan IntervaloEjecucion = TimeSpan.FromSeconds(60);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WorkerRecordatoriosWhatsApp> _logger;

    public WorkerRecordatoriosWhatsApp(
        IServiceScopeFactory scopeFactory,
        ILogger<WorkerRecordatoriosWhatsApp> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var manejador = scope.ServiceProvider.GetRequiredService<ProcesarColaNotificacionesManejador>();
                var procesadas = await manejador.EjecutarLoteAsync(50, stoppingToken);

                if (procesadas > 0)
                    _logger.LogInformation("Worker WhatsApp proceso {Cantidad} recordatorios.", procesadas);

                var liberador = scope.ServiceProvider.GetRequiredService<LiberarCitasNoConfirmadasManejador>();
                var liberadas = await liberador.EjecutarAsync(stoppingToken);

                if (liberadas > 0)
                    _logger.LogInformation("Worker Agenda libero {Cantidad} citas sin confirmar.", liberadas);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error en el ciclo de automatizaciones de agenda y WhatsApp.");
            }

            await Task.Delay(IntervaloEjecucion, stoppingToken);
        }
    }
}
