namespace ClinicaDental.Dominio.Comun;

public interface IEventoDominio
{
    Guid EventoId { get; }
    DateTimeOffset OcurridoEnUtc { get; }
}

public abstract class EntidadBase
{
    public Guid Id { get; protected set; }
}

public abstract class RaizAgregado : EntidadBase
{
    private readonly List<IEventoDominio> _eventosDominio = [];

    public int Version { get; protected set; } = 1;
    public IReadOnlyCollection<IEventoDominio> EventosDominio => _eventosDominio.AsReadOnly();

    protected void AgregarEvento(IEventoDominio evento) => _eventosDominio.Add(evento);

    public void LimpiarEventos() => _eventosDominio.Clear();
}

public sealed class ExcepcionDominio : Exception
{
    public string Codigo { get; }

    public ExcepcionDominio(string codigo, string mensaje) : base(mensaje)
    {
        Codigo = codigo;
    }
}
