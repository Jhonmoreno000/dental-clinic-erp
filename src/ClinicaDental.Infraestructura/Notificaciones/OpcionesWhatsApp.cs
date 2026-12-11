using System.Security.Cryptography;
using System.Text;

namespace ClinicaDental.Infraestructura.Notificaciones;

public sealed class OpcionesWhatsApp
{
    public const string Seccion = "WhatsApp";

    public bool UsarModoReal { get; set; }
    public string GraphApiVersion { get; set; } = "v21.0";
    public string PhoneNumberId { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public string VerifyToken { get; set; } = string.Empty;
    public string AppSecret { get; set; } = string.Empty;
}

public static class ValidadorFirmaMeta
{
    public static bool EsFirmaValida(string cuerpoCrudo, string? cabeceraFirma, string appSecret)
    {
        if (string.IsNullOrWhiteSpace(appSecret))
            return true;

        if (string.IsNullOrWhiteSpace(cabeceraFirma) || !cabeceraFirma.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
            return false;

        var firmaRecibida = cabeceraFirma["sha256=".Length..].Trim();
        var llave = Encoding.UTF8.GetBytes(appSecret);
        var datos = Encoding.UTF8.GetBytes(cuerpoCrudo);

        using var hmac = new HMACSHA256(llave);
        var hashCalculado = Convert.ToHexString(hmac.ComputeHash(datos)).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(hashCalculado),
            Encoding.ASCII.GetBytes(firmaRecibida.ToLowerInvariant()));
    }
}
