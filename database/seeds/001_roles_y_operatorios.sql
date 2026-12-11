-- Semilla 001: Roles base RBAC y operatorios iniciales

INSERT INTO seguridad.roles (id, codigo, nombre, descripcion) VALUES
    ('01950000-0000-7000-8000-000000000001', 'ADMIN', 'Administrador de Clinica', 'Configuracion general, usuarios, catalogo y auditoria'),
    ('01950000-0000-7000-8000-000000000002', 'ODONTOLOGO', 'Odontologo / Especialista', 'Diagnostico, odontograma, planes, procedimientos y firma clinica'),
    ('01950000-0000-7000-8000-000000000003', 'AUXILIAR', 'Auxiliar / Higienista Dental', 'Esterilizacion, inventario y apoyo clinico'),
    ('01950000-0000-7000-8000-000000000004', 'RECEPCION', 'Recepcionista / Admisiones', 'Registro de pacientes, agenda de citas y recaudo inicial'),
    ('01950000-0000-7000-8000-000000000005', 'FACTURACION', 'Coordinador de Facturacion', 'Emision de facturas, copagos de aseguradoras y conciliacion')
ON CONFLICT (codigo) DO NOTHING;

INSERT INTO agenda.operatorios (id, codigo, nombre, activo) VALUES
    ('01950000-0000-7000-8000-000000000101', 'OP-01', 'Operatorio 1 - Odontologia General', TRUE),
    ('01950000-0000-7000-8000-000000000102', 'OP-02', 'Operatorio 2 - Endodoncia y Rehabilitacion', TRUE),
    ('01950000-0000-7000-8000-000000000103', 'OP-03', 'Operatorio 3 - Cirugia Oral e Implantologia', TRUE),
    ('01950000-0000-7000-8000-000000000104', 'OP-04', 'Operatorio 4 - Ortodoncia y Odontopediatria', TRUE)
ON CONFLICT (codigo) DO NOTHING;
