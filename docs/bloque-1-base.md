# Bloque 1 — Base de la solución

Instrucciones para Claude Code. Reto VIKTALEA, versión 1.2 — 17/12/2026.

Cambios v1.2 (sección C): base de datos `db_dev_catalogOrders`, esquemas `Sec`, `Cat` y `Sale`; el `GRANT` a `order_reader` pasa a `02_schemas.sql`.
Cambios v1.1 (sección E): `db-init` usa la misma imagen de SQL Server y corre `db/init/run.sh` con los scripts 01 a 05; puertos locales para ejecutar sin Docker (D23).
Tiempo estimado: 2 h. Referencia obligatoria: `docs/decisiones-arquitectura.md`.

## Forma de trabajo

1. Lee `docs/decisiones-arquitectura.md` completo antes de empezar.
2. Trabaja por secciones (A → E). Antes de cada sección presenta un plan corto: archivos a crear y paquetes a agregar. Espera mi OK.
3. Al terminar cada sección, detente y lista lo que hiciste y cómo verificarlo. Yo ejecuto, reviso y hago el commit. No hagas commits.
4. Si algo de este documento choca con el de decisiones, pregunta; no decidas solo.
5. Nada de secretos en archivos versionados: connection strings, API key y clave JWT van en `user-secrets` (local) o en `.env` (Docker). Solo se versiona `.env.example`.

## Código de referencia (solo lectura)

- `C:\fuentes\cesmar\therahub\backend` — reutilizar adaptando nombres y quitando todo lo de tenant:
  - `src/TheraHub.Application/Abstractions/Results/*` (`Result`, `Error`, `ErrorType`, `Unit`)
  - `src/TheraHub.Api/Extensions/ResultExtensions.cs`
  - `src/TheraHub.Api/ExceptionHandling/GlobalExceptionHandler.cs`
  - `src/TheraHub.Domain/Common/BaseAuditableEntity.cs`
  - `src/TheraHub.Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs`
  - `src/TheraHub.Infrastructure/Persistence/Errors/*`
  - `src/TheraHub.Infrastructure/Mediator/FieldPath.cs` (para claves camelCase; el resto del mediator NO se usa)
- `C:\proyectos\DevTalles\BackendDotNET\learning-dotnet-backend` — Docker con SQL Server y estructura de catálogo en .NET 8.
- No copiar nada de los `appsettings*.json` de esas carpetas.

## Sección A — Estructura y configuración

```
/
├─ backend/
│  ├─ CatalogOrders.sln
│  ├─ global.json                 SDK 8.0.x, rollForward latestFeature
│  ├─ Directory.Build.props       net8.0, Nullable, ImplicitUsings
│  ├─ Directory.Packages.props    versiones centralizadas (CPM)
│  ├─ src/
│  │  ├─ CatalogOrders.Contracts         contratos API ↔ servicio interno
│  │  ├─ CatalogOrders.Domain            entidades y enums
│  │  ├─ CatalogOrders.Application       servicios de aplicación, validadores, Result
│  │  ├─ CatalogOrders.Infrastructure    EF Core, interceptor, cliente HTTP al servicio interno
│  │  ├─ CatalogOrders.Api               API principal (controllers)
│  │  └─ OrderProcessing.Service         servicio interno (minimal API, un solo proyecto)
│  └─ tests/
│     ├─ CatalogOrders.UnitTests
│     └─ CatalogOrders.IntegrationTests
├─ frontend/                      (bloque 4)
├─ db/init/                       scripts del contenedor db-init
├─ docs/
├─ http/                          archivos .http
├─ docker-compose.yml
├─ .env.example
├─ .gitattributes                 * text=auto
├─ .gitignore
└─ README.md                      (esqueleto; se completa en el bloque 6)
```

Referencias: Api → Application, Infrastructure, Contracts · Infrastructure → Application, Domain, Contracts · Application → Domain · OrderProcessing.Service → Contracts (nada más).

Crea también `CLAUDE.md` en la raíz con: estructura, comandos (build, run, test, compose), convenciones de la sección D y las reglas de "Forma de trabajo".

**Verificación:** `dotnet build backend/CatalogOrders.sln` sin errores ni warnings nuevos.

## Sección B — Base técnica reutilizada

