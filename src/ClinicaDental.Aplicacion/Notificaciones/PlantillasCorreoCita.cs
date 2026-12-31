using System.Globalization;
using System.Net;
using ClinicaDental.Aplicacion.Puertos;

namespace ClinicaDental.Aplicacion.Notificaciones;

public sealed record DatosCorreoCita(
    Guid CitaId,
    string NombrePaciente,
    string CorreoPaciente,
    string? TelefonoPaciente,
    string NombreOdontologo,
    string CorreoOdontologo,
    string EspecialidadOdontologo,
    string Procedimiento,
    decimal ValorConsulta,
    DateTimeOffset FechaInicio,
    DateTimeOffset FechaFin,
    string NombreOperatorio,
    string SedeDireccion = "Cra. 43A # 14-109, Consultorio 402, El Poblado, Medellin",
    DateTimeOffset? ConfirmarAntesDe = null);

public static class PlantillasCorreoCita
{
    private static readonly CultureInfo CulturaCol = CultureInfo.GetCultureInfo("es-CO");

    public static SolicitudCorreoElectronico ConstruirConfirmacionPaciente(DatosCorreoCita datos)
    {
        var codigoReserva = datos.CitaId.ToString("N")[..8].ToUpperInvariant();
        var fechaTexto = datos.FechaInicio.ToString("dddd dd 'de' MMMM 'de' yyyy", CulturaCol);
        var horarioTexto = $"{datos.FechaInicio:HH:mm} - {datos.FechaFin:HH:mm}";
        var valorTexto = datos.ValorConsulta.ToString("C0", CulturaCol);

        var asunto = $"Confirmacion de cita agendada ({codigoReserva}) | Consultorio de Odontologia";

        var notaConfirmacion = datos.ConfirmarAntesDe.HasValue
            ? $"<p style=\"margin:14px 0 0;padding:12px 14px;background:#eef4f8;border-left:3px solid #164e73;font-size:13px;color:#0f2740;\"><strong>Compromiso de asistencia:</strong> por favor confirma tu cita antes del <strong>{Escapar(datos.ConfirmarAntesDe.Value.ToString("dd/MM/yyyy HH:mm", CulturaCol))}</strong> desde tu portal o respondiendo al recordatorio por WhatsApp. Las citas sin confirmar podran liberarse automaticamente para otros pacientes.</p>"
            : string.Empty;

        var html = $"""
            <!DOCTYPE html>
            <html lang="es">
            <head><meta charset="UTF-8"><title>{Escapar(asunto)}</title></head>
            <body style="margin:0;padding:24px;background:#f7fafc;font-family:'Segoe UI',Arial,sans-serif;color:#0f2740;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:620px;margin:0 auto;background:#ffffff;border-radius:14px;border:1px solid #d8e3ec;overflow:hidden;">
                <tr>
                  <td style="background:#164e73;padding:22px 28px;color:#ffffff;">
                    <p style="margin:0;font-size:12px;letter-spacing:0.08em;text-transform:uppercase;opacity:0.88;">Consultorio de Odontologia · Medellin</p>
                    <h1 style="margin:6px 0 0;font-size:21px;font-weight:700;">Tu cita fue agendada satisfactoriamente</h1>
                  </td>
                </tr>
                <tr>
                  <td style="padding:26px 28px;font-size:15px;line-height:1.55;">
                    <p style="margin:0 0 14px;">Hola <strong>{Escapar(datos.NombrePaciente)}</strong>,</p>
                    <p style="margin:0 0 18px;color:#425b73;">
                      Confirmamos el registro de tu cita odontologica. A continuacion encontraras el resumen completo de tu reserva:
                    </p>
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="8" style="background:#f7fafc;border:1px solid #d8e3ec;border-radius:10px;font-size:14px;">
                      <tr><td style="color:#425b73;width:40%;">Codigo de reserva</td><td><strong>{Escapar(codigoReserva)}</strong></td></tr>
                      <tr><td style="color:#425b73;">Procedimiento</td><td><strong>{Escapar(datos.Procedimiento)}</strong></td></tr>
                      <tr><td style="color:#425b73;">Odontologo asignado</td><td>{Escapar(datos.NombreOdontologo)} ({Escapar(datos.EspecialidadOdontologo)})</td></tr>
                      <tr><td style="color:#425b73;">Fecha</td><td>{Escapar(fechaTexto)}</td></tr>
                      <tr><td style="color:#425b73;">Horario</td><td>{Escapar(horarioTexto)}</td></tr>
                      <tr><td style="color:#425b73;">Consultorio</td><td>{Escapar(datos.NombreOperatorio)}</td></tr>
                      <tr><td style="color:#425b73;">Valor estimado</td><td><strong>{Escapar(valorTexto)}</strong></td></tr>
                      <tr><td style="color:#425b73;">Sede</td><td>{Escapar(datos.SedeDireccion)}</td></tr>
                    </table>
                    {notaConfirmacion}
                    <p style="margin:18px 0 0;font-size:13px;color:#425b73;">
                      Recomendacion: llega 15 minutos antes con tu documento de identidad. Recibiras recordatorios automaticos por WhatsApp 24 horas y 2 horas antes para confirmar o reprogramar tu asistencia.
                    </p>
                  </td>
                </tr>
                <tr>
                  <td style="background:#eef4f8;padding:16px 28px;font-size:12px;color:#425b73;border-top:1px solid #d8e3ec;">
                    Consultorio de Odontologia (Medellin) | Mensaje automatico de confirmacion clinica.
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        var texto = $"""
            Consultorio de Odontologia - Confirmacion de cita agendada satisfactoriamente

            Hola {datos.NombrePaciente},
            Tu cita ha sido programada con los siguientes datos:
            - Codigo de reserva: {codigoReserva}
            - Procedimiento: {datos.Procedimiento}
            - Odontologo: {datos.NombreOdontologo} ({datos.EspecialidadOdontologo})
            - Fecha: {fechaTexto}
            - Horario: {horarioTexto}
            - Consultorio: {datos.NombreOperatorio}
            - Valor estimado: {valorTexto}
            - Sede: {datos.SedeDireccion}

            Recibiras recordatorios automaticos por WhatsApp 24 horas y 2 horas antes de tu cita.
            """;

        return new SolicitudCorreoElectronico(
            datos.CorreoPaciente,
            datos.NombrePaciente,
            asunto,
            html,
            texto);
    }

    public static SolicitudCorreoElectronico ConstruirNotificacionOdontologo(DatosCorreoCita datos)
    {
        var codigoReserva = datos.CitaId.ToString("N")[..8].ToUpperInvariant();
        var fechaTexto = datos.FechaInicio.ToString("dddd dd 'de' MMMM 'de' yyyy", CulturaCol);
        var horarioTexto = $"{datos.FechaInicio:HH:mm} - {datos.FechaFin:HH:mm}";
        var valorTexto = datos.ValorConsulta.ToString("C0", CulturaCol);
        var contactoTelefono = string.IsNullOrWhiteSpace(datos.TelefonoPaciente) ? "No registrado" : datos.TelefonoPaciente;

        var asunto = $"Nueva cita asignada: {datos.NombrePaciente} - {datos.FechaInicio:dd/MM HH:mm} | Consultorio de Odontologia";

        var html = $"""
            <!DOCTYPE html>
            <html lang="es">
            <head><meta charset="UTF-8"><title>{Escapar(asunto)}</title></head>
            <body style="margin:0;padding:24px;background:#f7fafc;font-family:'Segoe UI',Arial,sans-serif;color:#0f2740;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:620px;margin:0 auto;background:#ffffff;border-radius:14px;border:1px solid #d8e3ec;overflow:hidden;">
                <tr>
                  <td style="background:#0f2740;padding:22px 28px;color:#ffffff;">
                    <p style="margin:0;font-size:12px;letter-spacing:0.08em;text-transform:uppercase;color:#8fd0e8;">Agenda Clinica · Medellin</p>
                    <h1 style="margin:6px 0 0;font-size:21px;font-weight:700;">Se ha programado una nueva cita en su agenda</h1>
                  </td>
                </tr>
                <tr>
                  <td style="padding:26px 28px;font-size:15px;line-height:1.55;">
                    <p style="margin:0 0 14px;">Estimado(a) <strong>{Escapar(datos.NombreOdontologo)}</strong>,</p>
                    <p style="margin:0 0 18px;color:#425b73;">
                      El sistema registro una nueva cita asignada a su especialidad. Revise los detalles del paciente y del procedimiento:
                    </p>
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="8" style="background:#f7fafc;border:1px solid #d8e3ec;border-radius:10px;font-size:14px;">
                      <tr><td style="color:#425b73;width:40%;">Codigo de cita</td><td><strong>{Escapar(codigoReserva)}</strong></td></tr>
                      <tr><td style="color:#425b73;">Paciente</td><td><strong>{Escapar(datos.NombrePaciente)}</strong></td></tr>
                      <tr><td style="color:#425b73;">Correo del paciente</td><td>{Escapar(datos.CorreoPaciente)}</td></tr>
                      <tr><td style="color:#425b73;">WhatsApp / Telefono</td><td>{Escapar(contactoTelefono)}</td></tr>
                      <tr><td style="color:#425b73;">Procedimiento</td><td><strong>{Escapar(datos.Procedimiento)}</strong></td></tr>
                      <tr><td style="color:#425b73;">Fecha y horario</td><td>{Escapar(fechaTexto)} ({Escapar(horarioTexto)})</td></tr>
                      <tr><td style="color:#425b73;">Operatorio asignado</td><td>{Escapar(datos.NombreOperatorio)}</td></tr>
                      <tr><td style="color:#425b73;">Valor de consulta</td><td><strong>{Escapar(valorTexto)}</strong></td></tr>
                    </table>
                    <p style="margin:18px 0 0;font-size:13px;color:#425b73;">
                      El paciente tambien recibio su confirmacion por correo electronico y quedara incluido en la cola de recordatorios de WhatsApp.
                    </p>
                  </td>
                </tr>
                <tr>
                  <td style="background:#eef4f8;padding:16px 28px;font-size:12px;color:#425b73;border-top:1px solid #d8e3ec;">
                    Consultorio de Odontologia (Medellin) | Notificacion operativa para profesional clinico.
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        var texto = $"""
            Consultorio de Odontologia - Nueva cita asignada en su agenda

            Estimado(a) {datos.NombreOdontologo},
            Se ha programado una nueva cita:
            - Codigo de cita: {codigoReserva}
            - Paciente: {datos.NombrePaciente}
            - Correo del paciente: {datos.CorreoPaciente}
            - Telefono / WhatsApp: {contactoTelefono}
            - Procedimiento: {datos.Procedimiento}
            - Fecha: {fechaTexto}
            - Horario: {horarioTexto}
            - Operatorio: {datos.NombreOperatorio}
            - Valor de consulta: {valorTexto}
            """;

        return new SolicitudCorreoElectronico(
            datos.CorreoOdontologo,
            datos.NombreOdontologo,
            asunto,
            html,
            texto);
    }

