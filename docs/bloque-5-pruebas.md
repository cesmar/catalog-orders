# Bloque 5 — Pruebas y recorrido E2E

Instrucciones para Claude Code. Reto VIKTALEA, versión 1.
Tiempo estimado: 1,5 h. Referencia obligatoria: `docs/decisiones-arquitectura.md` (D22) y los bloques 2 y 3 (reglas y códigos HTTP esperados).

## Forma de trabajo

1. Lee D22 antes de empezar. El objetivo son pocas pruebas, rápidas y que protejan reglas críticas, no cobertura.
2. Trabaja por secciones (A → D). Antes de cada sección presenta la lista de pruebas con su nombre y lo que verifica. Espera mi OK.
3. **Carlos no tiene experiencia previa en pruebas automatizadas.** En cada plan explica en 2 o 3 líneas el patrón que vas a usar y por qué (los conceptos clave están abajo). Al terminar, explica cómo leer un fallo.
4. Al terminar cada sección, lista lo que hiciste y el comando para correrlo. Yo ejecuto, reviso y hago el commit. No hagas commits.
5. Si una prueba descubre un bug, detente y avísame antes de corregir el código de producción.
6. Nunca desactives ni marques como `Skip` una prueba para que todo pase en verde.

## Conceptos que usa este bloque (para explicar a Carlos)

| Concepto | Qué es | Dónde se usa |
|---|---|---|
| AAA (Arrange, Act, Assert) | Cada prueba prepara datos, ejecuta una acción y verifica un resultado. Una prueba, una regla | Todas |
| `[Fact]` y `[Theory]` | `Fact` es un caso; `Theory` con `[InlineData]` corre el mismo código con varios datos | Validadores |
| Prueba unitaria | Prueba una clase sola, sin BD ni red. Corre en milisegundos | `OrderProcessor`, validadores, `LimaDateRange` |
| Prueba de integración | Levanta la API real en memoria y la llama por HTTP con una BD real | Endpoints críticos |
| `WebApplicationFactory<Program>` | Arranca la API completa en memoria con un `HttpClient` apuntando a ella; permite cambiar configuración y servicios solo para la prueba | Integración |
| Testcontainers | Crea un contenedor Docker de SQL Server al iniciar las pruebas y lo destruye al final | Integración |
| `ICollectionFixture` + `IAsyncLifetime` | Comparte un objeto costoso (contenedor y API) entre todas las pruebas de una colección; se crea una sola vez | Integración |
| Doble de prueba (fake) | Reemplaza una dependencia externa por una versión controlada. Aquí, un `HttpMessageHandler` que responde como el servicio interno | Integración |

## Paquetes

