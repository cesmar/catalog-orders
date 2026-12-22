# Decisiones de arquitectura y supuestos

Reto técnico VIKTALEA — Catálogo y órdenes con arquitectura multi-servicio
Versión 1.8 — 21/12/2026 (después de la entrega `v1.0`)

Cambios v1.8: D26 (CI con GitHub Actions y protección de `main`). La sección 7 marca el pipeline de CI como hecho y agrega las mejoras pendientes del CI. La sección 9 agrega la fila "CI". No cambia ninguna decisión técnica anterior.
Cambios v1.7: versión final de la entrega. D22 y D23 reflejan lo construido (14 pruebas unitarias y 9 de integración; nombres de las secciones del README), la sección 7 lista la deuda real que quedó y se agrega la sección 9, que relaciona cada punto del enunciado con dónde está y cómo verificarlo.
Cambios v1.6: ajustes de interfaz del frontend acordados con Carlos durante el bloque 4 (sección 8): filtros de las listas con botón Buscar, acciones con Ver detalle, confirmación al guardar y al quitar líneas con botones Sí y No, y modal informativo al expirar la sesión. No cambia ninguna decisión técnica.
Cambios v1.5: D25 (fechas en el frontend con desfase fijo -0500), confirmado por Carlos el 18/12 10:33; cierra el supuesto F3 del bloque 4.
Cambios v1.4: D24 (Angular 22 con Angular Material), confirmado por Carlos el 18/12 08:20; cierra los supuestos F1 y F2 del bloque 4.

Cambios v1.3: esquemas `Cat` y `Sale` (antes `Catalog` y `Sales`) y base de datos `db_dev_catalogOrders`, alineados con los scripts de `db/init/`; índices de `OrderDetail` en la sección 4.

Cambios v1.2: D21 (filtro y paginación de órdenes), D22 (estrategia de pruebas), D23 (ejecución sin Docker), sección 8 (pantallas del frontend), CI como opcional.

## 1. Vista general

```
Angular ──HTTP + JWT──▶ API principal (.NET 8) ──HTTP + API key──▶ Servicio interno (.NET 8)
                              │                                          │
                              │ lectura y escritura (usuario app)        │ solo lectura (usuario order_reader)
                              └────────────────▶ SQL Server ◀────────────┘
```

| Componente | Responsabilidad | No hace |
|---|---|---|
| Frontend (Angular) | Login, sesión, pantallas de categorías, productos, registro y detalle de órdenes, validaciones de formulario | Llamar al servicio interno, calcular totales |
| API principal | Autenticación y autorización, CRUD, consultas, orquestación del registro de órdenes, persistencia, errores HTTP, auditoría | Calcular importes ni decidir si hay stock para una orden |
| Servicio interno | Validar la orden (ítems, cantidades, productos, stock) y calcular subtotales y total | Guardar datos, atender usuarios finales |
| SQL Server | Persistir todo; inicialización reproducible con Docker Compose | — |

Frase resumen: la API principal es dueña del flujo y de los datos; el servicio interno es dueño del cálculo y la validación de la orden.

## 2. Decisiones

