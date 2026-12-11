-- Migracion 008: Reglas de automatizacion, cola de notificaciones WhatsApp y alertas operativas

CREATE TABLE agenda.reglas_notificacion (
    id                  UUID PRIMARY KEY,
    codigo              VARCHAR(48) NOT NULL UNIQUE,
    tipo_automatizacion VARCHAR(48) NOT NULL CHECK (tipo_automatizacion IN (
        'Recordatorio24h', 'Recordatorio2h', 'ConfirmacionCita',
        'SeguimientoPostOperatorio', 'SeguimientoInasistencia', 'AlertaBioseguridad'
    )),
    canal               VARCHAR(24) NOT NULL CHECK (canal IN ('WhatsApp', 'Correo', 'SMS')),
    horas_antelacion    SMALLINT NOT NULL DEFAULT 24,
    plantilla_mensaje   TEXT NOT NULL,
    activa              BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE agenda.cola_notificaciones (
    id                          UUID PRIMARY KEY,
    cita_id                     UUID REFERENCES agenda.citas(id) ON DELETE CASCADE,
    paciente_id                 UUID NOT NULL REFERENCES clinica.pacientes(id),
    regla_id                    UUID REFERENCES agenda.reglas_notificacion(id),
    tipo_automatizacion         VARCHAR(48) NOT NULL,
    canal                       VARCHAR(24) NOT NULL CHECK (canal IN ('WhatsApp', 'Correo', 'SMS')),
    telefono_destino_cifrado    BYTEA NOT NULL,
    mensaje_renderizado         TEXT NOT NULL,
    programada_para             TIMESTAMPTZ NOT NULL,
    estado                      VARCHAR(32) NOT NULL CHECK (estado IN (
        'Pendiente', 'Enviada', 'Fallida', 'Cancelada', 'ConfirmadaPorPaciente'
    )),
    intentos                    SMALLINT NOT NULL DEFAULT 0,
    max_intentos                SMALLINT NOT NULL DEFAULT 3,
    id_externo_proveedor        VARCHAR(128),
    ultimo_error                TEXT,
    creada_en                   TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    enviada_en                  TIMESTAMPTZ,
    version                     INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE agenda.alertas_operativas (
    id              UUID PRIMARY KEY,
    tipo_alerta     VARCHAR(48) NOT NULL CHECK (tipo_alerta IN (
        'CitaSinConfirmar24h', 'SeguimientoInasistencia', 'LoteEsterilizacionPorVencer', 'StockMinimoInsumo'
    )),
    severidad       VARCHAR(16) NOT NULL CHECK (severidad IN ('Baja', 'Media', 'Alta', 'Critica')),
    entidad_tipo    VARCHAR(48) NOT NULL,
    entidad_id      UUID NOT NULL,
    titulo          VARCHAR(160) NOT NULL,
    descripcion     VARCHAR(500) NOT NULL,
    resuelta        BOOLEAN NOT NULL DEFAULT FALSE,
    creada_en       TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    resuelta_en     TIMESTAMPTZ
);

CREATE INDEX idx_cola_notificaciones_pendientes
    ON agenda.cola_notificaciones (estado, programada_para)
    WHERE estado = 'Pendiente';

CREATE INDEX idx_alertas_operativas_activas
    ON agenda.alertas_operativas (resuelta, severidad, creada_en DESC)
    WHERE resuelta = FALSE;
