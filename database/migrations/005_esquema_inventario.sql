-- Migracion 005: Esquema inventario y trazabilidad de esterilizacion en autoclave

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
