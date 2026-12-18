# Bloque 3 — Órdenes

Instrucciones para Claude Code. Reto VIKTALEA, versión 1 — 17/12/2026.
Tiempo estimado: 3 h en dos partes. **Parte 1** (1,5 h): contratos, servicio interno y cliente HTTP. **Parte 2** (1,5 h): registro, anulación, historial y detalle.
Referencia obligatoria: `docs/decisiones-arquitectura.md` v1.3 (D2–D9, D13, D15, D16, D21, sección 5 y supuestos S1–S5).

## Forma de trabajo

1. Lee `docs/decisiones-arquitectura.md` y `CLAUDE.md` antes de empezar. Al iniciar la parte 2, vuelve a leer este documento y revisa el código de la parte 1.
2. Trabaja por secciones (A → G). Antes de cada sección presenta un plan corto: archivos a crear o modificar y paquetes a agregar. Espera mi OK.
3. Al terminar cada sección, detente y lista lo que hiciste y cómo verificarlo. Yo ejecuto, reviso y hago el commit. No hagas commits.
4. Si algo de este documento choca con el de decisiones o con lo construido en los bloques 1 y 2, pregunta; no decidas solo.
5. Nada de secretos en archivos versionados: la API key va en `user-secrets` y en `.env` (`ORDER_SERVICE_API_KEY`). Solo se versiona `.env.example`.
6. Base de datos `db_dev_catalogOrders`, esquemas `Cat` y `Sale`. En T-SQL siempre `[Sale].[Order]` (palabra reservada).
7. Pruebas automatizadas: no en este bloque (van en el bloque 5). Sí deja el procesador de órdenes como clase pura, sin BD, porque el bloque 5 lo prueba así (D22).

---

# Parte 1 (1,5 h)

## Sección A — Contratos (≈ 15 min)

En `CatalogOrders.Contracts` (sin dependencias, solo records):

- `ProcessOrderRequest(IReadOnlyList<ProcessOrderItem> Items)` y `ProcessOrderItem(int ProductId, int Quantity)`.
- `ProcessOrderResponse(IReadOnlyList<ProcessedOrderLine> Lines, decimal Total)` y `ProcessedOrderLine(int ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal Subtotal)`.
- `ProcessOrderRejection(IReadOnlyList<OrderValidationError> Errors)` y `OrderValidationError(string Code, string Message, int? ProductId)`.
- `OrderValidationErrorCodes`: `EmptyOrder`, `InvalidQuantity`, `DuplicateProduct`, `ProductNotFound`, `ProductInactive`, `InsufficientStock`.
- `InternalApi`: constantes de la ruta (`/internal/orders/process`) y de los headers (`X-Api-Key`, `X-Correlation-Id`).

El servicio interno devuelve el `Message` ya en español y listo para el usuario (por ejemplo, `Stock insuficiente para 'Teclado': disponible 2, solicitado 5`). La API lo reenvía tal cual y no duplica textos.

**Verificación:** `dotnet build` sin errores. Contracts no referencia ningún otro proyecto.

## Sección B — Servicio interno (≈ 45 min)

Paquetes: `Dapper` y `Microsoft.Data.SqlClient`, con versión en `Directory.Packages.props`.

**Protección con API key (D6)**
- Opciones `InternalApi:ApiKey` con `ValidateOnStart()` y mínimo 32 caracteres. Si falta, el servicio no arranca.
- Filtro de endpoint (o middleware) aplicado al grupo `/internal`; `/health` y Swagger quedan fuera.
- Comparación en tiempo constante: calcular SHA-256 de la key recibida y de la esperada y comparar con `CryptographicOperations.FixedTimeEquals`. El hash iguala las longitudes, así la comparación no revela ni la longitud ni el prefijo.
- Si falta o no coincide: 401 ProblemDetails sin detalle, y un log `Warning` sin la key.
- Swagger del servicio con el esquema `X-Api-Key` para probar a mano.

**Lectura de productos (D2, D3)**
- `IProductSnapshotReader` con implementación Dapper, cadena `ConnectionStrings:CatalogReader` (usuario `order_reader`).
- Una sola consulta: `SELECT Id, Name, Price, Stock, IsActive FROM [Cat].[Product] WHERE Id IN @Ids` (Dapper expande la lista).
- Devuelve `IReadOnlyDictionary<int, ProductSnapshot>`.

