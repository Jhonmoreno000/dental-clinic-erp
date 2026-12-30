using ClinicaDental.Aplicacion.Puertos;
using ClinicaDental.Dominio.Agenda;
using ClinicaDental.Dominio.Clinica;
using ClinicaDental.Dominio.Facturacion;
using ClinicaDental.Dominio.Notificaciones;
using ClinicaDental.Dominio.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infraestructura.Persistencia;

public sealed class ClinicaDbContext : DbContext, IUnidadDeTrabajo
{
    public ClinicaDbContext(DbContextOptions<ClinicaDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<RolPg> Roles => Set<RolPg>();
    public DbSet<UsuarioRolPg> UsuariosRoles => Set<UsuarioRolPg>();
    public DbSet<CodigoRecuperacion> CodigosRecuperacion => Set<CodigoRecuperacion>();
    public DbSet<OdontologoPg> Odontologos => Set<OdontologoPg>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<EncuentroClinico> EncuentrosClinicos => Set<EncuentroClinico>();
    public DbSet<Factura> Facturas => Set<Factura>();
    public DbSet<NotificacionCita> Notificaciones => Set<NotificacionCita>();
    public DbSet<AlertaOperativa> AlertasOperativas => Set<AlertaOperativa>();
    public DbSet<RegistroCorreo> RegistrosCorreo => Set<RegistroCorreo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(e =>
        {
            e.ToTable("usuarios", "seguridad");
            e.HasKey(u => u.Id);
            e.Property(u => u.Id).HasColumnName("id");
            e.Property(u => u.Correo).HasColumnName("correo").HasMaxLength(255);
            e.Property(u => u.NombreCompleto).HasColumnName("nombre_completo").HasMaxLength(160);
            e.Property(u => u.ContrasenaHash).HasColumnName("contrasena_hash");
            e.Property(u => u.TelefonoWhatsapp).HasColumnName("telefono_whatsapp").HasMaxLength(32);
            e.Property(u => u.MfaHabilitado).HasColumnName("mfa_habilitado");
            e.Property(u => u.Activo).HasColumnName("activo");
            e.Property(u => u.IntentosFallidos).HasColumnName("intentos_fallidos");
            e.Property(u => u.BloqueadoHasta).HasColumnName("bloqueado_hasta");
            e.Property(u => u.CreadoEn).HasColumnName("creado_en");
            e.Property(u => u.Version).HasColumnName("version").IsConcurrencyToken();
            e.Ignore(u => u.EventosDominio);
        });

        modelBuilder.Entity<RolPg>(e =>
        {
            e.ToTable("roles", "seguridad");
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).HasColumnName("id");
            e.Property(r => r.Codigo).HasColumnName("codigo").HasMaxLength(32);
            e.Property(r => r.Nombre).HasColumnName("nombre").HasMaxLength(64);
        });

        modelBuilder.Entity<UsuarioRolPg>(e =>
        {
            e.ToTable("usuarios_roles", "seguridad");
            e.HasKey(ur => new { ur.UsuarioId, ur.RolId });
            e.Property(ur => ur.UsuarioId).HasColumnName("usuario_id");
            e.Property(ur => ur.RolId).HasColumnName("rol_id");
            e.Property(ur => ur.AsignadoEn).HasColumnName("asignado_en");
        });

        modelBuilder.Entity<CodigoRecuperacion>(e =>
        {
            e.ToTable("codigos_recuperacion", "seguridad");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasColumnName("id");
            e.Property(c => c.UsuarioId).HasColumnName("usuario_id");
            e.Property(c => c.CodigoHash).HasColumnName("codigo_hash").HasMaxLength(64);
            e.Property(c => c.ExpiraEn).HasColumnName("expira_en");
            e.Property(c => c.Usado).HasColumnName("usado");
            e.Property(c => c.CreadoEn).HasColumnName("creado_en");
        });

