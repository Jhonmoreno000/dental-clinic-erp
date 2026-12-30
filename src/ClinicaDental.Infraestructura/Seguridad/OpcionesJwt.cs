namespace ClinicaDental.Infraestructura.Seguridad;

public sealed class OpcionesJwt
{
    public const string Seccion = "Jwt";

    public string Emisor { get; set; } = "ClinicaDental.Api";
    public string Audiencia { get; set; } = "ClinicaDental.Web";
    public string ClaveSecreta { get; set; } = "ClaveDesarrolloLocalClinicaOdontologia2026_CambiarEnProduccion!";
    public int ExpiracionMinutos { get; set; } = 480;
}