- `Result`, `Error`, `ErrorType` en Application; `ResultExtensions` y `GlobalExceptionHandler` en la Api (ProblemDetails, RFC 9457).
- `BaseAuditableEntity` en Domain e `AuditableEntityInterceptor` en Infrastructure. El usuario sale de `ICurrentUser`; en este bloque implementarlo con un valor fijo `"system"` (el bloque 2 lo cambia por el claim del JWT).
- Traductor de errores de BD (índice único y FK) con mensajes en español.
- Filtro de endpoint para FluentValidation que devuelva ProblemDetails con errores por campo en camelCase.
- Middleware de correlation id: lee `X-Correlation-Id` o genera uno, lo devuelve en la respuesta y lo agrega al scope de logging.
- Logging con `AddJsonConsole` e `IncludeScopes = true` en ambos servicios.
- Swagger en ambos servicios (solo en Development y Docker).

**Verificación:** un endpoint temporal que devuelva un `Result` fallido responde ProblemDetails con el tipo y status correctos; el header `X-Correlation-Id` aparece en la respuesta y en el log.

## Sección C — Base de datos con scripts y mapeo EF Core

Sin migraciones de EF Core ni `EnsureCreated`. El esquema vive en `db/init/`, numerado y en orden de ejecución:

| Script | Contenido |
|---|---|
| `01_database_and_logins.sql` | Crea la BD `db_dev_catalogOrders` si no existe. Logins y usuarios `catalog_app` (`db_datareader` + `db_datawriter`) y `order_reader` (su permiso se otorga en `02_schemas.sql`). Contraseñas como variables de `sqlcmd` (`$(AppPassword)`, `$(ReaderPassword)`), nunca escritas en el script |
| `02_schemas.sql` | Esquemas `Sec`, `Cat`, `Sale` y `GRANT SELECT ON SCHEMA::Cat TO order_reader` |
| `03_tables.sql` | Tablas del modelo (sección 4 del documento de decisiones) |
| `04_seed_catalog.sql` | Roles, categorías y productos |
| `05_seed_users.sql` | Usuarios de prueba (se escribe en el bloque 2) |

Reglas de los scripts:
- Idempotentes: `IF NOT EXISTS` por objeto; los seeds insertan solo si la tabla está vacía. Volver a correr todos no falla ni duplica.
- `SET XACT_ABORT ON` y una transacción por script de datos.
- Convenciones de nombres de `C:\fuentes\cesmar\therahubv2\Therahub-DB\ConsoleDB\Scripts` (solo como referencia de estilo): `PK_`, `FK_<Tabla>_<Ref>`, `UQ_`, `IX_`, `CK_`, `DF_`; tablas y columnas en singular; FK `NO ACTION`.
- `CHECK` de precio > 0, stock >= 0, cantidad > 0 y estado (1, 2); `UQ` en `AppUser.UserName` y `Category.Name`; índices `IX_Product_CategoryId_IsActive` e `IX_Order_OrderDate`; `decimal(18,2)`; `datetimeoffset(7)` con `DF` a `SYSUTCDATETIME()`; `CreatedBy` con `DF 'system'`.
- Seed: roles 1 Admin y 2 Operador; 4 categorías (una inactiva sin productos activos); 12 productos con al menos uno con stock 0, uno inactivo y uno con stock 2 para probar el 409.

En la API:
- Entidades a mano y `IEntityTypeConfiguration` mapeadas a esas tablas (`ToTable("Product", "Cat")`, `ToTable("Order", "Sale")`, precisión, longitudes).
- La API no toca el esquema al arrancar; solo el health check verifica la conexión.

**Verificación:**
1. Los scripts corren en orden contra una instancia vacía sin errores, y una segunda corrida tampoco da errores ni duplica datos.
2. Un `GET` temporal de productos desde la API devuelve los 12 productos semilla (confirma el mapeo).

## Sección D — Convenciones del código

- Identificadores en inglés; mensajes al usuario en español.
- Controllers delgados: reciben, llaman al servicio de aplicación y traducen el `Result`. Sin reglas de negocio.
- Un servicio de aplicación por agregado (`CategoryService`, `ProductService`, `OrderService`), con interfaz.
- DTOs de entrada y salida separados de las entidades; mapeo manual (sin AutoMapper ni Mapster).
- Sin repositorios genéricos ni Unit of Work: Application usa `IApplicationDbContext`.
- Async en todo el acceso a datos, con `CancellationToken`.