| N.° | Decisión | Alternativas descartadas | Motivo |
|---|---|---|---|
| D1 | .NET 8 en ambos servicios, SDK fijado con `global.json` | .NET 10 | Lo exige el enunciado (ver supuesto S6) |
| D2 | El servicio interno lee precios y stock directamente de la BD, con un usuario de solo lectura (`SELECT` sobre el esquema `Cat`) | (a) Que la API le envíe precios y stock: el servicio quedaría como calculadora sin información propia. (b) Que el servicio llame a la API: dependencia circular | Cumple "obtener información necesaria para el cálculo" sin acoplar los servicios por HTTP en ambos sentidos. El costo, BD compartida, se acota con mínimo privilegio |
| D3 | El servicio interno usa Dapper con una consulta propia; no referencia el `DbContext` ni las entidades de la API | Compartir el proyecto de infraestructura | Mantiene los servicios independientes en código; solo comparten el contrato |
| D4 | Contratos entre servicios en un proyecto `Contracts` compartido | Cliente generado desde OpenAPI | Detecta en compilación los cambios de contrato. Para dos servicios en un mismo repositorio no compensa generar código |
| D5 | Comunicación por HTTP/JSON con `HttpClient` tipado, timeout y resiliencia estándar (`Microsoft.Extensions.Http.Resilience`) | gRPC, mensajería | Lo más simple de demostrar y probar. El reintento es seguro porque procesar una orden no tiene efectos secundarios |
| D6 | Protección entre servicios: header `X-Api-Key` comparado en tiempo constante + el servicio interno no publica puertos en Docker Compose | JWT con client credentials, mTLS | Proporcional al reto: dos capas (secreto compartido y aislamiento de red) sin depender de un proveedor de identidad |
| D7 | Stock: se descuenta al registrar la orden con `UPDATE ... WHERE Stock >= @cantidad` dentro de la transacción que guarda la orden. Si alguna fila no se actualiza, se revierte todo y se responde 409 | Confiar solo en la validación previa del servicio interno | Entre la validación y el guardado otra orden puede consumir el stock; el `UPDATE` condicional cierra esa ventana sin bloqueos explícitos |
| D8 | El detalle guarda nombre y precio unitario del producto al momento de la orden | Leer el precio actual del producto | Un cambio de precio posterior no altera órdenes ya registradas |
| D9 | Estados de orden: `Registrada` (1) y `Anulada` (2), `tinyint` + `CHECK` y enum en C#. Anular devuelve el stock en la misma transacción. Solo se anula una orden `Registrada` | Tabla de estados; un solo estado | Dos estados cubren el ciclo mínimo; una tabla de estados no aporta en este tamaño |
| D10 | Roles en BD (`Role` con IDs fijos, `AppUser.RoleId`, un rol por usuario). Permisos como policies en código | Tabla de permisos | La matriz vive en un solo lugar (registro de policies) sin modelar permisos que el reto no pide |
| D11 | Categoría con productos activos: no se puede desactivar (409). Tampoco se puede crear ni activar un producto en una categoría inactiva. No hay borrado físico | Desactivar en cascada | Es la opción que el enunciado propone por defecto; una cascada exigiría reglas de reactivación |
| D12 | Reglas de negocio en servicios de aplicación (API) y en el procesador de órdenes (servicio interno); controllers solo traducen HTTP | MediatR, mediator propio | Son unos 12 casos de uso y uno solo complejo; un mediator agrega indirección que no paga su costo aquí. MediatR además cambió de licencia desde la v13 |
| D13 | Resultados con `Result<T>` y `Error` (código, mensaje, tipo, campos), traducidos a ProblemDetails (RFC 9457). Excepciones no controladas en un manejador global | Excepciones para flujo de negocio | Respuestas uniformes; el frontend muestra errores por campo y mensajes funcionales |
| D14 | Validación de entrada con FluentValidation en un filtro de endpoint; claves de error en camelCase | Data annotations | Reglas legibles y probables; mismas claves que usa el formulario de Angular |
| D15 | Auditoría: `CreatedAt/By` y `UpdatedAt/By` (`datetimeoffset`, usuario del JWT) en `Category`, `Product`, `Order`, `AppUser`, asignados por un interceptor de EF Core. `OrderDetail` hereda la de la cabecera | Tabla de historial | Cubre "fecha y usuario" sin complejidad extra. Las actualizaciones masivas (`ExecuteUpdate` del stock) asignan los campos de forma explícita porque no pasan por el interceptor |
| D16 | Logging estructurado con el proveedor JSON de consola y `X-Correlation-Id` propagado de la API al servicio interno | Serilog | Sin dependencias extra; permite seguir una orden en los logs de ambos servicios |
| D17 | Autenticación propia: `POST /api/auth/login`, contraseña con BCrypt, JWT HS256 de 60 min, clave fuera del código. Sin refresh token | ASP.NET Core Identity, proveedor externo | Suficiente para "autenticación y autorización básica"; Identity agrega tablas y flujos que el reto no usa |
| D18 | BD: SQL Server en Docker, inicializada con scripts T-SQL numerados (BD y usuarios, tablas, datos semilla) que ejecuta un contenedor `db-init` con `sqlcmd`. Los scripts son idempotentes. La API mapea las tablas con EF Core sin migraciones (database-first) y no modifica el esquema al arrancar | Migraciones de EF Core; DbUp | El esquema queda explícito y revisable en SQL (restricciones, índices, permisos) y se puede ejecutar igual con Docker, `sqlcmd` o SSMS. Un solo `docker compose up` deja todo listo |
| D19 | Frontend servido por nginx en Docker, que redirige `/api` a la API principal; en desarrollo, proxy de Angular | CORS abierto | Sin CORS que configurar; el frontend solo conoce una URL |
| D20 | Paginación con `page`, `pageSize` (máx. 50) y respuesta `{ items, page, pageSize, totalCount }` | Paginación por cursor | Es lo que necesita una tabla con paginador |
| D21 | Historial de órdenes: `GET /api/orders?dateFrom=&dateTo=&status=&page=&pageSize=`. `dateFrom` y `dateTo` son `DateOnly` (`yyyy-MM-dd`, sin hora), opcionales e inclusivos, interpretados en hora de Lima. La API los convierte a UTC con `TimeZoneInfo` (`America/Lima`): desde `dateFrom 00:00` hasta antes de `dateTo + 1 día 00:00`. `status` admite 1 o 2; `pageSize` de 1 a 50. 400 si `dateFrom > dateTo`. Orden por `OrderDate` descendente | Recibir `DateTime` con hora desde el frontend; filtrar en UTC | El usuario piensa en días de Lima; convertir en la API evita que las órdenes de 19:00 a 23:59 caigan en el día siguiente. Lima no tiene horario de verano, pero `TimeZoneInfo` deja la regla explícita. Usa `IX_Order_OrderDate` |
| D22 | Pruebas rápidas y enfocadas. **Unitarias (14, < 1 s, sin BD):** procesador de órdenes del servicio interno (sin ítems, cantidad 0, repetidos, stock insuficiente, redondeo) y validadores (producto, orden, paginación). **Integración (9):** `WebApplicationFactory` de la API + **Testcontainers.MsSql**, un solo contenedor por ejecución compartido con `ICollectionFixture`; se ejecutan los mismos scripts de `db/init/` (valida el esquema real); cada prueba crea datos con nombres únicos, sin limpieza ni Respawn. El servicio interno se reemplaza por un `HttpMessageHandler` falso en el cliente tipado. Casos: login 200 y 401; Operador 403 al crear producto; orden 201 con descuento de stock; 409 por stock insuficiente; 503 con el servicio interno caído | EF Core InMemory; BD del compose; WireMock | InMemory no valida restricciones ni transacciones reales. El contenedor tarda 20–30 s una vez y deja las pruebas aisladas. Requiere Docker para la integración (se documenta en el README) |
| D23 | Ejecución sin Docker: API en `http://localhost:5080` y servicio interno en `http://localhost:5090` (`launchSettings.json`); `OrderService:BaseUrl` en `appsettings.Development.json`; cadenas, API key y clave JWT en `user-secrets`. Los scripts se ejecutan con `sqlcmd -v` en orden. El README tiene dos rutas: "Inicio rápido con Docker (recomendado)" y "Ejecución sin Docker" | Solo Docker | El enunciado no exige Docker; el evaluador no debe adivinar pasos |
| D24 | Frontend en **Angular 22** (standalone components, signals, control flow `@if`/`@for`, `inject()`) con **Angular Material** y un tema prediseñado (tabla, paginador, formularios, diálogos, snackbar, datepicker, spinner). Confirmado por Carlos el 18/12 (supuestos F1 y F2 del bloque 4) | Angular 23 (muy reciente para una entrega del mismo día); Angular 17 (se vería desactualizado); Tailwind o diseño propio | Es la versión de TheraHub: se reutilizan patrones sin adaptarlos. Material está maduro para esa versión y cubre todas las pantallas de la sección 8 sin diseño gráfico, que el enunciado no evalúa |
| D25 | Fechas en el frontend con desfase fijo **`-0500`** en `DatePipe` (Lima no tiene horario de verano; `DatePipe` no acepta nombres IANA) y el datepicker envía la fecha como `yyyy-MM-dd` armada a mano, no con `toISOString()`. Locale `es-PE`. Confirmado por Carlos el 18/12 (supuesto F3) | Nombre IANA `America/Lima` con una librería de fechas; `toISOString()` | Cero dependencias extra; `toISOString()` convierte a UTC y correría el día. Coincide con D21 (filtro por DateOnly en hora de Lima) |
| D26 | **CI y protección de `main`.** Workflow `.github/workflows/ci.yml` con tres jobs en paralelo, cada uno en un runner `ubuntu-latest` limpio: `backend` (restore, build Release, pruebas unitarias e integración con Testcontainers, `.trx` como artefacto), `frontend` (`npm ci` y `npm run build`, Node 22) y `docker` (valida el compose y construye las imágenes). Se dispara en `push` y `pull_request` a `main` y a mano, **sin filtros `paths`**. Sin secretos de GitHub: las pruebas generan sus claves y el job `docker` crea un `.env` aleatorio, porque `.env.example` va con las variables vacías a propósito y el compose las exige. Ruleset `main-protection` sin excepciones (ni para el dueño): exige PR, los tres checks en verde con la rama al día, y bloquea borrado y force push. Con auto-merge activado. Duración de una corrida: ≈ 1 min 15 s | Workflow con un solo job; filtros `paths`; secretos de GitHub para las claves; reglas clásicas de protección de rama | Tres jobs en paralelo dan un diagnóstico claro y un tiempo total igual al del job más lento. Sin `paths`, un check obligatorio nunca queda sin correr. Sin secretos, no hay nada que filtrar. El ruleset sin excepciones hace que la regla también valga para quien administra el repositorio. Los ids de los jobs son los nombres de los checks obligatorios: si cambian, hay que actualizar el ruleset |