**`OrderProcessor` (clase pura, sin BD ni HTTP)**
- `Process(ProcessOrderRequest, IReadOnlyDictionary<int, ProductSnapshot>)` → respuesta o lista de errores.
- Primero la estructura: sin ítems → `EmptyOrder`; cantidad ≤ 0 → `InvalidQuantity` por ítem; producto repetido → `DuplicateProduct` (S3). Si hay errores de estructura, se devuelven sin leer la BD.
- Luego, por ítem: no existe → `ProductNotFound`; inactivo → `ProductInactive`; `Stock < Quantity` → `InsufficientStock` con disponible y solicitado en el mensaje.
- Se acumulan **todos** los errores, no solo el primero, para que el usuario corrija todo de una vez.
- Cálculo (S1): `Subtotal = Math.Round(UnitPrice * Quantity, 2, MidpointRounding.AwayFromZero)`; `Total` = suma de subtotales, redondeada igual.
- El endpoint orquesta: valida la estructura → lee los productos de los ids únicos → procesa.

**Endpoint**
- `POST /internal/orders/process` (minimal API) → 200 `ProcessOrderResponse` o 422 `ProcessOrderRejection`.
- Log `Information` con cantidad de ítems y total, o con los códigos de error. El correlation id del bloque 1 debe aparecer en el scope; si el middleware solo se agregó a la API, agrégalo también aquí.

**Verificación (local, puerto 5090)**
1. Sin header o con key errónea → 401. `/health` responde sin key.
2. Orden válida con 2 productos del seed → 200 con subtotales y total correctos.
3. Lista vacía, cantidad 0 y producto repetido → 422 con los tres códigos; ninguna consulta a la BD (se ve en el log).
4. Producto con stock 2 y cantidad 5, producto inactivo e id inexistente en la misma orden → 422 con los tres errores.
5. En Docker: `docker compose up --build`; el servicio sigue sin puertos publicados y desde el contenedor `api` responde (`curl` con el header).

## Sección C — Cliente HTTP en la API (≈ 30 min)

Paquete: `Microsoft.Extensions.Http.Resilience` (8.x).

**Abstracción en Application**
- `IOrderProcessingClient.ProcessAsync(IReadOnlyList<OrderItemInput>, ct)` → `Result<OrderCalculation>`.
- `OrderCalculation` y sus líneas son tipos de Application. Así Application no referencia Contracts; Infrastructure traduce entre ambos.

**Implementación en Infrastructure**
- `AddHttpClient<IOrderProcessingClient, OrderProcessingClient>` con `BaseAddress` desde `OrderService:BaseUrl`.
- Opciones `OrderService` (`BaseUrl`, `ApiKey`) con `ValidateOnStart()`. `OrderService:ApiKey` debe ser el mismo valor que `InternalApi:ApiKey` (`ORDER_SERVICE_API_KEY` en el `.env`).
- Un `DelegatingHandler` agrega `X-Api-Key` y `X-Correlation-Id` (tomado del correlation id de la petición actual) a cada llamada.
- **Resiliencia (recortable):** `AddStandardResilienceHandler` con `AttemptTimeout` de 3 s, `TotalRequestTimeout` de 10 s y 2 reintentos. El reintento del POST es seguro porque procesar no tiene efectos (D5). Si falta tiempo, se recorta y queda solo `HttpClient.Timeout = 10 s`.

**Traducción de respuestas**

| Respuesta del servicio | Resultado en la API |
|---|---|
| 200 | `OrderCalculation` |
| 422 con solo `EmptyOrder`, `InvalidQuantity` o `DuplicateProduct` | 400 Validation, con los mensajes del servicio |
| 422 con algún `ProductNotFound`, `ProductInactive` o `InsufficientStock` | 409 Conflict, mensaje general `"No se pudo registrar la orden"` y la lista de errores con el `productId` de cada uno |
| 401 (key mal configurada) | 503, con log `Error` que diga "API key rechazada por el servicio interno" |
| Timeout, error de conexión, 5xx o circuito abierto | 503 `"El servicio de procesamiento de órdenes no está disponible. Intenta en unos minutos."` |

- Si `ErrorType` no tiene `Unavailable`, agrégalo y mapéalo a 503 en `ResultExtensions`.
- Los detalles de los errores van en el campo de errores del `Error` (por ejemplo `items[productId=5]`), así el frontend dice qué producto falló.
- Nunca se expone al usuario la URL, el stack ni el cuerpo del servicio interno; eso va solo al log.