## Sección E — Docker Compose y servicio interno vacío

Servicios:

| Servicio | Imagen | Puertos publicados | Notas |
|---|---|---|---|
| `sqlserver` | mcr.microsoft.com/mssql/server:2022-latest | 14330:1433 | Health check con `sqlcmd` |
| `db-init` | mcr.microsoft.com/mssql/server:2022-latest (la misma, ya trae `sqlcmd`) | — | Se ejecuta una vez tras el health check; corre `db/init/run.sh`, que ejecuta `01_*.sql` a `05_*.sql` en orden numérico |
| `api` | build de `CatalogOrders.Api` | 5080:8080 | Depende de que `db-init` termine bien |
| `order-service` | build de `OrderProcessing.Service` | ninguno (solo `expose`) | Solo accesible por la red interna |

`db-init` ejecuta `db/init/run.sh` (montado como volumen de solo lectura), que recorre `[0-9][0-9]_*.sql` en orden y llama a `/opt/mssql-tools18/bin/sqlcmd -S sqlserver -U sa -C -b -i <script>`:
- `-C` confía en el certificado autofirmado del servidor; `-b` hace que un error de T-SQL termine con código distinto de 0.
- Las contraseñas de `catalog_app` y `order_reader` se pasan con `-v AppPassword=... ReaderPassword=...` desde variables del `.env`.
- `set -e` en el script: si uno falla, el contenedor termina con código distinto de 0 y la API no arranca (`depends_on` con `condition: service_completed_successfully`).
- Agrega `*.sh text eol=lf` a `.gitattributes`: con CRLF el script falla dentro del contenedor Linux.
- Si `05_seed_users.sql` aún no existe, crea un archivo vacío con un comentario; se completa en el bloque 2.

La API se conecta como `catalog_app` y el servicio interno como `order_reader`; ninguno usa `sa`.

Ejecución sin Docker (D23):
- `launchSettings.json`: API en `http://localhost:5080` y servicio interno en `http://localhost:5090` (perfil `http`).
- `appsettings.Development.json` de la API: `OrderService:BaseUrl = http://localhost:5090`. En Docker se sobrescribe con la variable `OrderService__BaseUrl=http://order-service:8080`.
- `dotnet user-secrets init` en ambos proyectos; cadenas de conexión, API key y clave JWT van ahí. Deja los comandos `dotnet user-secrets set` anotados para el README del bloque 6.
- El README indicará correr los mismos scripts en orden con `sqlcmd -v` o SSMS (en modo SQLCMD por las variables).
- La API usa el puerto 5080 en ambas rutas, así que no corren a la vez Docker y `dotnet run`.

`OrderProcessing.Service` en este bloque solo expone `GET /health` y Swagger. El procesamiento va en el bloque 3.

Ambos servicios exponen `GET /health` (la API incluye el chequeo de BD).

**Verificación:**
1. `docker compose down -v && docker compose up --build` desde cero termina con los 4 servicios sanos (`db-init` con código 0). Un segundo `docker compose up` (sin `-v`) vuelve a correr `db-init` sin errores.
2. `GET http://localhost:5080/health` responde 200 y Swagger de la API abre.
5. Sin Docker: con la BD del compose arriba, `dotnet run` de ambos proyectos levanta la API en 5080 y el servicio interno en 5090 (`GET http://localhost:5090/health` responde 200).
3. Desde el host, el servicio interno no es accesible; desde el contenedor `api` sí (`curl http://order-service:8080/health`).
4. Conectado como `order_reader`, un `SELECT` sobre `Cat.Product` funciona y un `INSERT` falla por permisos.

## Fuera de este bloque

Login y JWT, CRUD, flujo de órdenes, frontend, pruebas (salvo que algo de la base necesite una prueba mínima para verificarse).

## Commits sugeridos

1. `chore: solution structure, central package management and repo settings` (A)
2. `feat: result pattern, error handling, validation filter and correlation id` (B)
3. `feat: database scripts, seed data and ef core mapping` (C + D)
4. `chore: docker compose with database init and internal service skeleton` (E)
