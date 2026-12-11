-- Migracion 006: Esquema facturacion (facturas, lineas y pagos mixtos)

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
    version             INTEGER NOT NULL DEFAULT 1,
    CHECK (monto_pagado <= total)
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
