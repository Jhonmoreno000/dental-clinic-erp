-- Migracion 007: Indices de rendimiento y triggers de inmutabilidad

CREATE INDEX idx_citas_paciente_fecha
    ON agenda.citas (paciente_id, fecha_inicio DESC);

CREATE INDEX idx_encuentros_paciente_fecha
    ON clinica.encuentros_clinicos (paciente_id, creado_en DESC);

CREATE INDEX idx_odontograma_paciente_diente
    ON clinica.registros_odontograma (paciente_id, codigo_diente_fdi, registrado_en DESC);

CREATE INDEX idx_facturas_paciente_estado
    ON facturacion.facturas (paciente_id, estado);

CREATE INDEX idx_auditoria_recurso
    ON seguridad.registros_auditoria (tipo_recurso, recurso_id, ocurrido_en_utc DESC);

CREATE OR REPLACE FUNCTION seguridad.bloquear_mutacion_auditoria()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'Los registros de auditoria son estrictamente inmutables.';
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_auditoria_inmutable
    BEFORE UPDATE OR DELETE ON seguridad.registros_auditoria
    FOR EACH ROW
    EXECUTE FUNCTION seguridad.bloquear_mutacion_auditoria();

CREATE OR REPLACE FUNCTION clinica.bloquear_edicion_encuentro_firmado()
RETURNS TRIGGER AS $$
BEGIN
    IF OLD.esta_firmado = TRUE THEN
        RAISE EXCEPTION 'Un encuentro clinico firmado es inmutable; cree un addendum.';
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_encuentro_firmado_inmutable
    BEFORE UPDATE OR DELETE ON clinica.encuentros_clinicos
    FOR EACH ROW
    EXECUTE FUNCTION clinica.bloquear_edicion_encuentro_firmado();