        modelBuilder.Entity<OdontologoPg>(e =>
        {
            e.ToTable("odontologos", "agenda");
            e.HasKey(o => o.Id);
            e.Property(o => o.Id).HasColumnName("id");
            e.Property(o => o.UsuarioId).HasColumnName("usuario_id");
            e.Property(o => o.RegistroProfesional).HasColumnName("registro_profesional").HasMaxLength(64);
            e.Property(o => o.Especialidad).HasColumnName("especialidad").HasMaxLength(64);
            e.Property(o => o.Activo).HasColumnName("activo");
        });
        modelBuilder.Entity<Paciente>(e =>
        {
            e.ToTable("pacientes", "clinica");
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).HasColumnName("id");
            e.Property(p => p.DocumentoIdentidadHash).HasColumnName("documento_identidad_hash").HasMaxLength(64);
            e.Property(p => p.DocumentoIdentidadCifrado).HasColumnName("documento_identidad_cifrado");
            e.Property(p => p.Nombres).HasColumnName("nombres").HasMaxLength(100);
            e.Property(p => p.Apellidos).HasColumnName("apellidos").HasMaxLength(100);
            e.Property(p => p.FechaNacimiento).HasColumnName("fecha_nacimiento");
            e.Property(p => p.SexoBiologico).HasColumnName("sexo_biologico").HasConversion<string>();
            e.Property(p => p.TelefonoCifrado).HasColumnName("telefono_cifrado");
            e.Property(p => p.CorreoCifrado).HasColumnName("correo_cifrado");
            e.Property(p => p.NombreAcudiente).HasColumnName("nombre_acudiente").HasMaxLength(200);
            e.Property(p => p.TelefonoAcudienteCifrado).HasColumnName("telefono_acudiente_cifrado");
            e.Property(p => p.CreadoEn).HasColumnName("creado_en");
            e.Property(p => p.ActualizadoEn).HasColumnName("actualizado_en");
            e.Property(p => p.Version).HasColumnName("version").IsConcurrencyToken();
            e.Ignore(p => p.EventosDominio);
        });

        modelBuilder.Entity<Cita>(e =>
        {
            e.ToTable("citas", "agenda");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasColumnName("id");
            e.Property(c => c.PacienteId).HasColumnName("paciente_id");
            e.Property(c => c.OdontologoId).HasColumnName("odontologo_id");
            e.Property(c => c.OperatorioId).HasColumnName("operatorio_id");
            e.Property(c => c.FechaInicio).HasColumnName("fecha_inicio");
            e.Property(c => c.FechaFin).HasColumnName("fecha_fin");
            e.Property(c => c.Procedimiento).HasColumnName("procedimiento").HasMaxLength(160);
            e.Property(c => c.ValorConsulta).HasColumnName("valor_consulta");
            e.Property(c => c.NombrePaciente).HasColumnName("nombre_paciente").HasMaxLength(200);
            e.Property(c => c.CorreoPaciente).HasColumnName("correo_paciente").HasMaxLength(255);
            e.Property(c => c.NombreOdontologo).HasColumnName("nombre_odontologo").HasMaxLength(200);
            e.Property(c => c.CorreoOdontologo).HasColumnName("correo_odontologo").HasMaxLength(255);
            e.Property(c => c.Estado).HasColumnName("estado").HasConversion<string>();
            e.Property(c => c.MotivoCancelacion).HasColumnName("motivo_cancelacion").HasMaxLength(255);
            e.Property(c => c.CreadoEn).HasColumnName("creado_en");
            e.Property(c => c.Version).HasColumnName("version").IsConcurrencyToken();
            e.Ignore(c => c.EventosDominio);
        });

        modelBuilder.Entity<EncuentroClinico>(e =>
        {
            e.ToTable("encuentros_clinicos", "clinica");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PacienteId).HasColumnName("paciente_id");
            e.Property(x => x.CitaId).HasColumnName("cita_id");
            e.Property(x => x.OdontologoId).HasColumnName("odontologo_id");
            e.Property(x => x.NotaSubjetiva).HasColumnName("nota_subjetiva");
            e.Property(x => x.NotaObjetiva).HasColumnName("nota_objetiva");
            e.Property(x => x.NotaEvaluacion).HasColumnName("nota_evaluacion");
            e.Property(x => x.NotaPlan).HasColumnName("nota_plan");
            e.Property(x => x.EstaFirmado).HasColumnName("esta_firmado");
            e.Property(x => x.FirmadoEn).HasColumnName("firmado_en");
            e.Property(x => x.HashFirma).HasColumnName("hash_firma").HasMaxLength(64);
            e.Property(x => x.CreadoEn).HasColumnName("creado_en");
            e.Ignore(x => x.Version);
            e.Ignore(x => x.EventosDominio);
            e.Ignore(x => x.RegistrosOdontograma);
            e.Ignore(x => x.Consentimientos);
        });

        modelBuilder.Entity<Factura>(e =>
        {
            e.ToTable("facturas", "facturacion");
            e.HasKey(f => f.Id);
            e.Property(f => f.Id).HasColumnName("id");
            e.Property(f => f.NumeroFactura).HasColumnName("numero_factura").HasMaxLength(32);
            e.Property(f => f.PacienteId).HasColumnName("paciente_id");
            e.Property(f => f.Estado).HasColumnName("estado").HasConversion<string>();
            e.Property(f => f.Subtotal).HasColumnName("subtotal");
            e.Property(f => f.Impuestos).HasColumnName("impuestos");
            e.Property(f => f.Total).HasColumnName("total");
            e.Property(f => f.MontoPagado).HasColumnName("monto_pagado");
            e.Property(f => f.EmitidaEn).HasColumnName("emitida_en");
            e.Property(f => f.Version).HasColumnName("version").IsConcurrencyToken();
            e.Ignore(f => f.EventosDominio);
            e.Ignore(f => f.Lineas);
            e.Ignore(f => f.Pagos);
        });

        modelBuilder.Entity<NotificacionCita>(e =>
        {
            e.ToTable("cola_notificaciones", "agenda");
            e.HasKey(n => n.Id);
            e.Property(n => n.Id).HasColumnName("id");
            e.Property(n => n.CitaId).HasColumnName("cita_id");
            e.Property(n => n.PacienteId).HasColumnName("paciente_id");
            e.Property(n => n.TipoAutomatizacion).HasColumnName("tipo_automatizacion").HasConversion<string>();
            e.Property(n => n.Canal).HasColumnName("canal").HasConversion<string>();
            e.Property(n => n.TelefonoDestinoCifrado).HasColumnName("telefono_destino_cifrado");
            e.Property(n => n.MensajeRenderizado).HasColumnName("mensaje_renderizado");
            e.Property(n => n.ProgramadaPara).HasColumnName("programada_para");
            e.Property(n => n.Estado).HasColumnName("estado").HasConversion<string>();
            e.Property(n => n.Intentos).HasColumnName("intentos");
            e.Property(n => n.MaxIntentos).HasColumnName("max_intentos");
            e.Property(n => n.IdExternoProveedor).HasColumnName("id_externo_proveedor");
            e.Property(n => n.UltimoError).HasColumnName("ultimo_error");
            e.Property(n => n.CreadaEn).HasColumnName("creada_en");
            e.Property(n => n.EnviadaEn).HasColumnName("enviada_en");
            e.Property(n => n.Version).HasColumnName("version").IsConcurrencyToken();
            e.Ignore(n => n.EventosDominio);
        });

        modelBuilder.Entity<AlertaOperativa>(e =>
        {
            e.ToTable("alertas_operativas", "agenda");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).HasColumnName("id");
            e.Property(a => a.TipoAlerta).HasColumnName("tipo_alerta").HasConversion<string>();
            e.Property(a => a.Severidad).HasColumnName("severidad").HasConversion<string>();
            e.Property(a => a.EntidadTipo).HasColumnName("entidad_tipo").HasMaxLength(48);
            e.Property(a => a.EntidadId).HasColumnName("entidad_id");
            e.Property(a => a.Titulo).HasColumnName("titulo").HasMaxLength(160);
            e.Property(a => a.Descripcion).HasColumnName("descripcion").HasMaxLength(500);
            e.Property(a => a.Resuelta).HasColumnName("resuelta");
            e.Property(a => a.CreadaEn).HasColumnName("creada_en");
            e.Property(a => a.ResueltaEn).HasColumnName("resuelta_en");
        });

        modelBuilder.Entity<RegistroCorreo>(e =>
        {
            e.ToTable("registro_correos", "agenda");
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).HasColumnName("id");
            e.Property(r => r.CitaId).HasColumnName("cita_id");
            e.Property(r => r.TipoDestinatario).HasColumnName("tipo_destinatario").HasConversion<string>();
            e.Property(r => r.CorreoDestino).HasColumnName("correo_destino").HasMaxLength(255);
            e.Property(r => r.Asunto).HasColumnName("asunto").HasMaxLength(240);
            e.Property(r => r.Estado).HasColumnName("estado").HasConversion<string>();
            e.Property(r => r.IdMensaje).HasColumnName("id_mensaje").HasMaxLength(160);
            e.Property(r => r.DetalleError).HasColumnName("detalle_error");
            e.Property(r => r.EnviadoEn).HasColumnName("enviado_en");
        });
    }

    public Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
        => base.SaveChangesAsync(cancellationToken);
}
