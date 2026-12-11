# Arquitectura de Seguridad y Cumplimiento Normativo

Alineado con **ISO/IEC 27001** (Gestión de Seguridad de la Información), **OWASP ASVS Nivel 2** (Application Security Verification Standard) y principios de protección de datos en salud (HIPAA / GDPR).

## 1. Clasificación de la Información

| Clasificación | Ejemplos | Controles en Tránsito y Reposo |
| :--- | :--- | :--- |
| **Restringida (PHI / PII)** | Documento nacional del paciente, anamnesis médica, notas clínicas, radiografías, fórmulas médicas | TLS 1.3 en tránsito; cifrado de envolvente AES-256-GCM en reposo; enmascarado en logs |
| **Confidencial (Financiera)** | Facturas, transacciones de pago, reclamaciones a aseguradoras, honorarios | TLS 1.3; RBAC estricto; asientos contables inmutables |
| **Interna (Operativa)** | Catálogo de procedimientos, agendas de operatorios, bitácoras de esterilización | Acceso autenticado; visibilidad acotada por rol |

## 2. Autenticación y Autorización

### 2.1 Autenticación

- Contraseñas derivadas con **Argon2id** (mínimo 64 MiB de memoria, 3 iteraciones, paralelismo 1).
- **Tokens de Acceso JWT** de corta duración (15 minutos) firmados con RS256/EdDSA y **Refresh Tokens** almacenados con hash, rotación obligatoria y detección de reutilización.
- **Autenticación Multifactor (TOTP / WebAuthn)** obligatoria para los roles `Administrator` y `Dentist`.
- Bloqueo temporal de cuenta y retroceso exponencial tras 5 intentos fallidos consecutivos.

### 2.2 Matriz de Control de Acceso Basado en Roles (RBAC)

| Recurso / Acción | Admin | Odontólogo | Higienista / Auxiliar | Recepcionista | Facturación |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Demografía del Paciente (L/E) | L/E | L/E | L | L/E | L |
| Anamnesis Médica y Alergias | L | L/E | L | Denegado | Denegado |
| Odontograma / Notas Clínicas | L | L/E | L (Borrador) | Denegado | Denegado |
| Firmar Encuentro Clínico | Denegado | Ejecutar | Denegado | Denegado | Denegado |
| Bitácoras de Esterilización | L/E | L | L/E | Denegado | Denegado |
| Citas (Programar / Cancelar) | L/E | L | L | L/E | L |
| Facturas y Pagos | L/E | L | Denegado | L/E | L/E |
| Registros de Auditoría | L | Denegado | Denegado | Denegado | Denegado |

## 3. Pista de Auditoría Inmutable

Todo acceso a Información Protegida de Salud (PHI) y toda mutación de estado emiten un registro de solo inserción en `security.audit_logs`:

- `event_id` (UUIDv7)
- `occurred_at_utc` (TIMESTAMPTZ)
- `actor_user_id`, `actor_role`, `source_ip`, `user_agent`
- `action` (`READ`, `CREATE`, `UPDATE`, `SIGN`, `EXPORT`, `LOGIN_FAILED`)
- `resource_type`, `resource_id`
- `previous_hash` y `entry_hash` (cadena de hashes SHA-256 para detección de manipulación)

El rol de base de datos de la aplicación únicamente posee privilegios `INSERT` y `SELECT` sobre `security.audit_logs` (`UPDATE` y `DELETE` están revocados).

## 4. Resumen del Modelo de Amenazas STRIDE

| Categoría | Vector de Amenaza | Mitigación |
| :--- | :--- | :--- |
| **Suplantación (Spoofing)** | Sesión robada o credenciales débiles | Argon2id, MFA, JWT de vida corta y rotación de refresh tokens |
| **Manipulación (Tampering)** | Alteración de notas clínicas o facturas previas | Encuentros firmados inmutables; solo addendums; auditoría encadenada por SHA-256 |
| **Repudio (Repudiation)** | Profesional que niega una acción clínica | Firma digital con marca de tiempo, identificador de usuario y auditoría inmutable |
| **Divulgación (Info Disclosure)** | Inyección SQL, IDOR, respaldos sin cifrar | Consultas parametrizadas (EF Core/Dapper), validación de permisos por recurso y respaldos cifrados |
| **Denegación de Servicio (DoS)** | Saturación de agenda o endpoints API | Limitación de tasa por IP/usuario, paginación acotada y timeouts de consulta |
| **Elevación de Privilegios** | Recepción accediendo a notas clínicas HCE | Políticas de autorización por denegación por defecto en la capa de Aplicación |

## 5. Controles de Desarrollo Seguro (Secure SDLC)

- Prohibido versionar secretos, cadenas de conexión o certificados (`.gitignore` + análisis en CI).
- Análisis estático (`/warnaserror`, analizadores de seguridad Roslyn) obligatorio en GitHub Actions.
- Cabeceras estrictas: Content Security Policy (CSP), cookies `HttpOnly`, `Secure`, `SameSite=Strict` y CORS restringido.
