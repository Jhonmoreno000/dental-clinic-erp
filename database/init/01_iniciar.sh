#!/bin/sh
set -e

echo "Ejecutando migraciones de base de datos..."
for archivo in /sql/migrations/*.sql; do
  echo "Aplicando migracion: $archivo"
  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" -f "$archivo"
done

echo "Ejecutando semillas iniciales..."
for archivo in /sql/seeds/*.sql; do
  echo "Aplicando semilla: $archivo"
  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" -f "$archivo"
done

echo "Base de datos inicializada correctamente."
