# Modelo de Negocio Clínico y Estrategia Operativa

## 1. Propuesta de Valor

**Dental Clinic ERP** unifica la gestión clínica, administrativa y financiera de consultorios odontológicos que ejecutan procedimientos de baja, mediana y alta complejidad, eliminando la fragmentación entre historia clínica en papel, agendas manuales, control empírico de esterilización y facturación aislada.

## 2. Especialidades Odontológicas Soportadas

1. **Odontología General y Preventiva**: Profilaxis, detartraje, sellantes, fluorización, diagnóstico integral.
2. **Operatoria Dental (Restauradora)**: Resinas compuestas, incrustaciones, reconstrucciones de muñón.
3. **Endodoncia**: Tratamientos de conductos unirradiculares, birradiculares, multirradiculares y retratamientos.
4. **Periodoncia**: Raspaje y alisado radicular, gingivectomía, cirugía mucogingival, periodontograma de 6 sitios.
5. **Cirugía Oral y Maxilofacial**: Exodoncias simples, complejas, terceros molares incluidos, biopsias y frenilectomías.
6. **Implantología**: Colocación de implantes osteointegrados, elevación de seno maxilar y regeneración ósea guiada.
7. **Prostodoncia (Rehabilitación Oral)**: Coronas, prótesis fijas, removibles, totales e implantosoportadas.
8. **Ortodoncia y Ortopedia Maxilar**: Brackets convencionales/autoligados, alineadores y controles mensuales.
9. **Odontopediatría**: Pulpotomías, pulpectomías, coronas pediátricas y manejo conductual.

## 3. Modelo de Ingresos, Tarifación y Aseguradoras

```mermaid
flowchart LR
    CAT["Catálogo Base\n(Tarifa Estándar)"] --> PLAN["Plan de Tratamiento\n(Fases + Descuentos)"]
    PLAN --> CONV["Reglas de Convenio\n(Copago Aseguradora vs Paciente)"]
    CONV --> EJEC["Procedimiento Ejecutado\n(Encuentro Firmado)"]
    EJEC --> FACT["Factura Emitida\n(Líneas + Impuestos)"]
    FACT --> REC["Recaudo Mixto\n(Abonos / Tarjeta / Seguro)"]
```

- **Tarifario Dinámico por Convenio**: Cada procedimiento tiene una tarifa base en `clinical.procedure_catalog`, sobre la cual se aplican porcentajes de cobertura de aseguradoras o planes de descuento institucionales.
- **Liquidación de Honorarios**: Base trazable por procedimiento ejecutado y firmado (`clinical_encounters.practitioner_id`), diferenciando honorario profesional de costo de insumos de laboratorio/implantes.
- **Control de Cartera y Abonos**: Soporte nativo para tratamientos largos (ortodoncia, rehabilitación, implantología) mediante pagos parciales por fase ejecutada.

## 4. Indicadores Clave de Desempeño (KPIs)

| Indicador | Fórmula / Fuente | Objetivo Operativo |
| :--- | :--- | :--- |
| **Tasa de Ocupación de Sillones** | Horas en `InProgress`/`Completed` vs horas disponibles en `scheduling.operatories` | >= 78% |
| **Tasa de Conversión de Planes** | `treatment_plans` en `Approved` / total `Proposed` | >= 65% |
| **Cumplimiento de Bioseguridad** | Porcentaje de encuentros invasivos con lote de autoclave vigente vinculado | 100% |
| **Tasa de Inasistencia (No-Show)** | Citas en `NoShow` / total citas programadas | <= 8% |
