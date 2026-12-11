# Glosario del Dominio (Lenguaje Ubicuo)

Este glosario define la terminología canónica utilizada en la documentación, los modelos de dominio, los esquemas de base de datos y las interfaces de usuario conforme a Domain-Driven Design (DDD).

| Término | Definición |
| :--- | :--- |
| **Paciente** | Individuo registrado en la clínica que recibe atención odontológica diagnóstica, preventiva o terapéutica. |
| **Odontólogo / Especialista** | Profesional de la salud dental habilitado (odontólogo general o especialista) autorizado para diagnosticar y ejecutar procedimientos clínicos. |
| **Historia Clínica Electrónica (HCE)** | Registro digital longitudinal e inmutable de antecedentes médicos, alergias, notas clínicas, diagramas dentales y consentimientos del paciente. |
| **Odontograma** | Diagrama clínico estructurado que representa cada órgano dental mediante la numeración de dos dígitos ISO 3950 (FDI), registrando hallazgos, restauraciones y tratamientos por superficie. |
| **Superficie Dental** | Subdivisiones anatómicas de la corona dental: Mesial (M), Distal (D), Oclusal/Incisal (O/I), Vestibular (V) y Lingual/Palatina (L). |
| **Periodontograma** | Registro clínico que mide profundidad de sondaje, recesión gingival, sangrado al sondaje, lesión de furca y movilidad dental en seis sitios por diente. |
| **Catálogo de Procedimientos** | Lista estandarizada de procedimientos odontológicos (alineada con códigos CDT/CUPS), incluyendo especialidad, duración estimada, tarifa base e insumos requeridos. |
| **Plan de Tratamiento** | Propuesta clínica secuenciada y presupuestada acordada entre el odontólogo y el paciente, compuesta por uno o más procedimientos planificados. |
| **Encuentro Clínico** | Sesión clínica documentada durante la cual se ejecutan procedimientos, acompañada de notas SOAP y firma digital del profesional. |
| **Operatorio (Sillón Dental)** | Unidad física de atención equipada con sillón odontológico donde se programan citas y ejecutan procedimientos. |
| **Consentimiento Informado** | Autorización legalmente vinculante con marca de tiempo firmada por el paciente (o tutor legal) previo a procedimientos invasivos o de alto riesgo. |
| **Ciclo de Esterilización** | Registro trazable de lote en autoclave que vincula paquetes de instrumental estéril con encuentros clínicos para control de infecciones. |
| **Pista de Auditoría** | Registro de solo inserción e inalterable que captura cada lectura, creación, modificación y transición de estado sobre registros clínicos y financieros sensibles. |
