# CLAUDE.md

Reto VIKTALEA: catálogo y órdenes. API principal (.NET 8) + servicio interno (.NET 8) + SQL Server + Angular.
Referencias obligatorias: `docs/decisiones-arquitectura.md` y `docs/bloque-N-*.md`.

## Estructura

```
backend/            solución .NET 8 (CatalogOrders.sln, global.json, Directory.*.props, CPM)
  src/CatalogOrders.Contracts        contratos API <-> servicio interno
  src/CatalogOrders.Domain           entidades y enums
  src/CatalogOrders.Application      servicios de aplicación, validadores, Result
  src/CatalogOrders.Infrastructure   EF Core, interceptor, cliente HTTP al servicio interno
  src/CatalogOrders.Api              API principal (controllers)
  src/OrderProcessing.Service        servicio interno (minimal API)
  tests/CatalogOrders.UnitTests
  tests/CatalogOrders.IntegrationTests
frontend/           Angular (bloque 4)
db/init/            scripts T-SQL numerados + run.sh del contenedor db-init
http/               archivos .http
docs/               decisiones y bloques
```

Referencias: Api -> Application, Infrastructure, Contracts · Infrastructure -> Application, Domain, Contracts · Application -> Domain · OrderProcessing.Service -> Contracts (nada más).

## Comandos

- Build: `dotnet build backend/CatalogOrders.sln`
- Run API: `dotnet run --project backend/src/CatalogOrders.Api` (http://localhost:5080)
- Run servicio interno: `dotnet run --project backend/src/OrderProcessing.Service` (http://localhost:5090)
- Test: `dotnet test backend/CatalogOrders.sln` (integración requiere Docker)
- Compose: `docker compose up --build` · reset: `docker compose down -v`
- CI: `.github/workflows/ci.yml` (jobs `backend`, `frontend`, `docker`; son los checks obligatorios del ruleset de `main`). Lo mismo en local, desde la raíz: `dotnet build backend/CatalogOrders.sln -c Release` · `dotnet test backend/CatalogOrders.sln -c Release --no-build` · `npm ci && npm run build` en `frontend/` · `docker compose build`

## Convenciones

- Identificadores en inglés; mensajes al usuario en español.
- Controllers delgados: reciben, llaman al servicio de aplicación, traducen el `Result`. Sin reglas de negocio.
- Un servicio de aplicación por agregado (`CategoryService`, `ProductService`, `OrderService`), con interfaz.
- DTOs de entrada y salida separados de las entidades; mapeo manual (sin AutoMapper ni Mapster).
- Sin repositorios genéricos ni Unit of Work: Application usa `IApplicationDbContext`.
- Async en todo el acceso a datos, con `CancellationToken`.
- Paquetes: versiones solo en `backend/Directory.Packages.props`.

## Forma de trabajo

1. Leer `docs/decisiones-arquitectura.md` completo antes de empezar un bloque.
2. Trabajar por secciones. Antes de cada una, presentar plan corto (archivos y paquetes) y esperar OK.
3. Al terminar cada sección, detenerse y listar lo hecho y cómo verificarlo. El usuario ejecuta, revisa y hace el commit. No hacer commits.
4. Si el documento del bloque choca con el de decisiones, preguntar; no decidir solo.
5. Nada de secretos en archivos versionados: connection strings, API key y clave JWT van en `user-secrets` (local) o `.env` (Docker). Solo se versiona `.env.example`.
6. Todo cambio, incluidos los de docs, va en una rama con PR. Nunca push directo a `main`. No fusionar PR ni activar auto-merge sin orden del usuario.
