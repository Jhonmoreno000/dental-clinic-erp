-- Migracion 002: Tablas del esquema seguridad (RBAC y pista de auditoria inmutable)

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
