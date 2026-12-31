using System.Security.Cryptography;
using System.Text;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ClinicaDental.Infraestructura.Seguridad;

public sealed class ServicioCifradoSha : IServicioCifrado
{
    private static readonly byte[] Prefijo = "AG1"u8.ToArray();
    private const int TamanoNonce = 12;
    private const int TamanoTag = 16;

    private readonly byte[] _clave;

    public ServicioCifradoSha(byte[] clave)
    {
        if (clave.Length != 32)
            throw new ArgumentException("La clave AES-256-GCM debe tener exactamente 32 bytes.", nameof(clave));
        _clave = clave;
    }

    public ServicioCifradoSha(IConfiguration configuracion, IHostEnvironment entorno)
    {
        var claveBase64 = configuracion["Seguridad:ClaveCifradoBase64"];
        if (!string.IsNullOrWhiteSpace(claveBase64))
        {
            var bytes = Convert.FromBase64String(claveBase64.Trim());
            if (bytes.Length != 32)
                throw new InvalidOperationException("Seguridad:ClaveCifradoBase64 debe decodificar exactamente a 32 bytes (256 bits).");
            _clave = bytes;
            return;
        }

        if (!entorno.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Seguridad:ClaveCifradoBase64 es obligatoria fuera de Development para cifrar datos clinicos con AES-256-GCM.");
        }

        var semillaLocal = configuracion["Jwt:ClaveSecreta"] ?? "DesarrolloLocalClinicaOdontologia2026";
        _clave = SHA256.HashData(Encoding.UTF8.GetBytes($"AES256GCM::{semillaLocal}"));
    }

    public string CalcularHashSha256(string valorPlano)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(valorPlano));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public byte[] Cifrar(string valorPlano)
    {
        var planoBytes = Encoding.UTF8.GetBytes(valorPlano);
        var nonce = RandomNumberGenerator.GetBytes(TamanoNonce);
        var tag = new byte[TamanoTag];
        var cifrado = new byte[planoBytes.Length];

        using var aes = new AesGcm(_clave, TamanoTag);
        aes.Encrypt(nonce, planoBytes, cifrado, tag);

        var salida = new byte[Prefijo.Length + TamanoNonce + TamanoTag + cifrado.Length];
        Buffer.BlockCopy(Prefijo, 0, salida, 0, Prefijo.Length);
        Buffer.BlockCopy(nonce, 0, salida, Prefijo.Length, TamanoNonce);
        Buffer.BlockCopy(tag, 0, salida, Prefijo.Length + TamanoNonce, TamanoTag);
        Buffer.BlockCopy(cifrado, 0, salida, Prefijo.Length + TamanoNonce + TamanoTag, cifrado.Length);
        return salida;
    }

    public string Descifrar(byte[] valorCifrado)
    {
        if (valorCifrado.Length == 0) return string.Empty;

        var tienePrefijo = valorCifrado.Length >= Prefijo.Length + TamanoNonce + TamanoTag
            && valorCifrado[0] == Prefijo[0]
            && valorCifrado[1] == Prefijo[1]
            && valorCifrado[2] == Prefijo[2];

        if (!tienePrefijo)
        {
            // Compatibilidad de lectura para filas historicas previas al cifrado AES-256-GCM.
            return Encoding.UTF8.GetString(valorCifrado);
        }

        var nonce = valorCifrado.AsSpan(Prefijo.Length, TamanoNonce);
        var tag = valorCifrado.AsSpan(Prefijo.Length + TamanoNonce, TamanoTag);
        var cifrado = valorCifrado.AsSpan(Prefijo.Length + TamanoNonce + TamanoTag);
        var plano = new byte[cifrado.Length];

        using var aes = new AesGcm(_clave, TamanoTag);
        aes.Decrypt(nonce, cifrado, tag, plano);
        return Encoding.UTF8.GetString(plano);
    }
}

public sealed class ServicioAuditoriaPg : IServicioAuditoria
{
    private readonly ClinicaDbContext _db;
    private readonly IServicioCifrado _cifrado;
    private readonly ILogger<ServicioAuditoriaPg> _logger;

    public ServicioAuditoriaPg(
        ClinicaDbContext db,
        IServicioCifrado cifrado,
        ILogger<ServicioAuditoriaPg> logger)
    {
        _db = db;
        _cifrado = cifrado;
        _logger = logger;
    }

    public async Task RegistrarAsync(
        string accion,
        string tipoRecurso,
        string recursoId,
        string? detalleJson = null,
        CancellationToken cancellationToken = default)
    {
        var ocurrido = DateTimeOffset.UtcNow;
        var hashAnterior = new string('0', 64);

        try
        {
            var ultimo = await _db.RegistrosAuditoria
                .OrderByDescending(r => r.OcurridoEnUtc)
                .Select(r => r.HashEntrada)
                .FirstOrDefaultAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(ultimo))
                hashAnterior = ultimo;

            var cargaHash = $"{hashAnterior}|{ocurrido:O}|{accion}|{tipoRecurso}|{recursoId}|{detalleJson ?? ""}";
            var hashEntrada = _cifrado.CalcularHashSha256(cargaHash);

            var registro = new RegistroAuditoriaPg
            {
                EventoId = Guid.NewGuid(),
                OcurridoEnUtc = ocurrido,
                UsuarioActorId = null,
                RolActor = "API",
                Accion = accion.Length > 32 ? accion[..32] : accion,
                TipoRecurso = tipoRecurso.Length > 64 ? tipoRecurso[..64] : tipoRecurso,
                RecursoId = recursoId.Length > 64 ? recursoId[..64] : recursoId,
                DiferenciaJson = string.IsNullOrWhiteSpace(detalleJson) ? null : detalleJson,
                HashAnterior = hashAnterior,
                HashEntrada = hashEntrada
            };

            await _db.RegistrosAuditoria.AddAsync(registro, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No fue posible persistir auditoria para {Accion} {TipoRecurso} {RecursoId}", accion, tipoRecurso, recursoId);
        }
    }
}
