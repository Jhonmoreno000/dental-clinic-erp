-- Migracion 009: Ampliar estados de notificacion y tipos de alerta para Posponer y Rechazar por WhatsApp

ALTER TABLE agenda.cola_notificaciones
    DROP CONSTRAINT IF EXISTS cola_notificaciones_estado_check;

ALTER TABLE agenda.cola_notificaciones
    ADD CONSTRAINT cola_notificaciones_estado_check
    CHECK (estado IN (
        'Pendiente', 'Enviada', 'Fallida', 'Cancelada',
        'ConfirmadaPorPaciente', 'PosponerSolicitado', 'RechazadaPorPaciente'
    ));

ALTER TABLE agenda.alertas_operativas
    DROP CONSTRAINT IF EXISTS alertas_operativas_tipo_alerta_check;

ALTER TABLE agenda.alertas_operativas
    ADD CONSTRAINT alertas_operativas_tipo_alerta_check
    CHECK (tipo_alerta IN (
        'CitaSinConfirmar24h', 'SeguimientoInasistencia',
        'SolicitudReprogramacion', 'CitaRechazadaPorPaciente',
        'LoteEsterilizacionPorVencer', 'StockMinimoInsumo'
    ));
