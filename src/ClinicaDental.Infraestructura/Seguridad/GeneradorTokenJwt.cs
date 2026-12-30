using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Seguridad;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ClinicaDental.Infraestructura.Seguridad;

public sealed class GeneradorTokenJwt : IGeneradorTokenJwt
{
    private readonly OpcionesJwt _opciones;

    public GeneradorTokenJwt(IOptions<OpcionesJwt> opciones) => _opciones = opciones.Value;

    public ResultadoTokenJwt Generar(Usuario usuario, string rolCodigo)
    {
        var ahora = DateTimeOffset.UtcNow;
        var expira = ahora.AddMinutes(Math.Max(15, _opciones.ExpiracionMinutos));

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.Correo),
            new Claim(JwtRegisteredClaimNames.Name, usuario.NombreCompleto),
            new Claim(ClaimTypes.Role, rolCodigo),
            new Claim("rol", rolCodigo),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var claveBytes = Encoding.UTF8.GetBytes(_opciones.ClaveSecreta);
        var llave = new SymmetricSecurityKey(claveBytes);
        var credenciales = new SigningCredentials(llave, SecurityAlgorithms.HmacSha256);

        var descriptor = new JwtSecurityToken(
            issuer: _opciones.Emisor,
            audience: _opciones.Audiencia,
            claims: claims,
            notBefore: ahora.UtcDateTime,
            expires: expira.UtcDateTime,
            signingCredentials: credenciales);

        var token = new JwtSecurityTokenHandler().WriteToken(descriptor);
        return new ResultadoTokenJwt(token, expira, rolCodigo);
    }
}