**Verificación**
- Endpoint temporal, solo en Development, `POST /api/orders/_calculate` que llama al cliente y devuelve el `Result`. **No va en el commit**; se borra en la sección D.
1. Con ambos servicios arriba: el cálculo llega y en los logs de los dos servicios aparece el mismo `X-Correlation-Id`.
2. Con el servicio interno detenido → 503 en unos 10 s, sin detalles internos.
3. Con una key distinta en la API → 503 y el log `Error` en la API.
4. Producto con stock insuficiente → 409 con el mensaje del servicio.

---

# Parte 2 (1,5 h)

## Sección D — Registro de la orden (≈ 40 min)

`POST /api/orders` con policy `OrderWrite` (Admin y Operador). Borra el endpoint temporal de la sección C.

**Validador `CreateOrderRequest`** (FluentValidation, camelCase):
- `items` obligatorio, de 1 a 50 ítems.
- `productId > 0` y `quantity > 0` (máximo 10 000).
- Sin `productId` repetidos.
- Es una validación rápida de forma para el formulario. El servicio interno sigue siendo el dueño de las reglas y las vuelve a validar.

**`OrderService.CreateAsync`**
1. Llama a `IOrderProcessingClient`. Si falla, devuelve el error tal cual (400, 409 o 503).
2. Abre una transacción. Si el `DbContext` tiene `EnableRetryOnFailure`, envuelve todo en `Database.CreateExecutionStrategy().ExecuteAsync(...)`, porque EF no permite transacciones manuales con esa estrategia sin hacerlo.
3. **Descuento de stock (D7):** por cada línea, ordenadas por `ProductId` para que dos órdenes simultáneas bloqueen filas en el mismo orden y no se produzca un deadlock:
   ```csharp
   var rows = await db.Products
       .Where(p => p.Id == line.ProductId && p.IsActive && p.Stock >= line.Quantity)
       .ExecuteUpdateAsync(s => s
           .SetProperty(p => p.Stock, p => p.Stock - line.Quantity)
           .SetProperty(p => p.UpdatedAt, now)
           .SetProperty(p => p.UpdatedBy, currentUser.UserName), ct);
   ```
   Si `rows == 0`: rollback y 409 `"El stock de '{ProductName}' cambió mientras se registraba la orden. Revisa la orden e intenta de nuevo."`. La auditoría se asigna aquí de forma explícita porque `ExecuteUpdate` no pasa por el interceptor (D15).
4. Crea `Order` (`OrderDate = now`, `Status = Registered`, `Total` del cálculo) y sus `OrderDetail` con `ProductName`, `UnitPrice` y `Subtotal` del servicio interno (D8, S2). `SaveChangesAsync` (el interceptor asigna la auditoría de la cabecera) y commit.
5. `now` sale de `TimeProvider` inyectado (`TimeProvider.System` registrado en DI), no de `DateTimeOffset.UtcNow` directo, para poder fijarlo en pruebas.
6. Log `Information`: `"Orden {OrderId} registrada: {ItemCount} ítems, total {Total}"`.

**Respuesta:** 201 con `Location: /api/orders/{id}` y el `OrderDetailDto` de la sección F.

**Verificación**
1. Orden válida como `operador` → 201; en la BD, el stock baja exactamente lo pedido y `Product.UpdatedBy = 'operador'`.
2. Total y subtotales iguales a los que calculó el servicio interno (comparar con el log).
3. `items` vacío y cantidad 0 → 400 con errores por campo, sin llamar al servicio interno.
4. Producto con stock 2 y cantidad 5 → 409 con el nombre del producto; el stock no cambia y no queda ninguna orden a medias.
5. Servicio interno detenido (`docker compose stop order-service`) → 503 y no se crea la orden. Luego `docker compose start order-service`.

## Sección E — Anulación (≈ 20 min)

`POST /api/orders/{id}/cancel` con policy `OrderCancel` (solo Admin).

- No existe → 404.
- En una transacción (con la estrategia de ejecución si aplica):
  1. Cambio de estado condicional, con el mismo patrón que D7:
     `ExecuteUpdate` sobre `[Sale].[Order]` con `WHERE Id = @id AND Status = 1`, que pone `Status = 2`, `UpdatedAt` y `UpdatedBy`.
     Si `rows == 0` → 409 `"Solo se pueden anular órdenes registradas"`. Así, dos anulaciones simultáneas no devuelven el stock dos veces.
  2. Devuelve el stock de cada detalle con `ExecuteUpdate` (`Stock + Quantity`, auditoría explícita). Se devuelve aunque el producto esté inactivo.
  3. Commit.
- Responde 200 con el `OrderDetailDto` actualizado (el frontend refresca sin otra llamada).
- Log `Information`: `"Orden {OrderId} anulada"`.

