-- Migracion 011: Soporte real de produccion para odontograma interactivo y radicacion PQRS

ALTER TABLE clinica.registros_odontograma
    ALTER COLUMN encuentro_id DROP NOT NULL;

CREATE TABLE IF NOT EXISTS clinica.solicitudes_pqrs (
    id          UUID PRIMARY KEY,
    radicado    VARCHAR(32) NOT NULL UNIQUE,
    tipo        VARCHAR(48) NOT NULL,
    area        VARCHAR(64) NOT NULL,
    nombre      VARCHAR(160) NOT NULL,
    correo      VARCHAR(255) NOT NULL,
    detalle     TEXT NOT NULL,
    estado      VARCHAR(24) NOT NULL DEFAULT 'Recibido',
    creado_en   TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_solicitudes_pqrs_creado
    ON clinica.solicitudes_pqrs (creado_en DESC);
