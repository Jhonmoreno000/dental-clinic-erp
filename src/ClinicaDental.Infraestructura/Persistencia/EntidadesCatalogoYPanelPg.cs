namespace ClinicaDental.Infraestructura.Persistencia;

public sealed class HistoriaClinicaPg
{
    public Guid Id { get; set; }
    public Guid PacienteId { get; set; }
    public string AlergiasJson { get; set; } = "[]";
    public bool TieneAlertaRiesgo { get; set; }
    public string? ResumenAlerta { get; set; }
    public Guid ActualizadoPor { get; set; }
    public DateTimeOffset ActualizadoEn { get; set; }
    public int Version { get; set; } = 1;
}

public sealed class CatalogoProcedimientoPg
{
    public Guid Id { get; set; }
    public string CodigoEstandar { get; set; } = string.Empty;
    public string Especialidad { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public short DuracionBaseMin { get; set; }
    public decimal TarifaBase { get; set; }
    public bool RequiereConsentimiento { get; set; }
    public bool Activo { get; set; }
}

public sealed class OperatorioPg
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public sealed class RegistroOdontogramaPg
{
    public Guid Id { get; set; }
    public Guid PacienteId { get; set; }
    public Guid? EncuentroId { get; set; }
    public short CodigoDienteFdi { get; set; }
    public string Superficie { get; set; } = "O";
    public string CodigoCondicion { get; set; } = "CARIES";
    public string? NotasClinicas { get; set; }
    public DateTimeOffset RegistradoEn { get; set; }
}

public sealed class SolicitudPqrsPg
{
    public Guid Id { get; set; }
    public string Radicado { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Detalle { get; set; } = string.Empty;
    public string Estado { get; set; } = "Recibido";
    public DateTimeOffset CreadoEn { get; set; }
}

public sealed class RegistroAuditoriaPg
{
    public Guid EventoId { get; set; }
    public DateTimeOffset OcurridoEnUtc { get; set; }
    public Guid? UsuarioActorId { get; set; }
    public string RolActor { get; set; } = "SISTEMA";
    public string Accion { get; set; } = string.Empty;
    public string TipoRecurso { get; set; } = string.Empty;
    public string RecursoId { get; set; } = string.Empty;
    public string? DiferenciaJson { get; set; }
    public string HashAnterior { get; set; } = new('0', 64);
    public string HashEntrada { get; set; } = string.Empty;
}
