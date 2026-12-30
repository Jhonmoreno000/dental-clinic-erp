# Autenticacion JWT y Notificaciones de Citas por Correo Electronico

## 1. Objetivo

Describir la arquitectura tecnica y configuracion operativa de dos capacidades clave del backend `.NET 10` y del portal web:

1. **Autenticacion y gestion de acceso mediante JWT (Bearer HS256)** con hashing de contrasenas `PBKDF2-HMAC-SHA512` (120.000 iteraciones), bloqueo temporal por fuerza bruta (5 intentos fallidos) y recuperacion de contrasena con codigos de 6 digitos de vigencia limitada.
2. **Notificacion dual por correo electronico via SMTP (`MailKit`)** al programar una cita: envio simultaneo de confirmacion al **paciente** y notificacion operativa con datos completos de agenda al **odontologo asignado**.

## 2. Flujo de Autenticacion JWT

| Endpoint | Metodo | Acceso | Descripcion |
| :--- | :--- | :--- | :--- |
| `/api/v1/autenticacion/registrar` | `POST` | Publico | Crea usuario en `seguridad.usuarios`, asigna rol en `seguridad.usuarios_roles` y emite JWT. |
| `/api/v1/autenticacion/iniciar-sesion` | `POST` | Publico | Valida credenciales, controla bloqueo tras 5 intentos fallidos y devuelve JWT + rol. |
| `/api/v1/autenticacion/recuperar` | `POST` | Publico | Genera codigo de 6 digitos, guarda su hash SHA-256 en `seguridad.codigos_recuperacion` y lo envia por correo. |
| `/api/v1/autenticacion/restablecer` | `POST` | Publico | Verifica vigencia del codigo, actualiza el hash de contrasena y marca el codigo como usado. |
| `/api/v1/autenticacion/perfil` | `GET` | JWT Bearer | Devuelve los datos del usuario autenticado a partir del claim `sub`. |

## 3. Envio Dual de Correos al Agendar una Cita

Al ejecutar `POST /api/v1/citas` (`ProgramarCitaManejador`):

1. Se verifica ausencia de traslape de horario para odontologo y operatorio (`RN-05`).
2. Se persiste la cita en `agenda.citas` con procedimiento, valor de consulta y datos de contacto.
3. Se construyen dos correos HTML y texto plano con escape de entidades (`PlantillasCorreoCita`):
   - **Correo al paciente**: confirma que la cita quedo agendada satisfactoriamente, incluyendo codigo de reserva, procedimiento, odontologo asignado, especialidad, fecha, horario, consultorio, valor estimado, direccion de la sede y recordatorio de WhatsApp.
   - **Correo al odontologo**: notifica la nueva cita en su agenda con nombre, correo y WhatsApp del paciente, procedimiento, operatorio, horario y valor de consulta.
4. Ambos envios se despachan mediante `IServicioCorreoElectronico` (`ServicioCorreoSmtp` con `MailKit`) y quedan auditados en `agenda.registro_correos`.

## 4. Configuracion de Correo Real (SMTP)

En entornos locales o productivos, configure las variables de entorno definidas en `.env.example`:

- `Correo__UsarModoReal=true` para despachar correos reales por SMTP con `STARTTLS` o `SSL`.
- `Correo__ServidorSmtp`: por ejemplo `smtp.gmail.com` (puerto `587`), `smtp-relay.brevo.com` o `smtp.resend.com`.
- `Correo__UsuarioSmtp` y `Correo__ContrasenaSmtp`: cuenta emisora y contrasena de aplicacion (nunca versionar en Git).
- Cuando `Correo__UsarModoReal=false`, el sistema genera copias HTML locales en `correos_salida/` y registra el envio como `Simulado` para pruebas seguras sin credenciales.
