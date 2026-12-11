# Matriz de Trazabilidad Completa

Vincula cada Requisito Funcional (`FR`), Caso de Uso (`UC`), tabla de PostgreSQL, endpoint REST y nivel de verificación automática.

| Requisito | Caso de Uso | Tablas PostgreSQL | Endpoint REST Principal | Verificación QA |
| :--- | :--- | :--- | :--- | :--- |
| `FR-01` | `UC-01` | `clinica.pacientes` | `POST /api/v1/pacientes` | Integración (unicidad) + E2E |
| `FR-02` | `UC-01`, `UC-03` | `clinica.historias_clinicas` | `PUT /api/v1/pacientes/{id}/historia-clinica` | Unitaria + Integración |
| `FR-03` | `UC-05` | `clinica.consentimientos_informados` | `POST /api/v1/encuentros/{id}/consentimientos` | Unitaria (`RN-02`) + BDD |
| `FR-04` | `UC-03` | `clinica.registros_odontograma` | `POST /api/v1/encuentros/{id}/odontograma` | Unitaria (`RN-04`) + E2E |
| `FR-05` | `UC-03` | `clinica.registros_odontograma` | `GET /api/v1/pacientes/{id}/odontograma` | Integración + E2E |
| `FR-07` | `UC-04` | `clinica.catalogo_procedimientos` | `GET /api/v1/procedimientos` | Integración |
| `FR-08` | `UC-04` | `clinica.planes_tratamiento`, `items_plan_tratamiento` | `POST /api/v1/planes-tratamiento` | Unitaria + Integración |
| `FR-09` | `UC-05` | `clinica.encuentros_clinicos` | `POST /api/v1/encuentros/{id}/firmar` | Unitaria (`RN-03`) + BDD |
| `FR-11` | `UC-02` | `agenda.citas` | `POST /api/v1/citas` | Integración (`EXCLUDE gist`) + k6 |
| `FR-12` | `UC-02` | `agenda.citas` | `PATCH /api/v1/citas/{id}/estado` | Unitaria (máquina estados) |
| `FR-13` | `UC-06` | `facturacion.facturas`, `lineas_factura` | `POST /api/v1/facturas` | Unitaria + Integración |
| `FR-14` | `UC-06` | `facturacion.pagos` | `POST /api/v1/facturas/{id}/pagos` | Unitaria (`RN-08`) + E2E |
| `FR-15` | `UC-05` | `inventario.insumos`, `lotes_insumos` | `POST /api/v1/inventario/consumir` | Unitaria (`RN-07` FEFO) |
| `FR-16` | `UC-05` | `inventario.ciclos_esterilizacion`, `esterilizaciones_encuentro` | `POST /api/v1/encuentros/{id}/esterilizacion` | Unitaria (`RN-06`) + BDD |
