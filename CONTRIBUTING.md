# Estándares de Contribución y Flujo de Trabajo

## Estrategia de Ramas (GitFlow)

- `main`: Únicamente versiones estables de producción. Rama protegida; están prohibidos los envíos directos.
- `develop`: Rama de integración para funcionalidades, documentación y correcciones completadas.
- `feat/<alcance>-<descripcion-corta>`: Nuevas capacidades funcionales.
- `fix/<alcance>-<descripcion-corta>`: Corrección de defectos.
- `docs/<alcance>-<descripcion-corta>`: Documentación de arquitectura, requisitos y esquemas.
- `ci/<alcance>-<descripcion-corta>`: Cambios en pipelines de CI/CD y automatización.
- `refactor/<alcance>-<descripcion-corta>`: Mejoras estructurales sin alterar comportamiento externo.

## Política de Commits Atómicos

Los commits monolíticos dificultan la revisión de código, entorpecen `git bisect` y aumentan el riesgo al revertir cambios. Todo commit debe cumplir:

1. **Responsabilidad Única**: Un commit representa un único cambio lógico (un archivo, una entidad de dominio, una migración o una suite de pruebas).
2. **Diferencial Reducido**: Evitar agrupar ediciones no relacionadas. Dividir el trabajo multi-módulo en commits secuenciales verificables de forma independiente.
3. **Historial Trazable**: Cada commit debe dejar el repositorio en un estado consistente y compilable.

## Especificación de Conventional Commits

Formato obligatorio:

```text
<tipo>(<alcance>): <descripcion-en-imperativo>
```

Tipos permitidos:

- `feat`: Nueva capacidad de dominio o aplicación
- `fix`: Corrección de defecto
- `docs`: Actualizaciones de documentación
- `style`: Formato o espacios sin impacto lógico
- `refactor`: Reestructuración de código sin cambiar comportamiento
- `perf`: Optimización de rendimiento
- `test`: Incorporación o actualización de pruebas automatizadas
- `build`: Sistema de compilación o dependencias
- `ci`: Configuración de GitHub Actions o flujos de trabajo
- `chore`: Mantenimiento del repositorio

Reglas de estilo:

- Usar minúsculas para tipo, alcance e inicio de la descripción.
- Redactar en modo imperativo (ej. `add`, `define`, `enforce`, `resolve`).
- Mantener la línea de asunto por debajo de 72 caracteres.
- No incluir emojis ni texto conversacional.

## Compuerta de Pull Request

Todo Pull Request dirigido a `develop` o `main` debe aprobar todas las verificaciones de GitHub Actions (`ci-quality-gates.yml` y `ci-backend.yml`) y completar la lista de verificación de arquitectura en `.github/PULL_REQUEST_TEMPLATE.md`.
