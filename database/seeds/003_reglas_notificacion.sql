-- Semilla 003: Reglas predeterminadas de recordatorios por WhatsApp y seguimiento clinico

INSERT INTO agenda.reglas_notificacion
    (id, codigo, tipo_automatizacion, canal, horas_antelacion, plantilla_mensaje, activa)
VALUES
    ('01950000-0000-7000-8000-000000000301', 'WA_REC_24H', 'Recordatorio24h', 'WhatsApp', 24,
     'Hola {{paciente}}, le recordamos su cita odontologica el {{fecha}} a las {{hora}} con {{odontologo}} en {{operatorio}}. Responda CONFIRMAR para validar su asistencia.', TRUE),
    ('01950000-0000-7000-8000-000000000302', 'WA_REC_2H', 'Recordatorio2h', 'WhatsApp', 2,
     'Recordatorio: su cita odontologica inicia hoy a las {{hora}} en {{operatorio}}. Por favor presentarse 10 minutos antes.', TRUE),
    ('01950000-0000-7000-8000-000000000303', 'WA_SEG_INASISTENCIA', 'SeguimientoInasistencia', 'WhatsApp', 0,
     'Hola {{paciente}}, notamos que no pudo asistir a su cita del {{fecha}}. Escribanos por este medio para reprogramar su atencion.', TRUE),
    ('01950000-0000-7000-8000-000000000304', 'WA_SEG_POSTOP', 'SeguimientoPostOperatorio', 'WhatsApp', 24,
     'Hola {{paciente}}, realizamos seguimiento a su procedimiento reciente. Ante inflamacion severa o sangrado persistente comuniquese con la clinica.', TRUE)
ON CONFLICT (codigo) DO NOTHING;
