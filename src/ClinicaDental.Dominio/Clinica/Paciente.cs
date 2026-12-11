using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Clinica;

public enum SexoBiologico
{
    Femenino,
    Masculino,
    Intersexual,
    NoEspecificado
}

public sealed class Paciente : RaizAgregado
{
    public string DocumentoIdentidadHash { get; private set; } = string.Empty;
    public byte[] DocumentoIdentidadCifrado { get; private set; } = [];
    public string Nombres { get; private set; } = string.Empty;
    public string Apellidos { get; private set; } = string.Empty;
    public DateOnly FechaNacimiento { get; private set; }
    public SexoBiologico SexoBiologico { get; private set; }
    public byte[] TelefonoCifrado { get; private set; } = [];
    public byte[]? CorreoCifrado { get; private set; }
    public string? NombreAcudiente { get; private set; }
    public byte[]? TelefonoAcudienteCifrado { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset ActualizadoEn { get; private set; }

    private Paciente() { }

    public static Paciente Registrar(
        Guid id,
        string documentoIdentidadHash,
        byte[] documentoIdentidadCifrado,
        string nombres,
        string apellidos,
        DateOnly fechaNacimiento,
        SexoBiologico sexoBiologico,
        byte[] telefonoCifrado,
        byte[]? correoCifrado,
        string? nombreAcudiente,
        byte[]? telefonoAcudienteCifrado,
        DateOnly fechaActual)
    {
        if (string.IsNullOrWhiteSpace(documentoIdentidadHash))
            throw new ExcepcionDominio("DOCUMENTO_REQUERIDO", "El hash del documento de identidad es obligatorio.");

        if (string.IsNullOrWhiteSpace(nombres) || string.IsNullOrWhiteSpace(apellidos))
            throw new ExcepcionDominio("NOMBRE_REQUERIDO", "Nombres y apellidos son obligatorios.");

        var edad = CalcularEdad(fechaNacimiento, fechaActual);
        if (edad < 18 && (string.IsNullOrWhiteSpace(nombreAcudiente) || telefonoAcudienteCifrado is null || telefonoAcudienteCifrado.Length == 0))
        {
            throw new ExcepcionDominio(
                "ACUDIENTE_REQUERIDO",
                "RN-01: Todo paciente menor de edad requiere nombre y telefono del acudiente legal.");
        }

        var ahora = DateTimeOffset.UtcNow;
        return new Paciente
        {
            Id = id,
            DocumentoIdentidadHash = documentoIdentidadHash,
            DocumentoIdentidadCifrado = documentoIdentidadCifrado,
            Nombres = nombres.Trim(),
            Apellidos = apellidos.Trim(),
            FechaNacimiento = fechaNacimiento,
            SexoBiologico = sexoBiologico,
            TelefonoCifrado = telefonoCifrado,
            CorreoCifrado = correoCifrado,
            NombreAcudiente = nombreAcudiente?.Trim(),
            TelefonoAcudienteCifrado = telefonoAcudienteCifrado,
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };
    }

    private static int CalcularEdad(DateOnly fechaNacimiento, DateOnly fechaReferencia)
    {
        var edad = fechaReferencia.Year - fechaNacimiento.Year;
        if (fechaNacimiento > fechaReferencia.AddYears(-edad))
            edad--;
        return edad;
    }
}
