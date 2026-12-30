using System.Text;
using ClinicaDental.Api.Middleware;
using ClinicaDental.Aplicacion.Agenda;
using ClinicaDental.Aplicacion.Clinica;
using ClinicaDental.Aplicacion.Facturacion;
using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Aplicacion.Pacientes;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Aplicacion.Seguridad;
using ClinicaDental.Infraestructura.Notificaciones;
using ClinicaDental.Infraestructura.Persistencia;
using ClinicaDental.Infraestructura.Seguridad;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var origenesPermitidos = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>()
    ?? ["http://127.0.0.1:4173", "http://localhost:4173", "http://localhost:5173"];

builder.Services.AddCors(opts =>
{
    opts.AddPolicy("PortalClinico", politica =>
        politica.WithOrigins(origenesPermitidos)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var cadenaConexion = builder.Configuration.GetConnectionString("ClinicaDb")
    ?? "Host=localhost;Port=5432;Database=odontologia_erp;Username=clinica_admin;Password=cambiar_esta_clave_en_local";

builder.Services.AddDbContext<ClinicaDbContext>(opts => opts.UseNpgsql(cadenaConexion));
builder.Services.AddScoped<IUnidadDeTrabajo>(sp => sp.GetRequiredService<ClinicaDbContext>());

builder.Services.Configure<OpcionesWhatsApp>(builder.Configuration.GetSection(OpcionesWhatsApp.Seccion));
builder.Services.Configure<OpcionesCorreo>(builder.Configuration.GetSection(OpcionesCorreo.Seccion));
builder.Services.Configure<OpcionesJwt>(builder.Configuration.GetSection(OpcionesJwt.Seccion));

var opcionesJwt = builder.Configuration.GetSection(OpcionesJwt.Seccion).Get<OpcionesJwt>() ?? new OpcionesJwt();
var llaveJwt = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opcionesJwt.ClaveSecreta));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opts =>
    {
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = opcionesJwt.Emisor,
            ValidAudience = opcionesJwt.Audiencia,
            IssuerSigningKey = llaveJwt,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddScoped<IRepositorioUsuarios, RepositorioUsuariosPg>();
builder.Services.AddScoped<IRepositorioCodigosRecuperacion, RepositorioCodigosRecuperacionPg>();
builder.Services.AddScoped<IRepositorioOdontologos, RepositorioOdontologosPg>();
builder.Services.AddScoped<IRepositorioCorreos, RepositorioCorreosPg>();
builder.Services.AddScoped<IRepositorioPacientes, RepositorioPacientesPg>();
builder.Services.AddScoped<IRepositorioCitas, RepositorioCitasPg>();
builder.Services.AddScoped<IRepositorioEncuentros, RepositorioEncuentrosPg>();
builder.Services.AddScoped<IRepositorioFacturas, RepositorioFacturasPg>();
builder.Services.AddScoped<IRepositorioNotificaciones, RepositorioNotificacionesPg>();
builder.Services.AddScoped<IRepositorioAlertas, RepositorioAlertasPg>();

builder.Services.AddSingleton<IServicioCifrado, ServicioCifradoSha>();
builder.Services.AddSingleton<IHashContrasena, HashContrasenaPbkdf2>();
builder.Services.AddSingleton<IGeneradorTokenJwt, GeneradorTokenJwt>();
builder.Services.AddScoped<IServicioCorreoElectronico, ServicioCorreoSmtp>();
builder.Services.AddHttpClient<IServicioWhatsApp, ServicioWhatsAppCloudApi>();
builder.Services.AddScoped<IServicioAuditoria, ServicioAuditoriaLog>();

builder.Services.AddScoped<RegistrarUsuarioManejador>();
builder.Services.AddScoped<IniciarSesionManejador>();
builder.Services.AddScoped<SolicitarRecuperacionManejador>();
builder.Services.AddScoped<RestablecerContrasenaManejador>();
builder.Services.AddScoped<RegistrarPacienteManejador>();
builder.Services.AddScoped<ProgramarCitaManejador>();
builder.Services.AddScoped<FirmarEncuentroManejador>();
builder.Services.AddScoped<RegistrarPagoManejador>();
builder.Services.AddScoped<ProgramarRecordatoriosCitaManejador>();
builder.Services.AddScoped<ProcesarColaNotificacionesManejador>();
builder.Services.AddScoped<ProcesarRespuestaWhatsAppManejador>();

builder.Services.AddHostedService<WorkerRecordatoriosWhatsApp>();

var app = builder.Build();

app.UseMiddleware<CabecerasSeguridadMiddleware>();
app.UseMiddleware<ManejadorExcepcionesMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("PortalClinico");
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
