# Manual de Usuario Operativo por Rol

## 1. Recepción y Admisiones (`ACT-04`)

1. **Registro de Paciente**: Ingresar a `/patients/new`, validar el documento de identidad para evitar duplicados y capturar datos de contacto. Si el paciente es menor de edad, completar obligatoriamente los datos del representante legal.
2. **Programación de Citas**: En `/scheduling/calendar`, seleccionar profesional, sillón operatorio y procedimiento. Al llegar el paciente, cambiar el estado de la cita a `CheckedIn`.
3. **Recaudo Inicial**: En `/billing/payments`, registrar abonos o pagos mixtos contra facturas emitidas.

## 2. Odontólogo / Especialista (`ACT-02`)

1. **Revisión de Alertas**: Antes de iniciar la atención en `/patients/:id/ehr`, verificar el banner de alertas médicas (alergias a medicamentos, anticoagulantes o patologías sistémicas).
2. **Odontograma y Diagnóstico**: En `/patients/:id/odontogram`, registrar hallazgos por órgano dental (FDI) y superficie.
3. **Plan de Tratamiento**: En `/patients/:id/treatment-plans`, estructurar el presupuesto por fases y registrar la aprobación del paciente.
4. **Cierre y Firma del Encuentro**: En `/clinical/encounters/:id`, completar notas SOAP, verificar que el consentimiento informado esté firmado (si el procedimiento es invasivo) y ejecutar **Firmar Encuentro**.

## 3. Higienista / Auxiliar Dental (`ACT-03`)

1. **Control de Esterilización**: En `/inventory/sterilization`, registrar cada ciclo del autoclave con temperatura, presión y resultado de indicador biológico.
2. **Trazabilidad en Consulta**: Asociar el código de lote estéril vigente al encuentro clínico activo antes de que el odontólogo firme el procedimiento.
3. **Consumo de Insumos**: Confirmar los consumibles utilizados para su descuento automático por lote FEFO.

## 4. Facturación y Administración (`ACT-05`, `ACT-01`)

- **Facturación**: Emitir facturas desde `/billing/invoices` agrupando procedimientos completados y conciliar giros de aseguradoras.
- **Auditoría**: El Administrador consulta la pista de auditoría inmutable en `/admin/audit-logs` y mantiene actualizado el catálogo de procedimientos en `/admin/procedures`.
