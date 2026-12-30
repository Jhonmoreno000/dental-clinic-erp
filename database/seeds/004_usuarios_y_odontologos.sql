-- Semilla 004: Rol de paciente, usuarios clinicos iniciales y odontologos activos

INSERT INTO seguridad.roles (id, codigo, nombre, descripcion) VALUES
    ('01950000-0000-7000-8000-000000000006', 'PACIENTE', 'Paciente del Consultorio', 'Consulta de citas propias, confirmaciones y comprobantes de pago')
ON CONFLICT (codigo) DO NOTHING;

-- Contrasena inicial de demostracion para entorno local (PBKDF2-SHA512 generada por el servicio)
INSERT INTO seguridad.usuarios (id, correo, nombre_completo, telefono_whatsapp, contrasena_hash, activo) VALUES
    ('01950000-0000-7000-8000-000000000301', 'dra.valencia@consultorioodontologia.co', 'Dra. Carolina Valencia', '+573104400101', 'SEED_LOCKED_CHANGE_ON_FIRST_LOGIN', TRUE),
    ('01950000-0000-7000-8000-000000000302', 'dr.rojas@consultorioodontologia.co', 'Dr. Andres Felipe Rojas', '+573104400102', 'SEED_LOCKED_CHANGE_ON_FIRST_LOGIN', TRUE),
    ('01950000-0000-7000-8000-000000000303', 'dr.cardenas@consultorioodontologia.co', 'Dr. Mateo Cardenas', '+573104400103', 'SEED_LOCKED_CHANGE_ON_FIRST_LOGIN', TRUE),
    ('01950000-0000-7000-8000-000000000304', 'recepcion@consultorioodontologia.co', 'Coordinacion de Recepcion', '+573104400104', 'SEED_LOCKED_CHANGE_ON_FIRST_LOGIN', TRUE)
ON CONFLICT (correo) DO NOTHING;

INSERT INTO seguridad.usuarios_roles (usuario_id, rol_id) VALUES
    ('01950000-0000-7000-8000-000000000301', '01950000-0000-7000-8000-000000000002'),
    ('01950000-0000-7000-8000-000000000302', '01950000-0000-7000-8000-000000000002'),
    ('01950000-0000-7000-8000-000000000303', '01950000-0000-7000-8000-000000000002'),
    ('01950000-0000-7000-8000-000000000304', '01950000-0000-7000-8000-000000000004')
ON CONFLICT (usuario_id, rol_id) DO NOTHING;

INSERT INTO agenda.odontologos (id, usuario_id, registro_profesional, especialidad, activo) VALUES
    ('01950000-0000-7000-8000-000000000201', '01950000-0000-7000-8000-000000000301', 'RM-COL-48210', 'Rehabilitacion Oral y Estetica', TRUE),
    ('01950000-0000-7000-8000-000000000202', '01950000-0000-7000-8000-000000000302', 'RM-COL-51904', 'Endodoncia Microscopica', TRUE),
    ('01950000-0000-7000-8000-000000000203', '01950000-0000-7000-8000-000000000303', 'RM-COL-60382', 'Implantologia Guiada 3D', TRUE)
ON CONFLICT (registro_profesional) DO NOTHING;
