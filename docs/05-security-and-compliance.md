# Security Architecture and Compliance Specification

Aligned with **ISO/IEC 27001** (Information Security Management), **OWASP ASVS Level 2** (Application Security Verification Standard), and healthcare data protection principles (HIPAA / GDPR).

## 1. Data Classification

| Classification | Examples | Storage and Transport Controls |
| :--- | :--- | :--- |
| **Restricted (PHI / PII)** | Patient national ID, medical anamnesis, clinical notes, radiographs, prescriptions | TLS 1.3 in transit; AES-256-GCM envelope encryption at rest; masked in logs |
| **Confidential (Financial)** | Invoices, payment transactions, insurance claims, practitioner fees | TLS 1.3; strict RBAC; immutable ledger entries |
| **Internal (Operational)** | Procedure catalog, operatory schedules, sterilization logs | Authenticated access; role-scoped visibility |

## 2. Authentication and Authorization

### 2.1 Authentication

- Passwords hashed using **Argon2id** (minimum 64 MiB memory, 3 iterations, 1 parallelism).
- Short-lived **JWT Access Tokens** (15 minutes) signed with RS256/EdDSA and **Refresh Tokens** stored hashed with rotation and reuse detection.
- Mandatory **Multi-Factor Authentication (TOTP / WebAuthn)** for `Administrator` and `Dentist` roles.
- Account lockout and exponential backoff after 5 consecutive failed attempts.

### 2.2 Role-Based Access Control (RBAC) Matrix

| Resource / Action | Admin | Dentist | Hygienist / Assistant | Receptionist | Billing |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Patient Demographics (R/W) | R/W | R/W | R | R/W | R |
| Medical History and Allergies | R | R/W | R | Denied | Denied |
| Odontogram / Clinical Notes | R | R/W | R (Draft) | Denied | Denied |
| Sign Clinical Encounter | Denied | Execute | Denied | Denied | Denied |
| Sterilization Logs | R/W | R | R/W | Denied | Denied |
| Appointments (Schedule/Cancel) | R/W | R | R | R/W | R |
| Invoices and Payments | R/W | R | Denied | R/W | R/W |
| Security Audit Logs | R | Denied | Denied | Denied | Denied |

## 3. Immutable Audit Trail

All access to Protected Health Information (PHI) and all state mutations emit an append-only record in `security.audit_logs`:

- `event_id` (UUIDv7)
- `occurred_at_utc` (TIMESTAMPTZ)
- `actor_user_id`, `actor_role`, `source_ip`, `user_agent`
- `action` (`READ`, `CREATE`, `UPDATE`, `SIGN`, `EXPORT`, `LOGIN_FAILED`)
- `resource_type`, `resource_id`
- `previous_hash` and `entry_hash` (SHA-256 hash chain for tamper detection)

Database roles for the application runtime are granted `INSERT` and `SELECT` only on `security.audit_logs` (`UPDATE` and `DELETE` are revoked).

## 4. STRIDE Threat Model Summary

| Threat Category | Vector | Mitigation |
| :--- | :--- | :--- |
| **Spoofing** | Stolen session or weak credentials | Argon2id, MFA, short-lived JWT, refresh token rotation |
| **Tampering** | Altering past clinical notes or invoices | Signed encounters are immutable; addendums only; SHA-256 hash-chained audit logs |
| **Repudiation** | Practitioner denying a clinical action | Digital sign-off with timestamp, user ID, and immutable audit trail |
| **Information Disclosure** | SQL injection, IDOR, unencrypted backups | Parameterized queries (EF Core/Dapper), ownership/role checks on every endpoint, encrypted DB backups |
| **Denial of Service** | Scheduling/API flooding | Rate limiting per IP/user, pagination caps, query timeouts |
| **Elevation of Privilege** | Receptionist accessing EHR clinical notes | Default-deny authorization policies enforced at Application layer handlers |

## 5. Secure SDLC Controls

- No secrets, connection strings, or certificates committed to Git (`.gitignore` + CI scanning).
- Static code analysis (`/warnaserror`, Roslyn security analyzers) enforced in GitHub Actions.
- Content Security Policy (CSP), `HttpOnly`, `Secure`, `SameSite=Strict` cookies, and strict CORS origins.
