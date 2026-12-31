using System.Security.Cryptography;
using System.Text;
using ClinicaDental.Dominio.Comun;

namespace ClinicaDental.Dominio.Seguridad;

public sealed class VerificacionCita
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Correo { get; private set; } = string.Empty;
    public string? Telefono { get; private set; }
    public string CodigoHash { get; private set; } = string.Empty;
    public int Intentos { get; private set; }
    public int MaxIntentos { get; private set; } = 5;
    public bool Usado { get; private set; }
    public DateTimeOffset ExpiraEn { get; private set; }
    public string? IpOrigen { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    public bool EstaBloqueada => Intentos >= MaxIntentos;

    private VerificacionCita() { }

    public static VerificacionCita Crear(
        Guid id,
        Guid usuarioId,
        string correo,
        string? telefono,
        string codigoHash,
        DateTimeOffset ahora,
        int minutosValidez = 10,
        string? ipOrigen = null,
        int maxIntentos = 5)
    {
        if (usuarioId == Guid.Empty)
            throw new ExcepcionDominio("USUARIO_REQUERIDO", "El usuario es obligatorio para emitir la verificacion de cita.");

        if (string.IsNullOrWhiteSpace(correo) || !correo.Contains('@'))
            throw new ExcepcionDominio("CORREO_INVALIDO", "Debe especificar un correo electronico valido.");

        if (string.IsNullOrWhiteSpace(codigoHash) || codigoHash.Length != 64)
            throw new ExcepcionDominio("HASH_OTP_INVALIDO", "El hash del codigo de verificacion no es valido.");

        return new VerificacionCita
        {
            Id = id,
            UsuarioId = usuarioId,
            Correo = correo.Trim().ToLowerInvariant(),
            Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim(),
            CodigoHash = codigoHash,
            Intentos = 0,
            MaxIntentos = Math.Clamp(maxIntentos, 3, 10),
            Usado = false,
            ExpiraEn = ahora.AddMinutes(Math.Clamp(minutosValidez, 3, 30)),
            IpOrigen = string.IsNullOrWhiteSpace(ipOrigen) ? null : ipOrigen.Trim(),
            CreadoEn = ahora
        };
    }

    public bool EsValida(string codigoHash, DateTimeOffset ahora)
    {
        if (Usado || EstaBloqueada || ahora > ExpiraEn)
            return false;

        if (string.IsNullOrWhiteSpace(codigoHash) || codigoHash.Length != CodigoHash.Length)
            return false;

        var esperado = Encoding.UTF8.GetBytes(CodigoHash);
        var recibido = Encoding.UTF8.GetBytes(codigoHash);
        return CryptographicOperations.FixedTimeEquals(esperado, recibido);
    }

    public void RegistrarIntentoFallido()
    {
        if (!Usado && Intentos < MaxIntentos)
            Intentos++;
    }

    public void MarcarUsada()
    {
        Usado = true;
    }
}
