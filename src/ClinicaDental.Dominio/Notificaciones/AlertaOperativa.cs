using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Notificaciones;

public enum TipoAlertaOperativa
{
    CitaSinConfirmar24h,
    SeguimientoInasistencia,
    SolicitudReprogramacion,
    CitaRechazadaPorPaciente,
    LoteEsterilizacionPorVencer,
    StockMinimoInsumo
}

public enum SeveridadAlerta
{
    Baja,
    Media,
    Alta,
    Critica
}

public sealed class AlertaOperativa : EntidadBase
{
    public TipoAlertaOperativa TipoAlerta { get; private set; }
    public SeveridadAlerta Severidad { get; private set; }
    public string EntidadTipo { get; private set; } = string.Empty;
    public Guid EntidadId { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;
    public bool Resuelta { get; private set; }
    public DateTimeOffset CreadaEn { get; private set; }
    public DateTimeOffset? ResueltaEn { get; private set; }

    private AlertaOperativa() { }

    public static AlertaOperativa Crear(
        Guid id,
        TipoAlertaOperativa tipoAlerta,
        SeveridadAlerta severidad,
        string entidadTipo,
        Guid entidadId,
        string titulo,
        string descripcion)
    {
        return new AlertaOperativa
        {
            Id = id,
            TipoAlerta = tipoAlerta,
            Severidad = severidad,
            EntidadTipo = entidadTipo.Trim(),
            EntidadId = entidadId,
            Titulo = titulo.Trim(),
            Descripcion = descripcion.Trim(),
            Resuelta = false,
            CreadaEn = DateTimeOffset.UtcNow
        };
    }

    public void MarcarResuelta()
    {
        Resuelta = true;
        ResueltaEn = DateTimeOffset.UtcNow;
    }
}