**Verificación**
1. Como `operador` → 403.
2. Como `admin`, una orden registrada → 200, estado Anulada, el stock vuelve a su valor previo y `UpdatedBy = 'admin'`.
3. Anular otra vez la misma orden → 409 y el stock no cambia.

## Sección F — Historial y detalle (≈ 20 min)

**`GET /api/orders?dateFrom=&dateTo=&status=&page=&pageSize=` (D21)**
- `OrderQuery` hereda de `PagedRequest` (bloque 2). `dateFrom` y `dateTo` son `DateOnly?` (`yyyy-MM-dd`); `status` es `OrderStatus?`.
- Validador: `dateFrom ≤ dateTo` (si vienen los dos) → si no, 400 en `dateFrom`; `status` en 1 o 2; paginación como en el bloque 2.
- Conversión en un helper de Application (`LimaDateRange.ToUtcRange(dateFrom, dateTo)`):
  - Zona `TimeZoneInfo.FindSystemTimeZoneById("America/Lima")`, resuelta una vez.
  - Desde `dateFrom 00:00` hora de Lima, convertido a UTC (inclusive).
  - Hasta `dateTo + 1 día 00:00` hora de Lima, convertido a UTC (exclusivo).
  - Si la zona no se encuentra (imagen Docker sin `tzdata` o globalización invariante), usa un offset fijo de −05:00 y deja un comentario: Lima no tiene horario de verano.
- Filtro `OrderDate >= desde && OrderDate < hasta`, orden por `OrderDate` descendente y después `Id` descendente.
- `OrderListItemDto`: `id`, `orderDate` (UTC; el frontend la muestra en hora de Lima), `status`, `statusName` ("Registrada" o "Anulada"), `total`, `itemCount`, `createdBy`.

**`GET /api/orders/{id}`**
- `OrderDetailDto`: cabecera (`id`, `orderDate`, `status`, `statusName`, `total`, `createdAt`, `createdBy`, `updatedAt`, `updatedBy`) e `items` (`productId`, `productName`, `quantity`, `unitPrice`, `subtotal`) con los valores guardados, no los actuales del producto (D8).
- 404 si no existe.
- Ambos endpoints con `AsNoTracking` y proyección, y visibles para cualquier usuario autenticado (S5).

**Verificación**
1. Una orden registrada a las 20:00 hora de Lima aparece al filtrar con `dateFrom = dateTo = ese día`, aunque en UTC ya sea el día siguiente. Para probarlo, inserta o actualiza una orden con `OrderDate = 'yyyy-mm-dd 01:00 +00:00'`.
2. `dateFrom > dateTo` → 400; `status=3` → 400; `pageSize=51` → 400.
3. El detalle muestra el precio unitario guardado aunque luego se edite el precio del producto.
4. Repetir 1 dentro de Docker, para confirmar que la zona horaria se resuelve en el contenedor.

## Sección G — Archivos `.http` (≈ 10 min)

- `http/orders.http`: login de `admin` y `operador`; orden válida (201); vacía, cantidad 0 y repetido (400); stock insuficiente y producto inactivo (409); historial con filtros, rango inválido (400); detalle; anular como `operador` (403), como `admin` (200) y otra vez (409).
- `http/order-service.http` (solo para ejecución local en 5090): orden válida, sin key (401), y los casos 422. La key va en una variable con el valor `CAMBIAR` y un comentario que diga de dónde tomarla; nunca la key real.
- Cada petición con un comentario de una línea sobre lo que se espera.
- Swagger: `[ProducesResponseType]` con 201, 400, 401, 403, 404, 409 y 503 donde aplique.

**Verificación:** todas las peticiones responden lo que dice su comentario, primero sin Docker y luego con `docker compose up --build` (en Docker, `order-service.http` no aplica porque el servicio no publica puertos).

## Fuera de este bloque

Frontend (bloque 4), pruebas automatizadas (bloque 5), README y documento de uso de IA (bloque 6), edición de órdenes (S4), filtro de órdenes por usuario (S5).

## Commits sugeridos

Parte 1:
1. `feat: order processing contracts and internal service with api key` (A + B)
2. `feat: typed http client to order service with resilience and correlation id` (C, sin el endpoint temporal)

Parte 2:
3. `feat: transactional order registration with conditional stock decrement` (D)
4. `feat: order cancellation with stock return` (E)
5. `feat: order history with lima date filters and order detail` (F)
6. `docs: http files for orders and internal service` (G)
