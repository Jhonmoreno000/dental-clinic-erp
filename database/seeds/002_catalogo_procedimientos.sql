-- Semilla 002: Catalogo maestro de procedimientos odontologicos (9 especialidades)

INSERT INTO clinica.catalogo_procedimientos
    (id, codigo_estandar, especialidad, nombre, duracion_base_min, tarifa_base, requiere_consentimiento, activo)
VALUES
    ('01950000-0000-7000-8000-000000000201', 'PREV-001', 'Preventiva', 'Valoracion odontologica integral e historia clinica', 30, 60000.00, FALSE, TRUE),
    ('01950000-0000-7000-8000-000000000202', 'PREV-002', 'Preventiva', 'Profilaxis dental y detartraje supragingival', 40, 110000.00, FALSE, TRUE),
    ('01950000-0000-7000-8000-000000000203', 'PREV-003', 'Preventiva', 'Aplicacion de sellantes de fosas y fisuras', 20, 55000.00, FALSE, TRUE),
    ('01950000-0000-7000-8000-000000000204', 'OPER-001', 'Operatoria', 'Restauracion en resina compuesta (1 superficie)', 40, 140000.00, FALSE, TRUE),
    ('01950000-0000-7000-8000-000000000205', 'OPER-002', 'Operatoria', 'Restauracion en resina compuesta (2 o mas superficies)', 55, 195000.00, FALSE, TRUE),
    ('01950000-0000-7000-8000-000000000206', 'ENDO-001', 'Endodoncia', 'Tratamiento de conductos unirradicular', 60, 420000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000207', 'ENDO-002', 'Endodoncia', 'Tratamiento de conductos multirradicular', 90, 680000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000208', 'PERI-001', 'Periodoncia', 'Periodontograma completo y raspaje por cuadrante', 60, 260000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000209', 'PERI-002', 'Periodoncia', 'Cirugia periodontal / alargamiento coronal', 75, 540000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000210', 'CIRU-001', 'Cirugia Oral', 'Exodoncia simple de diente erupcionado', 30, 160000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000211', 'CIRU-002', 'Cirugia Oral', 'Exodoncia quirurgica de tercer molar incluido', 75, 580000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000212', 'IMPL-001', 'Implantologia', 'Colocacion de implante dental osteointegrado', 90, 2400000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000213', 'IMPL-002', 'Implantologia', 'Regeneracion osea guiada / elevacion de seno', 90, 1650000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000214', 'PROS-001', 'Prostodoncia', 'Corona individual libre de metal', 60, 1250000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000215', 'PROS-002', 'Prostodoncia', 'Protesis parcial removible o total', 60, 1400000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000216', 'ORTO-001', 'Ortodoncia', 'Instalacion de aparatologia ortodontica fija', 90, 950000.00, TRUE, TRUE),
    ('01950000-0000-7000-8000-000000000217', 'ORTO-002', 'Ortodoncia', 'Control mensual de ortodoncia y cambio de arcos', 30, 130000.00, FALSE, TRUE),
    ('01950000-0000-7000-8000-000000000218', 'PEDI-001', 'Odontopediatria', 'Pulpotomia / pulpectomia en diente temporal', 45, 240000.00, TRUE, TRUE)
ON CONFLICT (codigo_estandar) DO NOTHING;
