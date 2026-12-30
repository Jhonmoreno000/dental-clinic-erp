using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Dominio.Comun;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Dominio.Seguridad;

namespace ClinicaDental.Dominio.Pruebas;

public sealed class PlantillasCorreoSeguridadPruebas
{
    [Fact]
    public void ConstruirCorreosCita_ConCargaXssEnNombreYProcedimiento_DebeEscaparHtml()
    {
        var datos = new DatosCorreoCita(
            Guid.NewGuid(),
            "<script>alert('pac')</script>",
            "paciente@correo.co",
            "+573001112233",
            "Dra. <b>Valencia</b>",
            "dra.valencia@consultorioodontologia.co",
            "Rehabilitacion Oral",
            "<img src=x onerror=alert(1)>",
            450000m,
            DateTimeOffset.UtcNow.AddDays(1),
            DateTimeOffset.UtcNow.AddDays(1).AddMinutes(45),
            "Operatorio 1");

        var correoPaciente = PlantillasCorreoCita.ConstruirConfirmacionPaciente(datos);
        var correoOdontologo = PlantillasCorreoCita.ConstruirNotificacionOdontologo(datos);

        Assert.DoesNotContain("<script>", correoPaciente.CuerpoHtml);
        Assert.DoesNotContain("<img ", correoPaciente.CuerpoHtml);
        Assert.Contains("&lt;script&gt;", correoPaciente.CuerpoHtml);

        Assert.DoesNotContain("<script>", correoOdontologo.CuerpoHtml);
        Assert.DoesNotContain("<img ", correoOdontologo.CuerpoHtml);
        Assert.Contains("&lt;img src=x onerror=alert(1)&gt;", correoOdontologo.CuerpoHtml);
    }

    [Fact]
    public void CodigoRecuperacion_ExpiradoOUsado_NoDebeSerValido()
    {
        var ahora = DateTimeOffset.UtcNow;
        var codigo = CodigoRecuperacion.Crear(Guid.NewGuid(), Guid.NewGuid(), "hash-esperado", ahora, minutosValidez: 15);

        Assert.True(codigo.EsValido("hash-esperado", ahora.AddMinutes(10)));
        Assert.False(codigo.EsValido("hash-esperado", ahora.AddMinutes(16)));

        codigo.MarcarUsado();
        Assert.False(codigo.EsValido("hash-esperado", ahora.AddMinutes(5)));
    }

    [Fact]
    public void RegistroCorreo_CorreoDestinoInvalido_DebeLanzarExcepcionDominio()
    {
        var ex = Assert.Throws<ExcepcionDominio>(() =>
            RegistroCorreo.Registrar(
                Guid.NewGuid(),
                null,
                TipoDestinatarioCorreo.Paciente,
                "correo-sin-arroba",
                "Confirmacion",
                EstadoEnvioCorreo.Enviado));

        Assert.Equal("CORREO_DESTINO_INVALIDO", ex.Codigo);
    }
}
