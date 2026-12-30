namespace ClinicaDental.Infraestructura.Notificaciones;

public sealed class OpcionesCorreo
{
    public const string Seccion = "Correo";

    public bool UsarModoReal { get; set; }
    public string ServidorSmtp { get; set; } = "smtp.gmail.com";
    public int Puerto { get; set; } = 587;
    public bool UsarStartTls { get; set; } = true;
    public string UsuarioSmtp { get; set; } = string.Empty;
    public string ContrasenaSmtp { get; set; } = string.Empty;
    public string CorreoRemitente { get; set; } = "citas@consultorioodontologia.co";
    public string NombreRemitente { get; set; } = "Consultorio de Odontologia";
    public string DirectorioSalidaLocal { get; set; } = "correos_salida";
}
