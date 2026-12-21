# Catálogo y órdenes

[![CI](https://github.com/cesmar/catalog-orders/actions/workflows/ci.yml/badge.svg)](https://github.com/cesmar/catalog-orders/actions/workflows/ci.yml)

Reto técnico VIKTALEA: un catálogo de categorías y productos, y el registro de órdenes con control de stock. Tiene una **API principal** (.NET 8), un **servicio interno** (.NET 8) que valida la orden y calcula sus importes, **SQL Server** y un frontend en **Angular**.

```
Angular ──HTTP + JWT──▶ API principal (.NET 8) ──HTTP + API key──▶ Servicio interno (.NET 8)
                              │                                          │
                              │ lectura y escritura (usuario app)        │ solo lectura (usuario order_reader)
                              └────────────────▶ SQL Server ◀────────────┘
```

- La **API principal** es dueña del flujo y de los datos: autenticación, permisos, CRUD, persistencia y errores HTTP.
- El **servicio interno** es dueño de la validación y del cálculo de la orden. No guarda datos ni atiende usuarios finales.

## Prerrequisitos

| Herramienta | Versión | Para qué |
|---|---|---|
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | reciente, con 2 GB o más de memoria para SQL Server | Ejecución con Docker y pruebas de integración |
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/8.0) | 8.0.4xx (lo fija `backend/global.json`) | Solo sin Docker y para las pruebas |
| [Node.js](https://nodejs.org/) | 22 LTS | Solo para ejecutar el frontend sin Docker |

No hace falta instalar Angular CLI: `npm ci` la trae dentro de `frontend/`.

## Inicio rápido con Docker (recomendado)

Necesitas Docker Desktop **abierto**. Todos los comandos de esta sección se ejecutan desde la **raíz del repositorio**: la carpeta que contiene `docker-compose.yml`, `.env.example` y `README.md`.

1. Clonar el repositorio y entrar a su carpeta (si ya lo tienes, solo el `cd`):

   ```powershell
   git clone https://github.com/cesmar/catalog-orders.git
   cd catalog-orders
   ```

2. Crear tu archivo `.env` copiando el de ejemplo. Se ejecuta en la raíz, donde está `.env.example`:

   ```powershell
   Copy-Item .env.example .env      # PowerShell (Windows)
   ```
   ```bash
   cp .env.example .env             # Bash (Linux, macOS, Git Bash)
   ```

   Después abrir el archivo `.env` con cualquier editor y **poner un valor en cada variable**. Cuatro vienen vacías y `JWT_SIGNING_KEY` trae un texto de ejemplo que debes reemplazar:

   | Variable | Qué poner |
   |---|---|
   | `SA_PASSWORD` | Contraseña del administrador de SQL Server. Mínimo 8 caracteres con mayúsculas, minúsculas y números |
   | `APP_DB_PASSWORD` | Contraseña del usuario `catalog_app` (la API) |
   | `READER_DB_PASSWORD` | Contraseña del usuario `order_reader` (el servicio interno, solo lectura) |
   | `ORDER_SERVICE_API_KEY` | Clave entre la API y el servicio interno. Mínimo 32 caracteres |
   | `JWT_SIGNING_KEY` | Clave para firmar los tokens. Mínimo 32 caracteres |

   El archivo `.env` no se versiona. Usa valores propios. Si falta alguna variable, `docker compose` se detiene y dice cuál.

3. Levantar todo, desde la misma raíz (la primera vez descarga imágenes y compila, unos minutos). Deja esa terminal abierta: muestra los logs.

   ```powershell
   docker compose up --build
   ```

   Esperar hasta ver en los logs que `api`, `order-service` y `frontend` están en marcha. Para comprobarlo, en **otra** terminal y también desde la raíz: `docker compose ps -a` (los servicios deben figurar como `healthy`; `db-init` termina solo y queda como `Exited (0)`).

4. Abrir en el navegador:

   | Qué | URL |
   |---|---|
   | **Aplicación (frontend)** | http://localhost:4200 |
   | Swagger de la API | http://localhost:5080/swagger |
   | Salud de la API | http://localhost:5080/health |
   | SQL Server (para un cliente SQL) | `localhost,14330` con el usuario `sa` |

   El servicio interno no publica puertos: solo la API lo alcanza, por la red de Compose.

Para detener, desde la raíz: `docker compose down`. Para empezar con la base de datos limpia: `docker compose down -v`.

## Ejecución sin Docker

Los comandos indican **desde qué carpeta** se ejecutan: la **raíz** del repositorio (donde está `docker-compose.yml`), `backend/` o `frontend/`. La API usa el puerto 5080 también aquí: **no ejecutes Docker y `dotnet run` a la vez**. Si aún no clonaste el repositorio: `git clone https://github.com/cesmar/catalog-orders.git` y `cd catalog-orders`.

**1. Base de datos** (desde la **raíz**; las rutas `db/init/...` son relativas a ella). Hace falta un SQL Server local, o solo el contenedor: `docker compose up -d sqlserver` (necesita el `.env` del paso anterior; queda en `localhost,14330`). Ejecutar en orden los scripts de `db/init/` (`01` a `05`), eligiendo tú las contraseñas de `catalog_app` y `order_reader` (las mismas que usarás en los secretos del paso 2):

```powershell
sqlcmd -S . -E -C -b -f 65001 -i db/init/01_database_and_logins.sql -v AppPassword="<clave>" ReaderPassword="<clave>"
sqlcmd -S . -E -C -b -f 65001 -i db/init/02_schemas.sql
sqlcmd -S . -E -C -b -f 65001 -i db/init/03_tables.sql
sqlcmd -S . -E -C -b -f 65001 -i db/init/04_seed_catalog.sql
sqlcmd -S . -E -C -b -f 65001 -i db/init/05_seed_users.sql
```

Con el contenedor, cambiar `-S . -E` por `-S localhost,14330 -U sa -P "<SA_PASSWORD>"` en cada comando.
En SSMS: activar Query > SQLCMD Mode y definir las variables al inicio del `01` con `:setvar AppPassword "<clave>"`.

**2. Secretos** (`user-secrets`, no se versionan). Desde la carpeta **`backend/`** (`cd backend`), con tu servidor y tus claves. Las contraseñas son las del paso 1. La API key debe ser igual en ambos servicios y tener 32 caracteres o más:

```powershell
dotnet user-secrets set "ConnectionStrings:CatalogDb" "Server=localhost;Database=db_dev_catalogOrders;User Id=catalog_app;Password=<clave>;TrustServerCertificate=True" --project src/CatalogOrders.Api
dotnet user-secrets set "OrderService:ApiKey" "<api-key>" --project src/CatalogOrders.Api
dotnet user-secrets set "Jwt:Key" "<clave de 32 caracteres o más>" --project src/CatalogOrders.Api
dotnet user-secrets set "ConnectionStrings:CatalogReader" "Server=localhost;Database=db_dev_catalogOrders;User Id=order_reader;Password=<clave>;TrustServerCertificate=True" --project src/OrderProcessing.Service
dotnet user-secrets set "InternalApi:ApiKey" "<api-key>" --project src/OrderProcessing.Service
```

Si el SQL Server es el del compose, usar `Server=localhost,14330`.

**3. Ejecutar.** Abre **tres terminales**, una por programa, y déjalas abiertas:

```powershell
# Terminal 1: desde la carpeta backend/
dotnet run --project src/CatalogOrders.Api            # http://localhost:5080

# Terminal 2: desde la carpeta backend/
dotnet run --project src/OrderProcessing.Service      # http://localhost:5090

# Terminal 3: desde la carpeta frontend/ (la primera vez npm ci instala las dependencias)
npm ci
npm start                                             # http://localhost:4200
```

Cuando las tres estén en marcha, abrir http://localhost:4200.

El frontend reenvía `/api` a `http://localhost:5080` con un proxy de desarrollo (`frontend/proxy.conf.json`).

## Usuarios de prueba

Datos de prueba, sin valor fuera de este proyecto (supuesto S8).

| Usuario | Contraseña | Rol | Puede |
|---|---|---|---|
| `admin` | `Admin123!` | Admin | Todo: consultar, crear, editar, activar y desactivar categorías y productos, registrar y **anular** órdenes |
| `operador` | `Operador123!` | Operador | Consultar y **registrar órdenes**. No modifica el catálogo ni anula órdenes |

Los permisos se aplican en la API (políticas `CatalogWrite`, `OrderWrite` y `OrderCancel`). La interfaz solo oculta lo que no corresponde.

## Datos semilla

4 categorías y 12 productos. Sirven para probar las reglas:

| Caso | Dónde |
|---|---|
| **Sin stock (0)** | Webcam Logitech C920 |
| **Stock bajo (2)** | Laptop Gamer ASUS TUF |
| **Producto inactivo** | Impresora Epson L3250 |
| **Categoría inactiva** | Descontinuados (sin productos) |
| Stock normal | El resto: Laptop Lenovo IdeaPad 15, Monitor LG 24", Mouse Logitech M170, etc. |

## Flujo de una orden

1. El frontend envía `POST /api/orders` con `items: [{ productId, quantity }]` y el token.
2. La API valida el token, el permiso (`OrderWrite`) y el formato.
3. La API llama al servicio interno (`POST /internal/orders/process`) con la API key y el correlation id.
4. El servicio interno valida: al menos un ítem, cantidades mayores a 0, sin productos repetidos, productos existentes y activos, stock suficiente. Lee los precios y calcula subtotales y total.
5. Si hay errores, responde 422 y la API los traduce.
6. Si todo está bien, la API abre una **transacción**: guarda la orden y su detalle con los importes calculados, y descuenta el stock con un `UPDATE` **condicional** (solo si todavía alcanza). Si algún descuento falla, revierte todo.
7. La API responde 201 con la orden.

| Código | Cuándo |
|---|---|
| **201** | Orden registrada |
| **400** | Orden mal formada: sin ítems, cantidad 0 o producto repetido |
| **409** | Producto inexistente o inactivo, stock insuficiente, o el stock cambió mientras se guardaba |
| **503** | El servicio interno no responde. La respuesta no expone detalles internos |

Una orden se anula con `POST /api/orders/{id}/cancel` (solo Admin): cambia a Anulada y devuelve el stock.

## Cómo probar la API

- **Swagger:** http://localhost:5080/swagger. Hacer `POST /api/auth/login`, copiar el `accessToken`, pulsar **Authorize** y pegarlo (solo el token, sin `Bearer`).
- **Archivos `http/`:** `auth.http`, `categories.http`, `products.http`, `orders.http` y `order-service.http`, para VS Code (extensión REST Client) o Visual Studio. Enviar primero el `login` de `auth.http`: las demás peticiones reutilizan su token. En `order-service.http` hay que reemplazar `CAMBIAR` por tu `ORDER_SERVICE_API_KEY`, sin guardar la real en el archivo versionado.
- **Correlation id:** cada respuesta trae el header `X-Correlation-Id`, el mismo que aparece en los logs de la API y del servicio interno para esa orden.

## Pruebas

```powershell
dotnet test backend/CatalogOrders.sln
```

| Tipo | Cantidad | Qué cubren | Necesitan |
|---|---|---|---|
| Unitarias | 14 | Reglas del procesador de órdenes, validadores y fechas de Lima | Nada. Menos de 1 s |
| Integración | 9 | Login, permisos y registro de órdenes contra un SQL Server real, con el servicio interno simulado | **Docker abierto** (Testcontainers). La primera vez descarga la imagen. Unos 30 s en total |

El **frontend** no tiene pruebas unitarias: se verifica con `npm run build` (en `frontend/`) y con el recorrido manual de `docs/e2e-checklist.md`.

## Integración continua

El workflow [`.github/workflows/ci.yml`](.github/workflows/ci.yml) corre en cada `push` a `main`, en cada pull request hacia `main` y a pedido desde la pestaña Actions. Tiene tres jobs en paralelo, cada uno en una máquina limpia, sin secretos:

| Job | Qué hace | Duración aprox. |
|---|---|---|
| `backend` | `restore`, `build` en Release, pruebas unitarias y pruebas de integración (Testcontainers). Guarda los `.trx` como artefacto `test-results` | 1 min 8 s |
| `frontend` | `npm ci` y `npm run build` en `frontend/` | 22 s |
| `docker` | Genera un `.env` aleatorio, valida el compose y construye las imágenes | 40 s |

La corrida completa tarda alrededor de 1 min 15 s. `main` solo acepta cambios por pull request con los tres checks en verde (ruleset `main-protection`: sin push directo ni force push, y la rama debe estar al día).

Para correr lo mismo en local, desde la raíz: `dotnet build backend/CatalogOrders.sln -c Release`, `dotnet test backend/CatalogOrders.sln -c Release --no-build`, `npm ci && npm run build` en `frontend/` y `docker compose build`.

## Estructura del repositorio

```
.github/        Workflow de CI (GitHub Actions)
backend/        Solución .NET 8
  src/CatalogOrders.Contracts       Contratos entre la API y el servicio interno
  src/CatalogOrders.Domain          Entidades y enums
  src/CatalogOrders.Application     Servicios, validadores y Result
  src/CatalogOrders.Infrastructure  EF Core, cliente HTTP al servicio interno
  src/CatalogOrders.Api             API principal (controllers)
  src/OrderProcessing.Service       Servicio interno (minimal API)
  tests/                            Pruebas unitarias y de integración
frontend/       Angular (con Dockerfile y nginx para Docker)
db/init/        Scripts T-SQL numerados y run.sh que los ejecuta
http/           Archivos .http para probar la API
docs/           Decisiones, bloques de trabajo, uso de IA y checklist E2E
docker-compose.yml, .env.example
```

## Documentación

- [`docs/decisiones-arquitectura.md`](docs/decisiones-arquitectura.md): decisiones, supuestos y deuda técnica.
- [`docs/uso-de-ia.md`](docs/uso-de-ia.md): cómo se usó la IA en el proyecto.
- [`docs/e2e-checklist.md`](docs/e2e-checklist.md): recorrido manual completo, ya ejecutado.
- `docs/bloque-N-*.md`: el plan de cada etapa de construcción.

## Problemas comunes

| Síntoma | Causa y solución |
|---|---|
| `port is already allocated` o la API no arranca | Hay otro programa en el 5080, 4200 o 14330. Docker y `dotnet run` usan los mismos puertos: cierra uno de los dos |
| `db-init` falla con errores de `\r` | `run.sh` quedó con finales de línea CRLF. El repositorio lo fuerza a LF (`.gitattributes`); si lo copiaste a mano, conviértelo |
| SQL Server se reinicia o no queda `healthy` | Docker Desktop necesita al menos 2 GB de memoria. Súbela en Settings > Resources |
| `sqlcmd` rechaza el certificado | Agrega `-C`, que confía en el certificado autofirmado del contenedor |
| Cambié las contraseñas del `.env` y la base ya existe | La base conserva las anteriores. `docker compose down -v` y vuelve a levantar |
| `dotnet test` falla con "file is locked" | Tu API o el servicio interno están corriendo desde Visual Studio y bloquean los `.dll`. Ciérralos |
| Las pruebas de integración fallan al iniciar | Docker Desktop no está abierto |
| El frontend en `localhost:4200` no carga datos | La API no está en el 5080, o `npm start` y Docker están activos a la vez |
