# Bloque 2 — Autenticación y catálogo

Instrucciones para Claude Code. Reto VIKTALEA, versión 1 — 17/12/2026.
Tiempo estimado: 3 h (jue 13:30–16:30). Referencia obligatoria: `docs/decisiones-arquitectura.md` v1.2 (D10, D11, D13–D15, D17, D20 y sección 3).

## Forma de trabajo

1. Lee `docs/decisiones-arquitectura.md` y `CLAUDE.md` antes de empezar.
2. Trabaja por secciones (A → F). Antes de cada sección presenta un plan corto: archivos a crear o modificar y paquetes a agregar. Espera mi OK.
3. Al terminar cada sección, detente y lista lo que hiciste y cómo verificarlo. Yo ejecuto, reviso y hago el commit. No hagas commits.
4. Si algo de este documento choca con el de decisiones o con lo construido en el bloque 1, pregunta; no decidas solo.
5. Nada de secretos en archivos versionados: la clave JWT va en `user-secrets` (local) y en `.env` (Docker). Solo se versiona `.env.example` con valores de ejemplo.
6. Respeta las convenciones de la sección D del bloque 1 (controllers delgados, un servicio por agregado, DTO con mapeo manual, `IApplicationDbContext`, async con `CancellationToken`).

## Código de referencia (solo lectura)

- `C:\proyectos\DevTalles\BackendDotNET\learning-dotnet-backend` — JWT con roles y CRUD de catálogo en .NET 8. Tomar la idea, no el código literal. No abrir el archivo de notas (tiene credenciales).
- `C:\fuentes\cesmar\therahub\backend` — si existe una implementación de usuario actual (`ICurrentUser` o similar) o de configuración JWT, reutilizarla adaptando nombres y quitando todo lo de tenant.
- No copiar nada de los `appsettings*.json` de esas carpetas.

## Sección A — Login con JWT (≈ 45 min)

Paquetes: `Microsoft.AspNetCore.Authentication.JwtBearer` (8.0.x) y `BCrypt.Net-Next`, con versión en `Directory.Packages.props`.

**Configuración**
- `JwtOptions` (`Issuer`, `Audience`, `Key`, `ExpirationMinutes = 60`) enlazado a la sección `Jwt` con `ValidateOnStart()`. Validar que `Key` tenga al menos 32 bytes; si no, la API no arranca.
- `Jwt:Key` en `user-secrets` y en `.env` (`Jwt__Key`). Agregar la variable a `.env.example` con un valor de ejemplo evidente.

**Abstracciones (Application) e implementaciones (Infrastructure)**
- `IPasswordHasher` (`Verify(password, hash)`) → implementación con BCrypt.
- `ITokenService` (`CreateToken(AppUser, roleName)` → token y fecha de expiración) → implementación con `JwtSecurityTokenHandler` o `JsonWebTokenHandler`.
- Claims del token: `sub` (Id), `unique_name` (UserName), `name` (FullName), `role` (nombre del rol), `jti`.

**`AuthService.LoginAsync(LoginRequest, ct)`**
- Busca el usuario por `UserName` con su rol.
- Si no existe, está inactivo o la contraseña no coincide, devuelve el mismo error: 401 `"Usuario o contraseña incorrectos"`. No revelar cuál de las tres falló.
- Si el usuario no existe, verificar igual contra un hash fijo para que el tiempo de respuesta no delate qué usuarios existen.
- Si `ErrorType` no tiene `Unauthorized`, agrégalo y mapéalo a 401 en `ResultExtensions`.

**Endpoints (`AuthController`)**
- `POST /api/auth/login` (`[AllowAnonymous]`) → 200 `{ accessToken, expiresAt, user: { userName, fullName, role } }`.
- `GET /api/auth/me` → datos del usuario actual leídos de los claims (lo usa el frontend al recargar la página).
- Validador de `LoginRequest`: `userName` y `password` obligatorios, longitudes máximas según `03_tables.sql`.

**Pipeline**
- `AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)`: validar issuer, audience, lifetime y firma; `ClockSkew` de 30 s; `MapInboundClaims = false`; `NameClaimType = "unique_name"` y `RoleClaimType = "role"`.
- Fallback policy `RequireAuthenticatedUser()`: todo exige token salvo lo marcado con `AllowAnonymous` (login, `/health`, Swagger).
- 401 y 403 sin cuerpo deben salir como ProblemDetails: `AddProblemDetails()` + `UseStatusCodePages()` si el bloque 1 no lo dejó así.
- Swagger con esquema Bearer para probar con el botón Authorize.

**Usuarios semilla: `db/init/05_seed_users.sql`**
- Idempotente: inserta cada usuario solo si su `UserName` no existe. `SET XACT_ABORT ON` y una transacción.
- Datos de prueba (S8), documentados en el README del bloque 6:

