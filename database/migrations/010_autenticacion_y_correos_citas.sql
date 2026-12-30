-- Migracion 010: Campos de perfil de usuario, recuperacion de acceso y auditoria de correos de citas

ALTER TABLE seguridad.usuarios
    ADD COLUMN IF NOT EXISTS nombre_completo VARCHAR(160) NOT NULL DEFAULT 'Usuario Clinico',
    ADD COLUMN IF NOT EXISTS telefono_whatsapp VARCHAR(32);

CREATE TABLE IF NOT EXISTS seguridad.codigos_recuperacion (
    id              UUID PRIMARY KEY,
    usuario_id      UUID NOT NULL REFERENCES seguridad.usuarios(id) ON DELETE CASCADE,
    codigo_hash     CHAR(64) NOT NULL,
    expira_en       TIMESTAMPTZ NOT NULL,
    usado           BOOLEAN NOT NULL DEFAULT FALSE,
    creado_en       TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_codigos_recuperacion_usuario
    ON seguridad.codigos_recuperacion (usuario_id, usado, expira_en DESC);

ALTER TABLE agenda.citas
    ADD COLUMN IF NOT EXISTS procedimiento VARCHAR(160) NOT NULL DEFAULT 'Valoracion Odontologica',
    ADD COLUMN IF NOT EXISTS valor_consulta NUMERIC(12,2) NOT NULL DEFAULT 80000 CHECK (valor_consulta >= 0),
    ADD COLUMN IF NOT EXISTS nombre_paciente VARCHAR(200),
    ADD COLUMN IF NOT EXISTS correo_paciente VARCHAR(255),
    ADD COLUMN IF NOT EXISTS nombre_odontologo VARCHAR(200),
    ADD COLUMN IF NOT EXISTS correo_odontologo VARCHAR(255);

CREATE TABLE IF NOT EXISTS agenda.registro_correos (
    id                  UUID PRIMARY KEY,
    cita_id             UUID REFERENCES agenda.citas(id) ON DELETE SET NULL,
    tipo_destinatario   VARCHAR(24) NOT NULL CHECK (tipo_destinatario IN ('Paciente', 'Odontologo', 'Usuario')),
    correo_destino      VARCHAR(255) NOT NULL,
    asunto              VARCHAR(240) NOT NULL,
    estado              VARCHAR(24) NOT NULL CHECK (estado IN ('Enviado', 'Simulado', 'Fallido')),
    id_mensaje          VARCHAR(160),
    detalle_error       TEXT,
    enviado_en          TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_registro_correos_cita
    ON agenda.registro_correos (cita_id, enviado_en DESC);
