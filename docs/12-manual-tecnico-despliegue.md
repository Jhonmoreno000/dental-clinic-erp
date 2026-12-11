# Manual Técnico de Instalación, Configuración y Despliegue

## 1. Requisitos del Entorno

| Componente | Versión Mínima | Propósito |
| :--- | :--- | :--- |
| **.NET SDK** | `10.0.x` | Compilación, análisis estático y ejecución del backend |
| **PostgreSQL** | `16.x` | Motor relacional principal con extensión `btree_gist` |
| **Node.js** | `22.x` / `26.x` | Compilación de TypeScript y empaquetado de activos frontend |
| **Docker / Compose** | `24.x` | Orquestación reproducible en desarrollo y producción |

## 2. Variables de Entorno Requeridas

Ningún secreto debe almacenarse en el repositorio. En entornos locales o contenedores se deben inyectar las siguientes variables:

| Variable | Descripción | Ejemplo / Formato |
| :--- | :--- | :--- |
| `ASPNETCORE_ENVIRONMENT` | Perfil de ejecución | `Development` / `Production` |
| `ConnectionStrings__ClinicDb` | Cadena de conexión PostgreSQL con SSL | `Host=db;Port=5432;Database=dental_erp;Username=...;SSL Mode=Require` |
| `Security__JwtSigningKey` | Llave privada EdDSA/RS256 para emisión JWT | Base64 / PEM desde gestor de secretos |
| `Security__PhiEncryptionKey` | Llave maestra AES-256-GCM para columnas PHI | 256-bit key desde KMS / Vault |
| `Storage__RadiographsPath` | Ruta o bucket cifrado para imágenes diagnósticas | `/var/clinic/radiographs` |

## 3. Inicialización de Base de Datos

```bash
psql "$DATABASE_URL" -f docs/database/schema.sql
```

## 4. Pipeline de Despliegue Continuo

1. **Validación de Pull Request**: `ci-quality-gates.yml` verifica Conventional Commits, formato Markdown y limpieza de archivos.
2. **Compilación y Pruebas**: `ci-backend.yml` ejecuta `dotnet build --configuration Release /warnaserror` y `dotnet test`.
3. **Migraciones Deterministas**: Aplicación automática de migraciones EF Core antes de promover la imagen OCI a producción.
4. **Respaldos y Recuperación**: Respaldo diario cifrado (`pg_dump --format=custom`) con retención de 30 días y verificación mensual de restauración.