    public static SolicitudCorreoElectronico ConstruirCorreoRecuperacion(
        string correoDestino,
        string nombreUsuario,
        string codigo6Digitos,
        int minutosValidez)
    {
        var asunto = "Codigo de recuperacion de acceso | Consultorio de Odontologia";

        var html = $"""
            <!DOCTYPE html>
            <html lang="es">
            <head><meta charset="UTF-8"><title>{Escapar(asunto)}</title></head>
            <body style="margin:0;padding:24px;background:#f7fafc;font-family:'Segoe UI',Arial,sans-serif;color:#0f2740;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:14px;border:1px solid #d8e3ec;overflow:hidden;">
                <tr>
                  <td style="background:#164e73;padding:20px 26px;color:#ffffff;">
                    <h1 style="margin:0;font-size:19px;">Recuperacion de contrasena</h1>
                  </td>
                </tr>
                <tr>
                  <td style="padding:24px 26px;font-size:15px;line-height:1.55;">
                    <p style="margin:0 0 12px;">Hola <strong>{Escapar(nombreUsuario)}</strong>,</p>
                    <p style="margin:0 0 16px;color:#425b73;">Utiliza el siguiente codigo de verificacion para restablecer tu contrasena. Este codigo vence en {minutosValidez} minutos:</p>
                    <div style="text-align:center;padding:16px;background:#eef4f8;border-radius:10px;font-size:28px;font-weight:700;letter-spacing:0.25em;color:#164e73;">
                      {Escapar(codigo6Digitos)}
                    </div>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        var texto = $"Hola {nombreUsuario}, tu codigo de verificacion en Consultorio de Odontologia es: {codigo6Digitos}. Valido por {minutosValidez} minutos.";

        return new SolicitudCorreoElectronico(correoDestino, nombreUsuario, asunto, html, texto);
    }

    public static SolicitudCorreoElectronico ConstruirCorreoVerificacionCita(
        string correoDestino,
        string nombrePaciente,
        string codigo6Digitos,
        int minutosValidez,
        string procedimiento,
        DateTimeOffset fechaCita)
    {
        var asunto = "Codigo de verificacion para reservar tu cita | Consultorio de Odontologia";
        var fechaTexto = fechaCita.ToString("dd/MM/yyyy HH:mm", CulturaCol);

        var html = $"""
            <!DOCTYPE html>
            <html lang="es">
            <head><meta charset="UTF-8"><title>{Escapar(asunto)}</title></head>
            <body style="margin:0;padding:24px;background:#f7fafc;font-family:'Segoe UI',Arial,sans-serif;color:#0f2740;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:14px;border:1px solid #d8e3ec;overflow:hidden;">
                <tr>
                  <td style="background:#0f2740;padding:20px 26px;color:#ffffff;">
                    <p style="margin:0;font-size:12px;letter-spacing:0.08em;text-transform:uppercase;color:#8fd0e8;">Consultorio de Odontologia · Medellin</p>
                    <h1 style="margin:6px 0 0;font-size:19px;">Verifica tu identidad para agendar</h1>
                  </td>
                </tr>
                <tr>
                  <td style="padding:24px 26px;font-size:15px;line-height:1.55;">
                    <p style="margin:0 0 12px;">Hola <strong>{Escapar(nombrePaciente)}</strong>,</p>
                    <p style="margin:0 0 14px;color:#425b73;">
                      Para prevenir reservas falsas y proteger la agenda de nuestros especialistas, ingresa este codigo para confirmar tu solicitud de <strong>{Escapar(procedimiento)}</strong> ({Escapar(fechaTexto)}):
                    </p>
                    <div style="text-align:center;padding:16px;background:#eef4f8;border:1px solid #d8e3ec;border-radius:10px;font-size:28px;font-weight:700;letter-spacing:0.25em;color:#164e73;">
                      {Escapar(codigo6Digitos)}
                    </div>
                    <p style="margin:16px 0 0;font-size:13px;color:#425b73;">
                      Este codigo es de un solo uso y vence en {minutosValidez} minutos. Si no solicitaste una cita, ignora este mensaje.
                    </p>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        var texto = $"Hola {nombrePaciente}, tu codigo de un solo uso para reservar {procedimiento} ({fechaTexto}) en Consultorio de Odontologia (Medellin) es: {codigo6Digitos}. Valido por {minutosValidez} minutos.";

        return new SolicitudCorreoElectronico(correoDestino, nombrePaciente, asunto, html, texto);
    }

    private static string Escapar(string valor) => WebUtility.HtmlEncode(valor);
}
