-- Migracion 004: Esquema agenda y encuentros clinicos con exclusion de traslapes

CREATE TABLE agenda.odontologos (
    id                   UUID PRIMARY KEY,
    usuario_id           UUID NOT NULL UNIQUE REFERENCES seguridad.usuarios(id),
    registro_profesional VARCHAR(64) NOT NULL UNIQUE,
    especialidad         VARCHAR(64) NOT NULL,
    activo               BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE agenda.operatorios (
    id                  UUID PRIMARY KEY,
    codigo              VARCHAR(16) NOT NULL UNIQUE,
    nombre              VARCHAR(64) NOT NULL,
    activo              BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE agenda.citas (
    id                  UUID PRIMARY KEY,
    paciente_id         UUID NOT NULL REFERENCES clinica.pacientes(id),
    odontologo_id       UUID NOT NULL REFERENCES agenda.odontologos(id),
    operatorio_id       UUID NOT NULL REFERENCES agenda.operatorios(id),
    fecha_inicio        TIMESTAMPTZ NOT NULL,
    fecha_fin           TIMESTAMPTZ NOT NULL,
    estado              VARCHAR(24) NOT NULL CHECK (estado IN ('Programada', 'Confirmada', 'EnSala', 'EnAtencion', 'Completada', 'Cancelada', 'Inasistencia')),
    motivo_cancelacion  VARCHAR(255),
    creado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    version             INTEGER NOT NULL DEFAULT 1,
    CHECK (fecha_fin > fecha_inicio),
    EXCLUDE USING gist (
        odontologo_id WITH =,
        tstzrange(fecha_inicio, fecha_fin, '[)') WITH &&
    ) WHERE (estado NOT IN ('Cancelada', 'Inasistencia')),
    EXCLUDE USING gist (
        operatorio_id WITH =,
        tstzrange(fecha_inicio, fecha_fin, '[)') WITH &&
    ) WHERE (estado NOT IN ('Cancelada', 'Inasistencia'))
);

CREATE TABLE clinica.encuentros_clinicos (
    id                  UUID PRIMARY KEY,
    paciente_id         UUID NOT NULL REFERENCES clinica.pacientes(id),
    cita_id             UUID UNIQUE REFERENCES agenda.citas(id),
    odontologo_id       UUID NOT NULL REFERENCES agenda.odontologos(id),
    nota_subjetiva      TEXT NOT NULL,
    nota_objetiva       TEXT NOT NULL,
    nota_evaluacion     TEXT NOT NULL,
    nota_plan           TEXT NOT NULL,
    esta_firmado        BOOLEAN NOT NULL DEFAULT FALSE,
    firmado_en          TIMESTAMPTZ,
    hash_firma          CHAR(64),
    creado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE clinica.registros_odontograma (
    id                  UUID PRIMARY KEY,
    paciente_id         UUID NOT NULL REFERENCES clinica.pacientes(id),
    encuentro_id        UUID NOT NULL REFERENCES clinica.encuentros_clinicos(id),
    codigo_diente_fdi   SMALLINT NOT NULL CHECK (codigo_diente_fdi BETWEEN 11 AND 85),
    superficie          VARCHAR(12) NOT NULL CHECK (superficie IN ('M', 'D', 'O', 'I', 'V', 'L', 'RAIZ', 'COMPLETO')),
    codigo_condicion    VARCHAR(32) NOT NULL,
    notas_clinicas      VARCHAR(255),
    registrado_en       TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE clinica.consentimientos_informados (
    id                  UUID PRIMARY KEY,
    paciente_id         UUID NOT NULL REFERENCES clinica.pacientes(id),
    encuentro_id        UUID NOT NULL REFERENCES clinica.encuentros_clinicos(id),
    hash_documento      CHAR(64) NOT NULL,
    nombre_firmante     VARCHAR(200) NOT NULL,
    parentesco_firmante VARCHAR(32) NOT NULL CHECK (parentesco_firmante IN ('Paciente', 'TutorLegal')),
    firmado_en          TIMESTAMPTZ NOT NULL,
    ip_origen           INET
);
