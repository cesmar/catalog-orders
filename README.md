# Catálogo y órdenes

Reto técnico VIKTALEA. Esqueleto: se completa en el bloque 6.

## Descripción

## Requisitos

## Con Docker (recomendado)

1. Copiar `.env.example` a `.env` y completar los valores (contraseñas y claves).
2. `docker compose up --build`
3. API: http://localhost:5080 (Swagger en `/swagger`, salud en `/health`). El servicio interno no publica puertos.
4. SQL Server queda en `localhost,14330`. Reinicio desde cero: `docker compose down -v`.

## Sin Docker

> Borrador de los pasos del bloque 1; el bloque 6 los completa. La API usa el puerto 5080 en ambas rutas: no ejecutar Docker y `dotnet run` a la vez.

**Base de datos.** Ejecutar en orden los scripts de `db/init/` (`01` a `05`) en una instancia de SQL Server:

```
sqlcmd -S . -E -C -b -f 65001 -i db/init/01_database_and_logins.sql -v AppPassword="<clave>" ReaderPassword="<clave>"
sqlcmd -S . -E -C -b -f 65001 -i db/init/02_schemas.sql
sqlcmd -S . -E -C -b -f 65001 -i db/init/03_tables.sql
sqlcmd -S . -E -C -b -f 65001 -i db/init/04_seed_catalog.sql
sqlcmd -S . -E -C -b -f 65001 -i db/init/05_seed_users.sql
```

En SSMS: activar Query > SQLCMD Mode y definir las variables al inicio del `01` con `:setvar AppPassword "<clave>"`.

**Secretos** (`user-secrets`; no se versionan). Desde `backend/`, ajustando servidor y claves:

```
dotnet user-secrets set "ConnectionStrings:CatalogDb" "Server=localhost;Database=db_dev_catalogOrders;User Id=catalog_app;Password=<clave>;TrustServerCertificate=True" --project src/CatalogOrders.Api
dotnet user-secrets set "OrderService:ApiKey" "<api-key>" --project src/CatalogOrders.Api
dotnet user-secrets set "Jwt:Key" "<clave de 32 bytes o mas>" --project src/CatalogOrders.Api
dotnet user-secrets set "ConnectionStrings:CatalogReader" "Server=localhost;Database=db_dev_catalogOrders;User Id=order_reader;Password=<clave>;TrustServerCertificate=True" --project src/OrderProcessing.Service
dotnet user-secrets set "InternalApi:ApiKey" "<api-key>" --project src/OrderProcessing.Service
```

La clave JWT solo la usa la API. Si el SQL Server es el del compose, usar `Server=localhost,14330`.

**Ejecución.** En dos terminales, desde `backend/`:

```
dotnet run --project src/CatalogOrders.Api            # http://localhost:5080
dotnet run --project src/OrderProcessing.Service      # http://localhost:5090
```

## Usuarios de prueba

## Pruebas

## Decisiones de arquitectura

Ver `docs/decisiones-arquitectura.md`.
