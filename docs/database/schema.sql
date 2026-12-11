-- Dental Clinic ERP - Esquema Relacional PostgreSQL 16 (Identificadores en Español)
-- Aplica 3FN, aislamiento por esquemas, auditoría inmutable y exclusión de traslapes en citas.

CREATE EXTENSION IF NOT EXISTS btree_gist;

CREATE SCHEMA IF NOT EXISTS seguridad;
CREATE SCHEMA IF NOT EXISTS clinica;
CREATE SCHEMA IF NOT EXISTS agenda;
CREATE SCHEMA IF NOT EXISTS inventario;
CREATE SCHEMA IF NOT EXISTS facturacion;

-- ============================================================================
-- ESQUEMA: SEGURIDAD
-- ============================================================================

CREATE TABLE seguridad.roles (
    id              UUID PRIMARY KEY,
    codigo          VARCHAR(32) NOT NULL UNIQUE,
    nombre          VARCHAR(64) NOT NULL,
    descripcion     TEXT
);

CREATE TABLE seguridad.usuarios (
    id                  UUID PRIMARY KEY,
    correo              VARCHAR(255) NOT NULL UNIQUE,
    contrasena_hash     TEXT NOT NULL,
    mfa_habilitado      BOOLEAN NOT NULL DEFAULT FALSE,
    mfa_secreto_cifrado BYTEA,
    activo              BOOLEAN NOT NULL DEFAULT TRUE,
    intentos_fallidos   SMALLINT NOT NULL DEFAULT 0,
    bloqueado_hasta     TIMESTAMPTZ,
    creado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    version             INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE seguridad.usuarios_roles (
    usuario_id      UUID NOT NULL REFERENCES seguridad.usuarios(id) ON DELETE CASCADE,
    rol_id          UUID NOT NULL REFERENCES seguridad.roles(id) ON DELETE CASCADE,
    asignado_en     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (usuario_id, rol_id)
);

CREATE TABLE seguridad.registros_auditoria (
    evento_id           UUID NOT NULL,
    ocurrido_en_utc     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    usuario_actor_id    UUID REFERENCES seguridad.usuarios(id),
    rol_actor           VARCHAR(32) NOT NULL,
    ip_origen           INET,
    accion              VARCHAR(32) NOT NULL,
    tipo_recurso        VARCHAR(64) NOT NULL,
    recurso_id          VARCHAR(64) NOT NULL,
    diferencia_json     JSONB,
    hash_anterior       CHAR(64) NOT NULL,
    hash_entrada        CHAR(64) NOT NULL,
    PRIMARY KEY (evento_id, ocurrido_en_utc)
);

-- ============================================================================
-- ESQUEMA: CLINICA
-- ============================================================================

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

-- ============================================================================
-- ESQUEMA: AGENDA
-- ============================================================================

CREATE TABLE agenda.odontologos (
    id                  UUID PRIMARY KEY,
    usuario_id          UUID NOT NULL UNIQUE REFERENCES seguridad.usuarios(id),
    registro_profesional VARCHAR(64) NOT NULL UNIQUE,
    especialidad        VARCHAR(64) NOT NULL,
    activo              BOOLEAN NOT NULL DEFAULT TRUE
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

-- ============================================================================
-- ENCUENTROS CLINICOS Y ODONTOGRAMA
-- ============================================================================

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

-- ============================================================================
-- ESQUEMA: INVENTARIO Y ESTERILIZACION
-- ============================================================================

CREATE TABLE inventario.insumos (
    id                  UUID PRIMARY KEY,
    sku                 VARCHAR(48) NOT NULL UNIQUE,
    nombre              VARCHAR(160) NOT NULL,
    unidad_medida       VARCHAR(24) NOT NULL,
    stock_minimo        INTEGER NOT NULL DEFAULT 0 CHECK (stock_minimo >= 0)
);

CREATE TABLE inventario.lotes_insumos (
    id                  UUID PRIMARY KEY,
    insumo_id           UUID NOT NULL REFERENCES inventario.insumos(id),
    numero_lote         VARCHAR(64) NOT NULL,
    fecha_vencimiento   DATE NOT NULL,
    cantidad_disponible NUMERIC(12, 3) NOT NULL CHECK (cantidad_disponible >= 0),
    UNIQUE (insumo_id, numero_lote)
);

CREATE TABLE inventario.ciclos_esterilizacion (
    id                      UUID PRIMARY KEY,
    codigo_autoclave        VARCHAR(32) NOT NULL,
    codigo_lote             VARCHAR(64) NOT NULL UNIQUE,
    fecha_ciclo             TIMESTAMPTZ NOT NULL,
    temperatura_c           NUMERIC(5, 2) NOT NULL,
    presion_kpa             NUMERIC(6, 2) NOT NULL,
    indicador_biologico_ok  BOOLEAN NOT NULL,
    fecha_expiracion        DATE NOT NULL,
    usuario_operador_id     UUID NOT NULL REFERENCES seguridad.usuarios(id)
);

CREATE TABLE inventario.esterilizaciones_encuentro (
    encuentro_id            UUID NOT NULL REFERENCES clinica.encuentros_clinicos(id),
    ciclo_esterilizacion_id UUID NOT NULL REFERENCES inventario.ciclos_esterilizacion(id),
    vinculado_en            TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (encuentro_id, ciclo_esterilizacion_id)
);

-- ============================================================================
-- ESQUEMA: FACTURACION
-- ============================================================================

CREATE TABLE facturacion.facturas (
    id                  UUID PRIMARY KEY,
    numero_factura      VARCHAR(32) NOT NULL UNIQUE,
    paciente_id         UUID NOT NULL REFERENCES clinica.pacientes(id),
    estado              VARCHAR(24) NOT NULL CHECK (estado IN ('Borrador', 'Emitida', 'PagoParcial', 'Pagada', 'Anulada')),
    subtotal            NUMERIC(12, 2) NOT NULL CHECK (subtotal >= 0),
    impuestos           NUMERIC(12, 2) NOT NULL CHECK (impuestos >= 0),
    total               NUMERIC(12, 2) NOT NULL CHECK (total >= 0),
    monto_pagado        NUMERIC(12, 2) NOT NULL DEFAULT 0 CHECK (monto_pagado >= 0),
    emitida_en          TIMESTAMPTZ,
    version             INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE facturacion.lineas_factura (
    id                      UUID PRIMARY KEY,
    factura_id              UUID NOT NULL REFERENCES facturacion.facturas(id) ON DELETE CASCADE,
    item_plan_id            UUID REFERENCES clinica.items_plan_tratamiento(id),
    descripcion             VARCHAR(200) NOT NULL,
    cantidad                SMALLINT NOT NULL CHECK (cantidad > 0),
    precio_unitario         NUMERIC(12, 2) NOT NULL CHECK (precio_unitario >= 0),
    total_linea             NUMERIC(12, 2) NOT NULL CHECK (total_linea >= 0)
);

CREATE TABLE facturacion.pagos (
    id                  UUID PRIMARY KEY,
    factura_id          UUID NOT NULL REFERENCES facturacion.facturas(id),
    metodo_pago         VARCHAR(24) NOT NULL CHECK (metodo_pago IN ('Efectivo', 'Tarjeta', 'Transferencia', 'Aseguradora')),
    monto               NUMERIC(12, 2) NOT NULL CHECK (monto > 0),
    codigo_referencia   VARCHAR(64),
    recibido_por        UUID NOT NULL REFERENCES seguridad.usuarios(id),
    recibido_en         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- ============================================================================
-- INDICES DE RENDIMIENTO
-- ============================================================================

CREATE INDEX idx_citas_paciente_fecha ON agenda.citas (paciente_id, fecha_inicio DESC);
CREATE INDEX idx_encuentros_paciente_fecha ON clinica.encuentros_clinicos (paciente_id, creado_en DESC);
CREATE INDEX idx_odontograma_paciente_diente ON clinica.registros_odontograma (paciente_id, codigo_diente_fdi, registrado_en DESC);
CREATE INDEX idx_facturas_paciente_estado ON facturacion.facturas (paciente_id, estado);
CREATE INDEX idx_auditoria_recurso ON seguridad.registros_auditoria (tipo_recurso, recurso_id, ocurrido_en_utc DESC);
