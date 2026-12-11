-- Migracion 003: Tablas base del esquema clinica (pacientes, anamnesis, catalogo y planes)

CREATE TABLE clinica.pacientes (
    id                          UUID PRIMARY KEY,
    documento_identidad_hash    CHAR(64) NOT NULL UNIQUE,
    documento_identidad_cifrado BYTEA NOT NULL,
    nombres                     VARCHAR(100) NOT NULL,
    apellidos                   VARCHAR(100) NOT NULL,
    fecha_nacimiento            DATE NOT NULL,
    sexo_biologico              VARCHAR(16) NOT NULL CHECK (sexo_biologico IN ('Femenino', 'Masculino', 'Intersexual', 'NoEspecificado')),
    telefono_cifrado            BYTEA NOT NULL,
    correo_cifrado              BYTEA,
    nombre_acudiente            VARCHAR(200),
    telefono_acudiente_cifrado  BYTEA,
    creado_en                   TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    actualizado_en              TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    version                     INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE clinica.historias_clinicas (
    id                      UUID PRIMARY KEY,
    paciente_id             UUID NOT NULL UNIQUE REFERENCES clinica.pacientes(id),
    alergias                JSONB NOT NULL DEFAULT '[]'::jsonb,
    condiciones_sistemicas  JSONB NOT NULL DEFAULT '[]'::jsonb,
    medicacion_actual       JSONB NOT NULL DEFAULT '[]'::jsonb,
    tiene_alerta_riesgo     BOOLEAN NOT NULL DEFAULT FALSE,
    resumen_alerta          VARCHAR(500),
    actualizado_por         UUID NOT NULL REFERENCES seguridad.usuarios(id),
    actualizado_en          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    version                 INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE clinica.catalogo_procedimientos (
    id                      UUID PRIMARY KEY,
    codigo_estandar         VARCHAR(24) NOT NULL UNIQUE,
    especialidad            VARCHAR(48) NOT NULL,
    nombre                  VARCHAR(160) NOT NULL,
    duracion_base_min       SMALLINT NOT NULL CHECK (duracion_base_min > 0),
    tarifa_base             NUMERIC(12, 2) NOT NULL CHECK (tarifa_base >= 0),
    requiere_consentimiento BOOLEAN NOT NULL DEFAULT FALSE,
    activo                  BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE clinica.planes_tratamiento (
    id                  UUID PRIMARY KEY,
    paciente_id         UUID NOT NULL REFERENCES clinica.pacientes(id),
    creado_por          UUID NOT NULL REFERENCES seguridad.usuarios(id),
    titulo              VARCHAR(160) NOT NULL,
    estado              VARCHAR(24) NOT NULL CHECK (estado IN ('Borrador', 'Propuesto', 'Aprobado', 'EnProgreso', 'Completado', 'Cancelado')),
    total_estimado      NUMERIC(12, 2) NOT NULL DEFAULT 0,
    creado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    aprobado_en         TIMESTAMPTZ,
    version             INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE clinica.items_plan_tratamiento (
    id                      UUID PRIMARY KEY,
    plan_tratamiento_id     UUID NOT NULL REFERENCES clinica.planes_tratamiento(id) ON DELETE CASCADE,
    procedimiento_id        UUID NOT NULL REFERENCES clinica.catalogo_procedimientos(id),
    numero_fase             SMALLINT NOT NULL DEFAULT 1 CHECK (numero_fase >= 1),
    codigo_diente_fdi       SMALLINT CHECK (codigo_diente_fdi BETWEEN 11 AND 85),
    superficies             VARCHAR(10),
    precio_cotizado         NUMERIC(12, 2) NOT NULL CHECK (precio_cotizado >= 0),
    estado                  VARCHAR(24) NOT NULL CHECK (estado IN ('Planificado', 'Programado', 'Completado', 'Cancelado'))
);