## 3. Matriz de permisos

| Operación | Admin | Operador |
|---|---|---|
| Consultar categorías, productos y órdenes | Sí | Sí |
| Crear, editar, desactivar y activar categorías y productos | Sí | No |
| Registrar órdenes | Sí | Sí |
| Anular órdenes | Sí | No |

Policies: `CatalogWrite` (Admin), `OrderWrite` (Admin, Operador), `OrderCancel` (Admin). Toda la API exige usuario autenticado, salvo login y health.

## 4. Modelo de datos

Base de datos: `db_dev_catalogOrders`. `Order` es palabra reservada: en T-SQL siempre `[Sale].[Order]`.

| Esquema | Tabla | Campos principales |
|---|---|---|
| Sec | Role | Id (fijo: 1 Admin, 2 Operador), Name |
| Sec | AppUser | Id, UserName (único), PasswordHash, FullName, RoleId, IsActive, auditoría |
| Cat | Category | Id, Name (único), IsActive, auditoría |
| Cat | Product | Id, Name, Description, Price `decimal(18,2)` (> 0), Stock `int` (>= 0), CategoryId, IsActive, auditoría |
| Sale | Order | Id, OrderDate, Status (1/2), Total `decimal(18,2)`, auditoría |
| Sale | OrderDetail | Id, OrderId, ProductId, ProductName, Quantity (> 0), UnitPrice, Subtotal |

