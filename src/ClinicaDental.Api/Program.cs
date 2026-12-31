using System.Text;
using System.Threading.RateLimiting;
using ClinicaDental.Api.Middleware;
using ClinicaDental.Aplicacion.Agenda;
using ClinicaDental.Aplicacion.Clinica;
using ClinicaDental.Aplicacion.Facturacion;
using ClinicaDental.Aplicacion.Notificaciones;
using ClinicaDental.Aplicacion.Pacientes;
using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Aplicacion.Seguridad;
using ClinicaDental.Dominio.Seguridad;
using ClinicaDental.Infraestructura.Notificaciones;
using ClinicaDental.Infraestructura.Persistencia;
using ClinicaDental.Infraestructura.Seguridad;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var origenesPermitidos = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>()
    ?? ["http://127.0.0.1:4173", "http://localhost:4173", "http://localhost:5173", "http://127.0.0.1:5173"];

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
builder.Services.Configure<OpcionesVerificacionHumana>(builder.Configuration.GetSection(OpcionesVerificacionHumana.Seccion));

builder.Services.AddRateLimiter(opts =>
{
    opts.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opts.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsync(
            "{\"codigo\":\"RATE_LIMIT\",\"mensaje\":\"Demasiadas solicitudes en poco tiempo. Espera un minuto e intenta nuevamente.\"}",
            ct);
    };
    opts.AddPolicy("anti-bot-publico", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var opcionesJwt = builder.Configuration.GetSection(OpcionesJwt.Seccion).Get<OpcionesJwt>() ?? new OpcionesJwt();
if (!builder.Environment.IsDevelopment())
{
    if (string.IsNullOrWhiteSpace(opcionesJwt.ClaveSecreta)
        || opcionesJwt.ClaveSecreta.Length < 32
        || opcionesJwt.ClaveSecreta.Contains("CambiarEnProduccion", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "Jwt:ClaveSecreta debe configurarse mediante entorno con al menos 32 caracteres aleatorios en produccion.");
    }

    if (string.IsNullOrWhiteSpace(builder.Configuration["Seguridad:ClaveCifradoBase64"]))
    {
        throw new InvalidOperationException(
            "Seguridad:ClaveCifradoBase64 (32 bytes en Base64) es obligatoria en produccion.");
    }
}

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
builder.Services.AddScoped<IRepositorioVerificacionesCita, RepositorioVerificacionesCitaPg>();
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
builder.Services.AddHttpClient<IServicioVerificacionHumana, ServicioVerificacionHumanaHmac>();
builder.Services.AddScoped<IServicioCorreoElectronico, ServicioCorreoSmtp>();
builder.Services.AddHttpClient<IServicioWhatsApp, ServicioWhatsAppCloudApi>();
builder.Services.AddScoped<IServicioAuditoria, ServicioAuditoriaPg>();

builder.Services.AddScoped<RegistrarUsuarioManejador>();
builder.Services.AddScoped<IniciarSesionManejador>();
builder.Services.AddScoped<SolicitarRecuperacionManejador>();
builder.Services.AddScoped<RestablecerContrasenaManejador>();
builder.Services.AddScoped<RegistrarPacienteManejador>();
builder.Services.AddScoped<ProgramarCitaManejador>();
builder.Services.AddScoped<SolicitarVerificacionCitaManejador>();
builder.Services.AddScoped<ConfirmarYReservarCitaPacienteManejador>();
builder.Services.AddScoped<LiberarCitasNoConfirmadasManejador>();
builder.Services.AddScoped<FirmarEncuentroManejador>();
builder.Services.AddScoped<RegistrarPagoManejador>();
builder.Services.AddScoped<ProgramarRecordatoriosCitaManejador>();
builder.Services.AddScoped<ProcesarColaNotificacionesManejador>();
builder.Services.AddScoped<ProcesarRespuestaWhatsAppManejador>();

builder.Services.AddHostedService<WorkerRecordatoriosWhatsApp>();

var app = builder.Build();

// Bootstrap opcional de administrador inicial via variables de entorno seguras.
var adminCorreo = app.Configuration["Bootstrap:AdminCorreo"];
var adminClave = app.Configuration["Bootstrap:AdminContrasena"];
if (!string.IsNullOrWhiteSpace(adminCorreo) && !string.IsNullOrWhiteSpace(adminClave) && adminClave.Length >= 8)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ClinicaDbContext>();
    var usuarios = scope.ServiceProvider.GetRequiredService<IRepositorioUsuarios>();
    var hasher = scope.ServiceProvider.GetRequiredService<IHashContrasena>();
    var correoNorm = adminCorreo.Trim().ToLowerInvariant();
    if (!await usuarios.ExisteCorreoAsync(correoNorm))
    {
        var admin = Usuario.Crear(Guid.NewGuid(), correoNorm, "Administrador de Clínica", hasher.GenerarHash(adminClave));
        await usuarios.AgregarAsync(admin, "ADMIN");
        await db.SaveChangesAsync();
    }
}

app.UseMiddleware<CabecerasSeguridadMiddleware>();
app.UseMiddleware<ManejadorExcepcionesMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("PortalClinico");
app.UseRateLimiter();
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
