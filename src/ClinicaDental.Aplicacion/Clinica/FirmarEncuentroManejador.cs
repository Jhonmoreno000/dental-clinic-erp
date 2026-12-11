using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Aplicacion.Clinica;

public sealed record FirmarEncuentroComando(
    Guid EncuentroId,
    bool RequiereConsentimientoInvasivo,
    string HashFirma);

public sealed class FirmarEncuentroManejador
{
    private readonly IRepositorioEncuentros _repositorio;
    private readonly IServicioAuditoria _auditoria;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;

    public FirmarEncuentroManejador(
        IRepositorioEncuentros repositorio,
        IServicioAuditoria auditoria,
        IUnidadDeTrabajo unidadDeTrabajo)
    {
        _repositorio = repositorio;
        _auditoria = auditoria;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task EjecutarAsync(FirmarEncuentroComando comando, CancellationToken cancellationToken = default)
    {
        var encuentro = await _repositorio.ObtenerPorIdAsync(comando.EncuentroId, cancellationToken)
            ?? throw new ExcepcionDominio("ENCUENTRO_NO_ENCONTRADO", "El encuentro clinico solicitado no existe.");

        encuentro.Firmar(comando.RequiereConsentimientoInvasivo, comando.HashFirma);

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        await _auditoria.RegistrarAsync("SIGN", "EncuentroClinico", encuentro.Id.ToString(), cancellationToken: cancellationToken);
    }
}
