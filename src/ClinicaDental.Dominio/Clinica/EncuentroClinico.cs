using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Clinica;

public enum SuperficieDental
{
    M,
    D,
    O,
    I,
    V,
    L,
    RAIZ,
    COMPLETO
}

public sealed record EncuentroFirmadoEvento(
    Guid EventoId,
    DateTimeOffset OcurridoEnUtc,
    Guid EncuentroId,
    Guid PacienteId) : IEventoDominio;

public sealed class RegistroOdontograma : EntidadBase
{
    public Guid PacienteId { get; private set; }
    public Guid EncuentroId { get; private set; }
    public short CodigoDienteFdi { get; private set; }
    public SuperficieDental Superficie { get; private set; }
    public string CodigoCondicion { get; private set; } = string.Empty;
    public string? NotasClinicas { get; private set; }
    public DateTimeOffset RegistradoEn { get; private set; }

    private RegistroOdontograma() { }

    internal static RegistroOdontograma Crear(
        Guid id,
        Guid pacienteId,
        Guid encuentroId,
        short codigoDienteFdi,
        SuperficieDental superficie,
        string codigoCondicion,
        string? notasClinicas)
    {
        if (!EsCodigoFdiValido(codigoDienteFdi))
            throw new ExcepcionDominio("FDI_INVALIDO", $"RN-04: El codigo dental FDI {codigoDienteFdi} no es valido.");

        if (string.IsNullOrWhiteSpace(codigoCondicion))
            throw new ExcepcionDominio("CONDICION_REQUERIDA", "El codigo de condicion dental es obligatorio.");

        return new RegistroOdontograma
        {
            Id = id,
            PacienteId = pacienteId,
            EncuentroId = encuentroId,
            CodigoDienteFdi = codigoDienteFdi,
            Superficie = superficie,
            CodigoCondicion = codigoCondicion.Trim().ToUpperInvariant(),
            NotasClinicas = notasClinicas?.Trim(),
            RegistradoEn = DateTimeOffset.UtcNow
        };
    }

    public static bool EsCodigoFdiValido(short codigo)
    {
        var cuadrante = codigo / 10;
        var diente = codigo % 10;
        return cuadrante switch
        {
            >= 1 and <= 4 => diente is >= 1 and <= 8,
            >= 5 and <= 8 => diente is >= 1 and <= 5,
            _ => false
        };
    }
}

public sealed class ConsentimientoInformado : EntidadBase
{
    public Guid PacienteId { get; private set; }
    public Guid EncuentroId { get; private set; }
    public string HashDocumento { get; private set; } = string.Empty;
    public string NombreFirmante { get; private set; } = string.Empty;
    public string ParentescoFirmante { get; private set; } = string.Empty;
    public DateTimeOffset FirmadoEn { get; private set; }

    private ConsentimientoInformado() { }

    internal static ConsentimientoInformado Crear(
        Guid id,
        Guid pacienteId,
        Guid encuentroId,
        string hashDocumento,
        string nombreFirmante,
        string parentescoFirmante)
    {
        if (string.IsNullOrWhiteSpace(hashDocumento))
            throw new ExcepcionDominio("HASH_CONSENTIMIENTO_REQUERIDO", "El hash del documento de consentimiento es obligatorio.");

        if (parentescoFirmante is not ("Paciente" or "TutorLegal"))
            throw new ExcepcionDominio("PARENTESCO_INVALIDO", "El parentesco del firmante debe ser Paciente o TutorLegal.");

        return new ConsentimientoInformado
        {
            Id = id,
            PacienteId = pacienteId,
            EncuentroId = encuentroId,
            HashDocumento = hashDocumento.Trim(),
            NombreFirmante = nombreFirmante.Trim(),
            ParentescoFirmante = parentescoFirmante,
            FirmadoEn = DateTimeOffset.UtcNow
        };
    }
}

public sealed class EncuentroClinico : RaizAgregado
{
    private readonly List<RegistroOdontograma> _registrosOdontograma = [];
    private readonly List<ConsentimientoInformado> _consentimientos = [];

    public Guid PacienteId { get; private set; }
    public Guid? CitaId { get; private set; }
    public Guid OdontologoId { get; private set; }
    public string NotaSubjetiva { get; private set; } = string.Empty;
    public string NotaObjetiva { get; private set; } = string.Empty;
    public string NotaEvaluacion { get; private set; } = string.Empty;
    public string NotaPlan { get; private set; } = string.Empty;
    public bool EstaFirmado { get; private set; }
    public DateTimeOffset? FirmadoEn { get; private set; }
    public string? HashFirma { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    public IReadOnlyCollection<RegistroOdontograma> RegistrosOdontograma => _registrosOdontograma.AsReadOnly();
    public IReadOnlyCollection<ConsentimientoInformado> Consentimientos => _consentimientos.AsReadOnly();

    private EncuentroClinico() { }

    public static EncuentroClinico Iniciar(
        Guid id,
        Guid pacienteId,
        Guid? citaId,
        Guid odontologoId,
        string notaSubjetiva,
        string notaObjetiva,
        string notaEvaluacion,
        string notaPlan)
    {
        return new EncuentroClinico
        {
            Id = id,
            PacienteId = pacienteId,
            CitaId = citaId,
            OdontologoId = odontologoId,
            NotaSubjetiva = notaSubjetiva,
            NotaObjetiva = notaObjetiva,
            NotaEvaluacion = notaEvaluacion,
            NotaPlan = notaPlan,
            EstaFirmado = false,
            CreadoEn = DateTimeOffset.UtcNow
        };
    }

    public RegistroOdontograma RegistrarHallazgoOdontograma(
        Guid registroId,
        short codigoDienteFdi,
        SuperficieDental superficie,
        string codigoCondicion,
        string? notasClinicas)
    {
        AsegurarNoFirmado();
        var registro = RegistroOdontograma.Crear(registroId, PacienteId, Id, codigoDienteFdi, superficie, codigoCondicion, notasClinicas);
        _registrosOdontograma.Add(registro);
        return registro;
    }

    public ConsentimientoInformado AdjuntarConsentimiento(
        Guid consentimientoId,
        string hashDocumento,
        string nombreFirmante,
        string parentescoFirmante)
    {
        AsegurarNoFirmado();
        var consentimiento = ConsentimientoInformado.Crear(consentimientoId, PacienteId, Id, hashDocumento, nombreFirmante, parentescoFirmante);
        _consentimientos.Add(consentimiento);
        return consentimiento;
    }

    public void Firmar(bool requiereConsentimientoInvasivo, string hashFirma)
    {
        AsegurarNoFirmado();

        if (requiereConsentimientoInvasivo && _consentimientos.Count == 0)
            throw new ExcepcionDominio("CONSENT_REQUIRED", "RN-02: Todo procedimiento invasivo exige consentimiento informado firmado.");

        if (string.IsNullOrWhiteSpace(hashFirma))
            throw new ExcepcionDominio("FIRMA_REQUERIDA", "El hash de firma digital es obligatorio.");

        EstaFirmado = true;
        FirmadoEn = DateTimeOffset.UtcNow;
        HashFirma = hashFirma;
        Version++;

        AgregarEvento(new EncuentroFirmadoEvento(Guid.NewGuid(), FirmadoEn.Value, Id, PacienteId));
    }

    private void AsegurarNoFirmado()
    {
        if (EstaFirmado)
            throw new ExcepcionDominio("ENCUENTRO_INMUTABLE", "RN-03: Un encuentro clinico firmado es estrictamente inmutable.");
    }
}