| UserName | Contraseña | Rol | FullName |
|---|---|---|---|
| `admin` | `Admin123!` | 1 Admin | Administrador de prueba |
| `operador` | `Operador123!` | 2 Operador | Operador de prueba |

- Hashes BCrypt (work factor 11) ya generados y verificados; úsalos tal cual:
  - `admin`: `$2a$11$ujF7HT7EgEGbOLvB./fBRuJX8rsb59nEGi0PlOluoPaNHgnwV2WRO`
  - `operador`: `$2a$11$Wz3rSKEz0G7cP5BVgFbEMOypU/fRD1KdmyG24sXFawHlpN6RpIk.C`
- `CreatedBy = 'system'`.

**Verificación**
1. Volver a correr `db-init` (o los scripts con `sqlcmd`) no da errores ni duplica usuarios.
2. Login con `admin` / `Admin123!` → 200 con token; en jwt.io se ven los claims `sub`, `unique_name`, `name` y `role`.
3. Contraseña errónea y usuario inexistente → 401 con el mismo mensaje.
4. `GET /api/auth/me` sin token → 401 ProblemDetails; con token → 200.
5. `GET /health` sigue respondiendo 200 sin token.

## Sección B — Usuario actual, roles y policies (≈ 25 min)

**`ICurrentUser`**
- Reemplaza la implementación fija `"system"` del bloque 1 por `CurrentUser` en la Api, con `IHttpContextAccessor`.
- Expone `UserId` (`sub`), `UserName` (`unique_name`) y `IsAuthenticated`. Sin `HttpContext` o sin usuario autenticado devuelve `"system"` como `UserName`.
- El `AuditableEntityInterceptor` guarda el `UserName` en `CreatedBy` y `UpdatedBy` (legible en la auditoría y en la pantalla de detalle).

**Roles y policies (sección 3 del documento de decisiones)**
- Constantes en un solo lugar: `Roles.Admin = "Admin"`, `Roles.Operator = "Operador"` (deben coincidir con `Sec.Role.Name` del seed) y `Policies.CatalogWrite`, `Policies.OrderWrite`, `Policies.OrderCancel`.
- Registro en una extensión `AddAuthorizationPolicies()`:
  - `CatalogWrite` → Admin.
  - `OrderWrite` → Admin, Operador.
  - `OrderCancel` → Admin.
- `OrderWrite` y `OrderCancel` se registran ahora y se usan en el bloque 3.

**Verificación**
1. Un `GET` autenticado de catálogo funciona con ambos usuarios.
2. Con el token de `operador`, un endpoint con `CatalogWrite` responde 403 ProblemDetails (se prueba en las secciones D y E).

## Sección C — Paginación y consultas base (≈ 15 min)

- `PagedRequest` (`page = 1`, `pageSize = 10`) y `PagedResult<T>` (`items`, `page`, `pageSize`, `totalCount`) en Application (D20). Se reutilizan en órdenes (D21).
- Validador común: `page ≥ 1`, `pageSize` de 1 a 50 → 400 con error por campo.
- Extensión `ToPagedResultAsync(IQueryable<T>, PagedRequest, ct)` que cuenta y pagina (`Skip/Take`) sobre una consulta ya ordenada.
- Consultas con `AsNoTracking()` y proyección `Select` directa al DTO.

**Verificación:** se comprueba con las listas de las secciones D y E (`pageSize=51` → 400).

## Sección D — Categorías (≈ 40 min)

Endpoints (`CategoriesController`, ruta `/api/categories`):

| Método y ruta | Policy | Respuesta |
|---|---|---|
| `GET /api/categories?name=&isActive=&page=&pageSize=` | autenticado | 200 `PagedResult<CategoryDto>`, orden por nombre |
| `GET /api/categories/{id}` | autenticado | 200 `CategoryDto` o 404 |
| `POST /api/categories` | `CatalogWrite` | 201 con `Location` y el DTO; nace activa |
| `PUT /api/categories/{id}` | `CatalogWrite` | 200 con el DTO, 404 si no existe |
| `POST /api/categories/{id}/deactivate` | `CatalogWrite` | 204 |
| `POST /api/categories/{id}/activate` | `CatalogWrite` | 204 |

- `CategoryDto`: `id`, `name`, `isActive`, `activeProductCount` (lo usa el frontend para avisar antes de desactivar).
- `name` filtra con "contiene", sin distinguir mayúsculas.