Índices: `Product(CategoryId, IsActive)`, `Order(OrderDate)`, `OrderDetail(OrderId)` y único `OrderDetail(OrderId, ProductId)` (S3). Fechas en UTC; el frontend las muestra en hora de Lima.

## 5. Flujo de registro de una orden

1. Angular envía `POST /api/orders` con `items: [{ productId, quantity }]` y el JWT.
2. La API valida token, policy `OrderWrite` y formato de la entrada.
3. La API llama a `POST /internal/orders/process` con la API key y el correlation id.
4. El servicio interno valida: al menos un ítem, cantidades > 0, sin productos repetidos, productos existentes y activos, stock suficiente. Lee precios y calcula subtotales y total.
5. Si hay errores, responde 422 con la lista. La API los traduce a 400 (estructura) o 409 (stock o producto no disponible) con mensajes comprensibles.
6. Si está bien, la API abre una transacción: guarda la orden y su detalle con los importes calculados y descuenta el stock con `UPDATE` condicional. Si algún descuento falla, revierte y responde 409.
7. La API responde 201 con la orden.
8. Si el servicio interno no responde, la API responde 503 sin exponer detalles internos.

## 6. Supuestos

- S1. El total y los subtotales se redondean a 2 decimales (`MidpointRounding.AwayFromZero`). Moneda única, sin impuestos.
- S2. El precio guardado en la orden es el que leyó el servicio interno al procesarla. Si el precio cambia en los milisegundos entre el cálculo y el guardado, se mantiene el calculado.
- S3. Un producto repetido en la misma orden se rechaza; el usuario ajusta la cantidad.
- S4. Las órdenes no se editan; se registran o se anulan.
- S5. El historial de órdenes es visible para todos los usuarios autenticados (no se filtra por quién la registró).
- S6. .NET 8 terminó su soporte el 10/11/2026. Se usa porque el enunciado lo exige; migrar a .NET 10 sería la primera mejora.
- S7. El token se guarda en `sessionStorage`: se borra al cerrar la pestaña, lo que acota el tiempo de exposición frente a `localStorage`. Ambos son accesibles desde JavaScript y por tanto vulnerables a XSS; la alternativa (cookie `HttpOnly` con protección CSRF) queda como mejora.
- S8. Las contraseñas de los usuarios de prueba (`admin`, `operador`) están en el README y su hash BCrypt en `05_seed_users.sql`. Son datos de prueba; en un entorno real los usuarios se crean por un proceso administrativo.

