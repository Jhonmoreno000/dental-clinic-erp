using System.Security.Cryptography;
using ClinicaDental.Aplicacion.Puertos;

namespace ClinicaDental.Infraestructura.Seguridad;

public sealed class HashContrasenaPbkdf2 : IHashContrasena
{
    private const int TamanoSal = 16;
    private const int TamanoLlave = 32;
    private const int Iteraciones = 120_000;
    private const string Prefijo = "PBKDF2-SHA512";

    public string GenerarHash(string contrasenaPlana)
    {
        var sal = RandomNumberGenerator.GetBytes(TamanoSal);
        var llave = Rfc2898DeriveBytes.Pbkdf2(
            contrasenaPlana,
            sal,
            Iteraciones,
            HashAlgorithmName.SHA512,
            TamanoLlave);

        return $"{Prefijo}${Iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(llave)}";
    }

    public bool Verificar(string contrasenaPlana, string hashAlmacenado)
    {
        if (string.IsNullOrWhiteSpace(hashAlmacenado))
            return false;

        var partes = hashAlmacenado.Split('$');
        if (partes.Length != 4 || !string.Equals(partes[0], Prefijo, StringComparison.Ordinal))
            return false;

        if (!int.TryParse(partes[1], out var iteraciones) || iteraciones < 10_000)
            return false;

        try
        {
            var sal = Convert.FromBase64String(partes[2]);
            var llaveEsperada = Convert.FromBase64String(partes[3]);
            var llaveCalculada = Rfc2898DeriveBytes.Pbkdf2(
                contrasenaPlana,
                sal,
                iteraciones,
                HashAlgorithmName.SHA512,
                llaveEsperada.Length);

            return CryptographicOperations.FixedTimeEquals(llaveCalculada, llaveEsperada);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