Reglas en `CategoryService`:
- `name` obligatorio, sin espacios al inicio ni al final, longitud máxima según `03_tables.sql` (FluentValidation).
- Nombre duplicado → 409 `"Ya existe una categoría con el nombre '{name}'"`. Se valida antes de guardar; el traductor de errores de BD del bloque 1 cubre la carrera con el índice único.
- **D11:** desactivar una categoría con productos activos → 409 `"La categoría tiene {n} productos activos. Desactívalos o muévelos antes de desactivarla."`.
- Activar o desactivar algo que ya está en ese estado → 204 sin cambios (idempotente).

**Verificación**
1. Listado con filtros y paginación; `pageSize=51` → 400.
2. Crear con nombre duplicado → 409; con nombre vacío → 400 con error en `name`.
3. Desactivar una categoría con productos activos del seed → 409 con el mensaje; la categoría inactiva del seed se activa y desactiva sin error.
4. Con el token de `operador`, `POST` → 403.
5. `CreatedBy` y `UpdatedBy` en la BD muestran `admin`.

## Sección E — Productos (≈ 45 min)

Endpoints (`ProductsController`, ruta `/api/products`):

| Método y ruta | Policy | Respuesta |
|---|---|---|
| `GET /api/products?name=&categoryId=&isActive=&inStock=&page=&pageSize=` | autenticado | 200 `PagedResult<ProductListItemDto>`, orden por nombre |
| `GET /api/products/{id}` | autenticado | 200 `ProductDetailDto` o 404 |
| `POST /api/products` | `CatalogWrite` | 201 con `Location` y el detalle; nace activo |
| `PUT /api/products/{id}` | `CatalogWrite` | 200 con el detalle |
| `POST /api/products/{id}/deactivate` | `CatalogWrite` | 204 |
| `POST /api/products/{id}/activate` | `CatalogWrite` | 204 |

- `ProductListItemDto`: `id`, `name`, `price`, `stock`, `categoryId`, `categoryName`, `isActive`.
- `ProductDetailDto`: lo anterior + `description`, `createdAt`, `createdBy`, `updatedAt`, `updatedBy` (la pantalla de detalle muestra la auditoría).
- `inStock=true` devuelve solo productos con `Stock > 0` (lo usa el buscador de la pantalla de orden).

Validador de crear y editar (FluentValidation, claves camelCase):
- `name` obligatorio; `name` y `description` con longitudes máximas según `03_tables.sql`.
- `price > 0` y con 2 decimales como máximo.
- `stock ≥ 0`.
- `categoryId > 0`.

Reglas en `ProductService`:
- Categoría inexistente → 400 con error en `categoryId`: `"La categoría no existe"`.
- **D11:** crear, editar o activar un producto en una categoría inactiva → 409 `"La categoría '{name}' está inactiva"`. Editar un producto inactivo en una categoría inactiva sí se permite (no cambia nada visible).
- Activar o desactivar algo que ya está en ese estado → 204 sin cambios.
- El `PUT` fija el stock de forma absoluta. Si coincide con una orden concurrente puede pisar el descuento; se acepta y ya figura en deuda técnica (`rowversion`). Déjalo anotado en un comentario breve en el servicio.

**Verificación**
1. Filtros combinados (nombre + categoría + estado) y paginación devuelven lo esperado con el seed.
2. Precio 0, stock −1 o sin categoría → 400 con errores en `price`, `stock` y `categoryId`.
3. Crear un producto en la categoría inactiva del seed → 409.
4. Desactivar todos los productos activos de una categoría y luego desactivarla → 204.
5. Con el token de `operador`, `POST /api/products` → 403 (es uno de los casos de integración de D22).
6. El detalle muestra `createdBy` y `updatedBy` correctos tras editar.

## Sección F — Archivos `.http` y Swagger (≈ 10 min)

- `http/auth.http`, `http/categories.http` y `http/products.http`, con `@baseUrl = http://localhost:5080`.
- Cada archivo empieza con el login (`# @name login`) y usa `{{login.response.body.accessToken}}` en el header `Authorization`.
- Incluir los casos felices y los de error de las verificaciones (400, 401, 403, 404, 409), con un comentario de una línea sobre qué se espera.
- Swagger: comentarios XML en los controllers y `[ProducesResponseType]` para los códigos que devuelve cada endpoint.

**Verificación:** todas las peticiones de los tres archivos responden lo que dice su comentario, desde Visual Studio, Rider o la extensión REST Client.

## Fuera de este bloque

Órdenes y servicio interno (bloque 3), frontend (bloque 4), pruebas automatizadas (bloque 5; aquí no se escriben), README completo (bloque 6), refresh token.

## Commits sugeridos

1. `feat: jwt login, password hashing and seed users` (A)
2. `feat: current user from jwt claims and authorization policies` (B)
3. `feat: paged queries and categories crud with business rules` (C + D)
4. `feat: products crud with filters, pagination and audit` (E)
5. `docs: http files and swagger annotations for auth and catalog` (F)
