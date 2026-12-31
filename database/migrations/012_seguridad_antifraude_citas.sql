-- Migracion 012: Seguridad anti-bot, verificacion OTP de citas y control de asistencia

ALTER TABLE agenda.citas
    ADD COLUMN IF NOT EXISTS verificada_humano BOOLEAN NOT NULL DEFAULT FALSE,
    ADD COLUMN IF NOT EXISTS canal_verificacion VARCHAR(32) NOT NULL DEFAULT 'PERSONAL_CLINICO',
    ADD COLUMN IF NOT EXISTS confirmar_antes_de TIMESTAMPTZ,
    ADD COLUMN IF NOT EXISTS compromiso_asistencia_aceptado BOOLEAN NOT NULL DEFAULT FALSE,
    ADD COLUMN IF NOT EXISTS confirmada_en TIMESTAMPTZ;

CREATE TABLE IF NOT EXISTS seguridad.verificaciones_cita (
    id              UUID PRIMARY KEY,
    usuario_id      UUID NOT NULL REFERENCES seguridad.usuarios(id) ON DELETE CASCADE,
    correo          VARCHAR(255) NOT NULL,
    telefono        VARCHAR(32),
    codigo_hash     CHAR(64) NOT NULL,
    intentos        INTEGER NOT NULL DEFAULT 0,
    max_intentos    INTEGER NOT NULL DEFAULT 5,
    usado           BOOLEAN NOT NULL DEFAULT FALSE,
    expira_en       TIMESTAMPTZ NOT NULL,
    ip_origen       VARCHAR(64),
    creado_en       TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_verificaciones_cita_usuario
    ON seguridad.verificaciones_cita (usuario_id, creado_en DESC);

CREATE INDEX IF NOT EXISTS idx_citas_paciente_estado_fecha
    ON agenda.citas (paciente_id, estado, fecha_inicio);
