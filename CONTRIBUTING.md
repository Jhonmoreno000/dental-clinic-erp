# Contribution and Workflow Standards

## Branching Strategy (GitFlow)

- `main`: Production-ready releases only. Protected branch; direct pushes are prohibited.
- `develop`: Integration branch for completed features, documentation, and fixes.
- `feat/<scope>-<short-description>`: New functional capabilities.
- `fix/<scope>-<short-description>`: Defect resolutions.
- `docs/<scope>-<short-description>`: Architecture, requirements, and schema documentation.
- `ci/<scope>-<short-description>`: CI/CD pipeline and repository automation changes.
- `refactor/<scope>-<short-description>`: Structural improvements without behavioral changes.

## Atomic Commit Policy

Large monolithic commits hinder code review, complicate `git bisect`, and increase rollback risk. Every commit must adhere to the following rules:

1. **Single Responsibility**: One commit represents one logical change (one file, one domain entity, one migration, or one test suite).
2. **Small Diff Footprint**: Avoid bundling unrelated edits. Split multi-module work into sequential, independently verifiable commits.
3. **Traceable History**: Each commit must leave the repository in a consistent state.

## Conventional Commits Specification

Format:

```text
<type>(<scope>): <imperative-description>
```

Allowed types:

- `feat`: New domain or application capability
- `fix`: Defect fix
- `docs`: Documentation updates
- `style`: Formatting or whitespace changes without logic impact
- `refactor`: Code restructuring without changing external behavior
- `perf`: Performance optimization
- `test`: Adding or updating automated tests
- `build`: Build system or dependency updates
- `ci`: GitHub Actions or workflow configuration
- `chore`: Repository maintenance

Rules:

- Use lowercase for type, scope, and the start of the description.
- Use imperative mood (e.g., `add`, `define`, `enforce`, `resolve`).
- Keep the subject line under 72 characters.
- Do not include emojis or conversational text.

## Pull Request Gate

Every pull request targeting `develop` or `main` must pass all GitHub Actions checks (`ci-quality-gates.yml` and `ci-backend.yml`) and complete the architecture checklist in `.github/PULL_REQUEST_TEMPLATE.md`.
