#!/bin/bash
# Ejecuta los scripts db/init/NN_*.sql en orden numérico contra el contenedor "sqlserver".
# Variables de entorno requeridas:
#   SQLCMDPASSWORD     contraseña de sa (sqlcmd la lee de esta variable)
#   APP_DB_PASSWORD    contraseña del login catalog_app
#   READER_DB_PASSWORD contraseña del login order_reader
# Opcional:
#   DB_HOST            servidor de SQL Server (por defecto "sqlserver", el servicio del compose;
#                      las pruebas de integración lo ejecutan dentro del propio contenedor: localhost)
# -C confía en el certificado autofirmado; -b termina con código distinto de 0 ante un error de T-SQL.
set -e

SQLCMD=/opt/mssql-tools18/bin/sqlcmd
DB_HOST="${DB_HOST:-sqlserver}"
SCRIPTS_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

: "${SQLCMDPASSWORD:?Falta SQLCMDPASSWORD}"
: "${APP_DB_PASSWORD:?Falta APP_DB_PASSWORD}"
: "${READER_DB_PASSWORD:?Falta READER_DB_PASSWORD}"

shopt -s nullglob
scripts=("$SCRIPTS_DIR"/[0-9][0-9]_*.sql)

if [ ${#scripts[@]} -eq 0 ]; then
    echo "No se encontraron scripts en $SCRIPTS_DIR" >&2
    exit 1
fi

for script in "${scripts[@]}"; do
    echo ">>> $(basename "$script")"
    "$SQLCMD" -S "$DB_HOST" -U sa -C -b -f 65001 -i "$script" \
        -v AppPassword="$APP_DB_PASSWORD" ReaderPassword="$READER_DB_PASSWORD"
done

echo ">>> Base de datos inicializada."
