# Arquitectura de Base de Datos y Modelo Relacional

## 1. Principios de Diseño

- **Normalización**: Tercera Forma Normal (3FN) en todas las entidades transaccionales para eliminar anomalías de actualización, combinada con `JSONB` versionado únicamente donde la flexibilidad clínica lo requiere.
- **Aislamiento por Esquemas**: Separación lógica en cinco esquemas PostgreSQL alineados con los contextos delimitados del Monolito Modular: `seguridad`, `clinica`, `agenda`, `inventario` y `facturacion`.
- **Llaves Primarias**: `UUID` (UUIDv7 generado en aplicación para localidad temporal en índices B-tree).
- **Precisión Temporal**: Todas las marcas de tiempo almacenadas como `TIMESTAMPTZ` en UTC.
- **Concurrencia Optimista**: Las raíces de agregado mutables incluyen una columna entera `version` verificada en cada actualización.
- **Inmutabilidad frente a Borrado Lógico**: Los encuentros clínicos, consentimientos firmados, registros de odontograma, facturas y registros de auditoría nunca se eliminan físicamente.

## 2. Diagrama Entidad-Relación (Vista General)

```mermaid
erDiagram
    PACIENTE ||--o{ HISTORIA_CLINICA : "posee"
    PACIENTE ||--o{ CITA : "agenda"
    PACIENTE ||--o{ PLAN_TRATAMIENTO : "recibe"
    PACIENTE ||--o{ ENCUENTRO_CLINICO : "atiende"
    PACIENTE ||--o{ FACTURA : "factura"

    ODONTOLOGO ||--o{ CITA : "asignado"
    ODONTOLOGO ||--o{ ENCUENTRO_CLINICO : "ejecuta"
    OPERATORIO ||--o{ CITA : "aloja"

    CITA ||--o| ENCUENTRO_CLINICO : "origina"
    PLAN_TRATAMIENTO ||--|{ ITEM_PLAN_TRATAMIENTO : "contiene"
    CATALOGO_PROCEDIMIENTO ||--o{ ITEM_PLAN_TRATAMIENTO : "define"

    ENCUENTRO_CLINICO ||--o{ REGISTRO_ODONTOGRAMA : "registra"
    ENCUENTRO_CLINICO ||--o{ CONSENTIMIENTO_INFORMADO : "exige"
    ENCUENTRO_CLINICO ||--o{ ESTERILIZACION_ENCUENTRO : "traza"
    CICLO_ESTERILIZACION ||--o{ ESTERILIZACION_ENCUENTRO : "usado_en"

    FACTURA ||--|{ LINEA_FACTURA : "detalla"
    FACTURA ||--o{ PAGO : "saldada_por"
```

## 3. Resumen de Esquemas

| Esquema | Tablas Principales | Responsabilidad |
| :--- | :--- | :--- |
| `seguridad` | `usuarios`, `roles`, `usuarios_roles`, `registros_auditoria` | Autenticación, RBAC y pista de auditoría encadenada |
| `clinica` | `pacientes`, `historias_clinicas`, `catalogo_procedimientos`, `planes_tratamiento`, `items_plan_tratamiento`, `encuentros_clinicos`, `registros_odontograma`, `consentimientos_informados` | HCE del paciente, odontograma, planes y ejecución clínica |
| `agenda` | `odontologos`, `operatorios`, `citas` | Agenda de profesionales, sillones y prevención de conflictos |
| `inventario` | `insumos`, `lotes_insumos`, `ciclos_esterilizacion`, `esterilizaciones_encuentro` | Control de insumos por lote/vencimiento y trazabilidad de autoclave |
| `facturacion` | `facturas`, `lineas_factura`, `pagos` | Facturación detallada, copagos y pagos parciales |

## 4. Estrategia de Indexación y Concurrencia

- **Prevención de Doble Reserva**: Restricciones de exclusión (`EXCLUDE USING gist`) en `agenda.citas` sobre `(odontologo_id, tstzrange(fecha_inicio, fecha_fin))` y `(operatorio_id, tstzrange(fecha_inicio, fecha_fin))` cuando `estado NOT IN ('Cancelada', 'Inasistencia')`.
- **Búsqueda de Pacientes**: Índice único sobre `clinica.pacientes(documento_identidad_hash)` e índice de búsqueda por apellidos y nombres.
- **Inmutabilidad por Trigger**: Disparadores PostgreSQL bloquean `UPDATE` y `DELETE` sobre `seguridad.registros_auditoria` y sobre registros ya firmados en `clinica.encuentros_clinicos`.

Consulta el script completo de PostgreSQL 16 en [schema.sql](database/schema.sql) y las migraciones modulares en `database/migrations/`.
