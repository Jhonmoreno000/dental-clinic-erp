using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Seguridad;

public sealed class Usuario : RaizAgregado
{
    public const int MaximoIntentosFallidos = 5;

    public string Correo { get; private set; } = string.Empty;
    public string NombreCompleto { get; private set; } = string.Empty;
    public string ContrasenaHash { get; private set; } = string.Empty;
    public string? TelefonoWhatsapp { get; private set; }
    public bool MfaHabilitado { get; private set; }
    public bool Activo { get; private set; } = true;
    public short IntentosFallidos { get; private set; }
    public DateTimeOffset? BloqueadoHasta { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    private Usuario() { }

    public static Usuario Crear(
        Guid id,
        string correo,
        string nombreCompleto,
        string contrasenaHash,
        string? telefonoWhatsapp = null)
    {
        if (string.IsNullOrWhiteSpace(correo) || !correo.Contains('@') || !correo.Contains('.'))
            throw new ExcepcionDominio("CORREO_INVALIDO", "Debe proporcionar un correo electronico valido.");

        if (string.IsNullOrWhiteSpace(nombreCompleto) || nombreCompleto.Trim().Length < 3)
            throw new ExcepcionDominio("NOMBRE_INVALIDO", "El nombre completo debe tener al menos 3 caracteres.");

        if (string.IsNullOrWhiteSpace(contrasenaHash))
            throw new ExcepcionDominio("HASH_REQUERIDO", "El hash de contrasena es obligatorio.");

        return new Usuario
        {
            Id = id,
            Correo = correo.Trim().ToLowerInvariant(),
            NombreCompleto = nombreCompleto.Trim(),
            ContrasenaHash = contrasenaHash,
            TelefonoWhatsapp = string.IsNullOrWhiteSpace(telefonoWhatsapp) ? null : telefonoWhatsapp.Trim(),
            Activo = true,
            IntentosFallidos = 0,
            CreadoEn = DateTimeOffset.UtcNow
        };
    }

    public bool EstaBloqueado(DateTimeOffset ahoraUtc)
        => BloqueadoHasta.HasValue && BloqueadoHasta.Value > ahoraUtc;

    public void RegistrarIntentoFallido(DateTimeOffset ahoraUtc)
    {
        IntentosFallidos++;
        if (IntentosFallidos >= MaximoIntentosFallidos)
        {
            BloqueadoHasta = ahoraUtc.AddMinutes(15);
        }
        Version++;
    }

    public void RegistrarAccesoExitoso()
    {
        IntentosFallidos = 0;
        BloqueadoHasta = null;
        Version++;
    }

    public void ActualizarContrasena(string nuevoHash)
    {
        if (string.IsNullOrWhiteSpace(nuevoHash))
            throw new ExcepcionDominio("HASH_REQUERIDO", "El nuevo hash de contrasena no puede estar vacio.");

        ContrasenaHash = nuevoHash;
        IntentosFallidos = 0;
        BloqueadoHasta = null;
        Version++;
    }
}

public sealed class CodigoRecuperacion : EntidadBase
{
    public Guid UsuarioId { get; private set; }
    public string CodigoHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiraEn { get; private set; }
    public bool Usado { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    private CodigoRecuperacion() { }

    public static CodigoRecuperacion Crear(
        Guid id,
        Guid usuarioId,
        string codigoHash,
        DateTimeOffset ahoraUtc,
        int minutosValidez = 15)
    {
        if (string.IsNullOrWhiteSpace(codigoHash))
            throw new ExcepcionDominio("CODIGO_HASH_REQUERIDO", "El hash del codigo de recuperacion es obligatorio.");

        return new CodigoRecuperacion
        {
            Id = id,
            UsuarioId = usuarioId,
            CodigoHash = codigoHash,
            ExpiraEn = ahoraUtc.AddMinutes(minutosValidez),
            Usado = false,
            CreadoEn = ahoraUtc
        };
    }

    public bool EsValido(string codigoHash, DateTimeOffset ahoraUtc)
        => !Usado
           && ExpiraEn >= ahoraUtc
           && string.Equals(CodigoHash, codigoHash, StringComparison.OrdinalIgnoreCase);

    public void MarcarUsado()
    {
        if (Usado)
            throw new ExcepcionDominio("CODIGO_YA_USADO", "El codigo de recuperacion ya fue utilizado.");
        Usado = true;
    }
}
