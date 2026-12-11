using ClinicaDental.Api.Middleware;
using ClinicaDental.Aplicacion.Agenda;
using ClinicaDental.Aplicacion.Clinica;
using ClinicaDental.Aplicacion.Facturacion;
using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Aplicacion.Pacientes;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Infraestructura.Notificaciones;
using ClinicaDental.Infraestructura.Persistencia;
using ClinicaDental.Infraestructura.Seguridad;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var cadenaConexion = builder.Configuration.GetConnectionString("ClinicaDb")
    ?? "Host=localhost;Port=5432;Database=odontologia_erp;Username=clinica_admin;Password=cambiar_esta_clave_en_local";

builder.Services.AddDbContext<ClinicaDbContext>(opts => opts.UseNpgsql(cadenaConexion));
builder.Services.AddScoped<IUnidadDeTrabajo>(sp => sp.GetRequiredService<ClinicaDbContext>());

builder.Services.AddScoped<IRepositorioPacientes, RepositorioPacientesPg>();
builder.Services.AddScoped<IRepositorioCitas, RepositorioCitasPg>();
builder.Services.Configure<OpcionesWhatsApp>(
    builder.Configuration.GetSection(OpcionesWhatsApp.Seccion));

builder.Services.AddScoped<IRepositorioEncuentros, RepositorioEncuentrosPg>();
builder.Services.AddScoped<IRepositorioFacturas, RepositorioFacturasPg>();
builder.Services.AddScoped<IRepositorioNotificaciones, RepositorioNotificacionesPg>();
builder.Services.AddScoped<IRepositorioAlertas, RepositorioAlertasPg>();
builder.Services.AddSingleton<IServicioCifrado, ServicioCifradoSha>();
builder.Services.AddHttpClient<IServicioWhatsApp, ServicioWhatsAppCloudApi>();
builder.Services.AddScoped<IServicioAuditoria, ServicioAuditoriaLog>();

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

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