## 7. Deuda técnica aceptada y mejoras con más tiempo

- Refresh token y revocación de sesiones.
- Autenticación entre servicios con client credentials o mTLS en vez de API key.
- BD separada para el servicio interno, alimentada por eventos, si el servicio creciera.
- Control de concurrencia optimista (`rowversion`) al editar productos.
- **Pipeline de CI:** **hecho después de la entrega** (PR #1, 22/12/2026; sin tag nuevo, `v1.0` sigue siendo la versión entregada), ver D26. Se dejó fuera de `v1.0` a propósito: era opcional y el tiempo se usó en la prueba desde un clon limpio. Mejoras pendientes del CI: fijar las actions por SHA en vez de `@vN`, lint y pruebas del frontend (hoy solo `npm run build`) y CD (despliegue automático).
- **Pruebas del frontend.** Hoy se verifica con `ng build` y con el recorrido manual de `docs/e2e-checklist.md`; no hay pruebas unitarias de componentes ni de extremo a extremo automatizadas.
- **Cobertura de pruebas de la API.** Las 9 pruebas de integración cubren las reglas críticas (login, permisos y registro de órdenes). Faltan casos de anulación, historial por fechas y los errores de CRUD de catálogo.
- **Stock mostrado en el registro de órdenes.** El frontend no lo refresca solo mientras se arma la orden: lo corrige el servidor con un 409 y el usuario vuelve a buscar el producto. Es una decisión consciente (S2 y D7 protegen el dato), pero la experiencia podría mejorar.
- **Tamaño del paquete inicial del frontend** (≈ 797 kB, con aviso configurado a 900 kB). Se puede reducir cargando de forma diferida el módulo de diálogos y partiendo el componente raíz.
- **Imagen del frontend con nginx como root dentro del contenedor.** Con `nginx-unprivileged` correría sin privilegios en el puerto 8080; se prefirió la imagen estándar por simplicidad.
- **Administración de usuarios.** Los usuarios `admin` y `operador` son datos de prueba (S8); no hay pantallas ni endpoints para crearlos o cambiar contraseñas.
- **Migrar a .NET 10** (S6), la primera mejora técnica: .NET 8 terminó su soporte el 10/11/2026.

## 8. Pantallas del frontend

Stack del frontend: Angular 22 + Angular Material (D24).

1. **Login:** usuario y contraseña obligatorios; botón deshabilitado y con spinner mientras envía; mensaje ante 401. Al iniciar sesión va a Productos.
2. **Layout:** menú según rol (Admin ve crear, editar, desactivar y anular; Operador no), nombre del usuario y cerrar sesión. Un 401 en cualquier llamada muestra un modal informativo "Sesión expirada" y, al aceptarlo, lleva al login.
3. **Categorías:** tabla con nombre y estado; filtros con botón Buscar; formulario en modal para crear o editar. Guardar y activar o desactivar piden confirmación (Sí y No); un 409 muestra el mensaje del backend.
4. **Productos, lista:** filtros por nombre, categoría y estado, con botón Buscar y paginador; la columna Acciones usa íconos con tooltip y el detalle se abre con el ícono de ver detalle. Estado vacío ("No hay productos con esos filtros") y skeleton o spinner mientras carga.
5. **Productos, detalle:** solo lectura con todos los campos y la auditoría (creado y modificado, por quién). El botón Editar solo aparece para Admin.
6. **Productos, formulario:** precio > 0, stock ≥ 0 y categoría obligatoria. El selector solo lista categorías activas, también al editar. Guardar pide confirmación. Los errores por campo vienen del ProblemDetails y se muestran bajo cada campo.
7. **Registrar orden:** buscador de productos activos con stock (desde 3 letras); líneas con cantidad y botón para quitar (con confirmación); no se agrega el mismo producto dos veces. Registrar pide confirmación. El total en pantalla es referencial y lo indica. Botón deshabilitado mientras envía. Un 409 indica qué producto no tiene stock; un 503 muestra "Servicio no disponible, intenta en unos minutos".
8. **Historial:** filtros por rango de fechas (datepicker sin hora) y estado, con botón Buscar y paginador; ícono de ver detalle en Acciones. Fechas mostradas en hora de Lima.
9. **Detalle de orden:** cabecera e ítems con el precio unitario guardado. Anular solo para Admin y orden Registrada, con confirmación; luego refresca la orden.
10. **Transversal:** interceptor de JWT y de errores, guard de autenticación y de rol, toast para éxito y errores generales.

## 9. Cómo se cumple cada punto del enunciado

| Requisito | Dónde está | Cómo verificarlo |
|---|---|---|
| §5.1 Componentes: API principal y servicio interno en .NET 8 | `backend/src/CatalogOrders.Api` y `backend/src/OrderProcessing.Service`; contratos compartidos en `CatalogOrders.Contracts` (D2 a D6) | `docker compose ps -a`: ambos servicios `healthy`. Paso 1 de `docs/e2e-checklist.md` |
| §5.2/§7.3 BD relacional con inicialización reproducible | `db/init/*.sql` y `run.sh`, ejecutados por el contenedor `db-init` (D18) | `docker compose down -v` y `up --build`: `db-init` termina en `Exited (0)` |
| §4.2 CRUD de categorías y productos; filtros y paginación | `Controllers/CategoriesController.cs` y `ProductsController.cs`; servicios en `Application` (D11, D20) | Archivos `http/categories.http` y `http/products.http`; pantallas de Categorías y Productos |
| §5.2 Servicio interno: validación de la orden y cálculo de importes | `OrderProcessing.Service/Orders/OrderProcessor.cs`; la API orquesta en `OrderService` (D2, D7, D8) | 14 pruebas unitarias del procesador y los validadores; `http/orders.http`; paso 2 del recorrido E2E |
| §6 Sin órdenes con stock insuficiente; anulación con devolución | `UPDATE` condicional dentro de la transacción (D7, D9) | Prueba de integración `CreateOrder_StockChangedAfterCalculation_Returns409AndKeepsStock`; paso 3 del E2E |
| §4.2 Detalle e historial de órdenes con filtros y paginación | `GET /api/orders`, con fechas de Lima convertidas a UTC (D21) | `LimaDateRangeTests`; pantalla Historial; paso 4 del E2E |
| §4.2/§7.4 Autenticación con dos roles y autorización en operaciones críticas | `POST /api/auth/login`, JWT y policies `CatalogWrite`, `OrderWrite` y `OrderCancel` (D10, D17) | Pruebas de login (200 y 401) y de permisos (403 del operador); matriz de la sección 3 |
| §6 Auditoría de fecha y usuario en creación y actualización | Interceptor de EF Core y campos `CreatedAt/By` y `UpdatedAt/By` (D15) | Detalle de un producto o de una orden: muestra creado y modificado, con usuario |
| §6/§7.2 Respuestas HTTP coherentes (400, 401, 403, 404, 409, 503) y manejo centralizado de errores | `Result<T>` traducido a ProblemDetails; manejador global de excepciones (D13) | Peticiones de error en `http/*.http`; pruebas de integración 403, 409 y 503; paso 5 del E2E |
| §7.4 Protección de la comunicación API ↔ servicio interno | API key en `X-Api-Key` y red interna de Compose (D6) | `docker compose ps`: `order-service` sin puertos publicados; `http/order-service.http` sin la clave responde 401 |
| §13 (opcional) Correlación entre componentes | `X-Correlation-Id` propagado y logs en JSON (D16) | Paso 6 del E2E: el mismo id en los logs de `api` y `order-service` |
| §5.2/§7.1 Frontend con autenticación, pantallas mínimas y validaciones | `frontend/` (D19, D24, D25; pantallas en la sección 8) | `http://localhost:4200`; recorrido E2E completo |
| §9 Repositorio listo para correr en localhost; §13 Docker Compose | `docker-compose.yml`, `.env.example` y la sección "Ejecución sin Docker" del README (D18, D23) | Prueba desde un clon limpio siguiendo solo el README |
| §7.6 Pruebas unitarias e integración | `backend/tests/` (D22) | `dotnet test backend/CatalogOrders.sln`: 23 pruebas según `dotnet test`: 14 unitarias (11 métodos; 3 con `[Theory]` y varios casos) y 9 de integración, todas en verde (las de integración necesitan Docker) |
| §7.4 Secretos fuera del código | `.env` y `user-secrets` fuera de git; solo `.env.example` (`CLAUDE.md`) | `git ls-files` no incluye `.env`; revisión con `git grep` de claves antes de cada push |
| CI (mejora posterior a `v1.0`) | `.github/workflows/ci.yml` y ruleset `main-protection` (D26) | Insignia del README y pestaña Actions: los checks `backend`, `frontend` y `docker` en verde |
| §9 README, decisiones y uso de IA | `README.md`, `docs/` y `docs/uso-de-ia.md` | Lectura de los documentos |
| §6 Sin órdenes sin ítems ni con cantidades ≤ 0; total calculado en backend | `OrderProcessor.ValidateStructure` y `Process`; el contrato de la orden solo lleva producto y cantidad, sin precios del cliente (D8) | `OrderProcessorTests` (EmptyOrder, InvalidQuantity) |
| §6 No desactivar una categoría con productos activos | `CategoryService.DeactivateAsync` → `CategoryErrors.HasActiveProducts`, 409 (D11) | `http/categories.http`; pantalla Categorías |
| §5.3 El frontend consume solo la API principal | Proxy del frontend hacia `/api`; `order-service` sin puertos publicados (D6) | `docker compose ps`; pestaña Network del navegador |
| §7.3/§9 Datos semilla y credenciales de prueba | `db/init/04_seed_catalog.sql` y `05_seed_users.sql`; README, sección "Usuarios de prueba" | Login con los usuarios del README |
| §7.5 Swagger, logging estructurado y archivos `.http` | Swagger en `Program.cs`, logs en JSON (D16), carpeta `http/` | `/swagger` en Development; archivos `http/*.http` |
| §13 (opcional) Health checks | `/health` en la API (con verificación de BD) y en el servicio interno | `docker compose ps`: ambos `healthy` |