En `Directory.Packages.props`: `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `Microsoft.AspNetCore.Mvc.Testing` (8.x) y `Testcontainers.MsSql`. Aserciones con `Assert` de xUnit (sin FluentAssertions, que desde la v8 tiene licencia comercial).

## Sección A — Pruebas unitarias (≈ 30 min)

Proyecto `CatalogOrders.UnitTests` (referencia a `CatalogOrders.Application` y a `OrderProcessing.Service`). Nombres con el formato `Metodo_Escenario_ResultadoEsperado`.

**`OrderProcessorTests`** (la regla más crítica del dominio, D22):
1. Orden sin ítems → error `EmptyOrder`.
2. Cantidad 0 o negativa (`Theory`) → `InvalidQuantity`.
3. Producto repetido → `DuplicateProduct`.
4. Stock insuficiente, producto inactivo e inexistente en la misma orden → tres errores (comprueba que se acumulan).
5. Orden válida: `3 × 19,99 + 2 × 0,10` → subtotales `59,97` y `0,20`, total `60,17` (S1).

**Validadores y helpers:**
6. `CreateOrderRequestValidator`: ítems vacíos y `productId` repetido → errores en `items` (`Theory`).
7. `ProductValidator`: precio 0 y stock −1 → errores en `price` y `stock` (`Theory`).
8. `OrderQueryValidator`: `dateFrom > dateTo` → error en `dateFrom`.
9. `LimaDateRange.ToUtcRange(2026-12-17, 2026-12-17)` → desde `2026-12-17T05:00Z` hasta `2026-12-18T05:00Z` (D21).

**Verificación:** `dotnet test backend/tests/CatalogOrders.UnitTests` pasa en menos de 2 s. Cambiar a propósito una regla (por ejemplo `>=` por `>` en el stock) hace fallar la prueba correspondiente; luego se revierte.

## Sección B — Infraestructura de integración (≈ 30 min)

Proyecto `CatalogOrders.IntegrationTests` (referencia a `CatalogOrders.Api`). Si la API usa top-level statements, agrega `public partial class Program;` al final de `Program.cs` para que `WebApplicationFactory` la encuentre.

**`ApiFixture` (`IAsyncLifetime`)**
1. `InitializeAsync`:
   - Crea el contenedor con `MsSqlBuilder` y la imagen `mcr.microsoft.com/mssql/server:2022-latest` (la misma del compose).
   - Copia `db/init/` al contenedor (`WithResourceMapping`) y ejecuta `run.sh` con `ExecAsync`, pasando las contraseñas como variables de entorno. Si `run.sh` tiene el host `sqlserver` fijo, cámbialo para leer el host de una variable con `sqlserver` como valor por defecto (el compose no cambia). Si el código de salida no es 0, la fixture falla con la salida del script.
   - Crea la `WebApplicationFactory` con configuración de prueba: cadena de conexión como `catalog_app` hacia el contenedor, clave JWT y API key de prueba generadas en la fixture, y `OrderService:BaseUrl` ficticia.
2. En `ConfigureTestServices`, reemplaza el handler primario del cliente tipado por `FakeOrderServiceHandler` (`ConfigurePrimaryHttpMessageHandler`). El handler tiene una propiedad `Responder` que cada prueba fija para decidir la respuesta (200 con un cálculo, 422 o lanzar `HttpRequestException`).
3. `DisposeAsync` destruye la factory y el contenedor.

**Colección:** `[CollectionDefinition("api")]` con `ICollectionFixture<ApiFixture>`; todas las clases de integración llevan `[Collection("api")]`. Las pruebas de una colección corren en secuencia, así que el `Responder` compartido es seguro.

**Helpers:** `LoginAsync(userName, password)` que devuelve un `HttpClient` con el token (usa los usuarios de `05_seed_users.sql`); `CreateProductAsync(stock)` que crea categoría y producto con nombre único (`$"IT-{Guid.NewGuid():N}"`) vía API como `admin`; `GetStockAsync(productId)` que consulta la BD.

Sin limpieza entre pruebas: cada una crea sus datos con nombres únicos (D22).

## Sección C — Pruebas de integración (≈ 20 min)

1. `Login_ValidCredentials_Returns200WithToken` y `Login_WrongPassword_Returns401` (`Theory` o dos `Fact`).
2. `CreateProduct_AsOperator_Returns403`.
3. `CreateOrder_Valid_Returns201AndDecrementsStock`: stock 10, el fake responde un cálculo válido por 3 unidades → 201 y el stock en BD queda en 7.
4. `CreateOrder_StockChangedAfterCalculation_Returns409AndKeepsStock`: stock 2, el fake aprueba 5 unidades (simula que otra orden consumió el stock entre validar y guardar) → 409, el stock sigue en 2 y no hay orden nueva. Es la prueba del `UPDATE` condicional (D7) contra SQL Server real.
5. `CreateOrder_OrderServiceDown_Returns503`: el fake lanza `HttpRequestException` → 503 sin detalles internos en el cuerpo.

Opcional si sobra tiempo: `CreateOrder_ServiceRejectsStock_Returns409` (el fake responde 422 `InsufficientStock` y la API lo traduce a 409).

**Verificación:** `dotnet test backend/CatalogOrders.sln` con Docker Desktop abierto: todo en verde en menos de 1 minuto. La primera vez tarda más porque descarga la imagen.

## Sección D — Recorrido E2E manual (≈ 10 min)

Sin código. Claude Code prepara la lista en `docs/e2e-checklist.md` y Carlos la ejecuta:

1. `docker compose down -v` y `docker compose up --build`: los 5 servicios sanos y `db-init` con código 0.
2. Login como `operador`: ve productos y categorías sin botones de escritura; registra una orden de 2 productos; el stock baja.
3. Login como `admin`: crea una categoría y un producto; intenta desactivar una categoría con productos activos (409); anula la orden del paso 2 y el stock vuelve.
4. Historial filtrado por hoy y por estado Anulada.
5. `docker compose stop order-service`, intentar una orden → mensaje de servicio no disponible; `docker compose start order-service`.
6. `docker compose logs api order-service` muestra el mismo correlation id en ambos servicios para una orden.

Anotar cualquier fallo como issue en la lista antes de tocar código.

## Fuera de este bloque

Pruebas de frontend, pruebas de carga, cobertura mínima, CI (bloque 6, opcional).

## Commits sugeridos

1. `test: unit tests for order processor, validators and lima date range` (A)
2. `test: integration tests with testcontainers and fake order service` (B + C)
3. `docs: e2e manual checklist` (D)
