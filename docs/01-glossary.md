# Domain Glossary (Ubiquitous Language)

This glossary defines the canonical terminology used across documentation, domain models, database schemas, and user interfaces in accordance with Domain-Driven Design (DDD).

| Term | Definition |
| :--- | :--- |
| **Patient** | An individual registered at the clinic who receives diagnostic, preventive, or therapeutic dental care. |
| **Practitioner** | A licensed dental professional (general dentist or specialist) authorized to diagnose and execute clinical procedures. |
| **Electronic Health Record (EHR)** | The longitudinal, immutable digital record of a patient's medical history, allergies, clinical notes, charting, and consent forms. |
| **Odontogram** | A structured clinical diagram representing each tooth using the ISO 3950 (FDI) two-digit numbering system, tracking existing conditions, restorations, and planned treatments per tooth surface. |
| **Tooth Surface** | Anatomical subdivisions of a tooth crown: Mesial (M), Distal (D), Occlusal/Incisal (O/I), Vestibular/Buccal (V), and Lingual/Palatal (L). |
| **Periodontogram** | A clinical chart recording probing depths, gingival recession, bleeding on probing, furcation involvement, and tooth mobility across six sites per tooth. |
| **Procedure Catalog** | The standardized list of dental procedures (aligned with CDT/CUPS coding), including specialty, duration, base fee, and required consumables. |
| **Treatment Plan** | A sequenced, costed clinical proposal agreed upon by the practitioner and patient, composed of one or more planned procedures. |
| **Clinical Encounter** | A documented clinical session during which one or more procedures are performed, accompanied by SOAP notes and practitioner sign-off. |
| **Operatory (Dental Chair)** | A physical treatment room equipped with a dental unit where appointments and procedures are scheduled. |
| **Informed Consent** | A legally binding, timestamped authorization signed by the patient (or legal guardian) prior to invasive or high-risk procedures. |
| **Sterilization Cycle** | A traceable autoclave batch record linking sterilized instrument packs to clinical encounters for infection-control compliance. |
| **Audit Trail** | An append-only, tamper-evident log capturing every read, creation, modification, and state transition on sensitive clinical and financial records. |
