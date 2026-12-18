# Recorrido E2E manual

Pasada final de punta a punta con todo en Docker, desde cero. Las pruebas automáticas (bloque 5) protegen las reglas; esta lista comprueba que las piezas funcionan juntas, con el frontend real.

**Antes de empezar**
- Docker Desktop abierto.
- Cerrar lo que use los puertos 4200, 5080 y 5090: `npm start`, la API y el servicio interno de Visual Studio.
- Tener un `.env` con todas las variables de `.env.example` (el repositorio no lo trae).

Marcar cada paso con `[x]`. Si algo falla, anotarlo en **Incidencias** al final **antes** de tocar código.

Usuarios de prueba (S8): `admin` / `Admin123!` y `operador` / `Operador123!`.

---

## 1. Arranque desde cero

```powershell
docker compose down -v
docker compose up --build
```

(`-v` borra solo los datos de Docker, no tu SQL Server local.)

En otra terminal:

```powershell
docker compose ps -a
```

- [x] `sqlserver`, `api`, `order-service` y `frontend` aparecen como `healthy`.
- [x] `db-init` aparece como `Exited (0)`: terminó sin error.
- [x] `http://localhost:4200` muestra la pantalla de login.

## 2. Operador: consulta y registra una orden

Entrar a `http://localhost:4200` como `operador`.

- [x] Productos y Categorías se ven **sin botones de escritura**: sin "Nuevo", sin Editar, sin Activar ni Desactivar. Solo el ícono de ver detalle en Productos.
- [x] `http://localhost:4200/products/new` redirige a la lista de productos.
- [x] Anotar el stock de dos productos (por ejemplo, abrir su detalle): ______ y ______.
- [x] **Nueva orden**: buscar con 3 letras, agregar 2 productos con cantidad 1 o más y pulsar **Registrar** y **Sí**.
- [x] Navega al detalle de la orden con el total correcto y estado Registrada.
- [x] El stock de esos dos productos **bajó** en la cantidad pedida.
- [x] En el detalle, el operador **no** ve el botón Anular.

## 3. Admin: catálogo, regla de categorías y anulación

Cerrar sesión y entrar como `admin`.

- [x] Crear una categoría nueva, confirmando con **Sí**.
- [x] Crear un producto en esa categoría (con stock) y verlo en la lista.
- [x] Intentar **desactivar una categoría con productos activos**: el mensaje avisa de los productos activos y, al confirmar, el servidor responde con el error (409) en un toast. La categoría no se desactiva.
- [x] Abrir la orden del paso 2 y pulsar **Anular** y **Sí**: pasa a Anulada y el botón desaparece.
- [x] El stock de los dos productos **volvió** al valor anotado en el paso 2.

## 4. Historial

- [x] En **Historial**, filtrar por el día de hoy y pulsar **Buscar**: aparece la orden del paso 2.
- [x] Filtrar por estado **Anuladas**: aparece solo esa orden.
- [x] Filtrar por estado **Registradas** y hoy: no aparece (o aparecen solo otras órdenes registradas hoy).
- [x] Recargar la página con los filtros puestos: se mantienen.
- [x] Las fechas se ven en hora de Lima.

## 5. Servicio de órdenes caído

```powershell
docker compose stop order-service
```

- [x] En Nueva orden, registrar una orden: sale el aviso "Servicio no disponible, intenta en unos minutos." y **las líneas siguen en pantalla**.
- [x] En el Historial no apareció una orden nueva.

```powershell
docker compose start order-service
```

- [x] Esperar a que esté `healthy` y volver a registrar: ahora funciona.

## 6. Correlation id entre servicios

1. Con el navegador (DevTools, pestaña Network), registrar una orden y anotar el header de respuesta `X-Correlation-Id` de la llamada `POST /api/orders`: ______________________
2. Buscarlo en los logs:

```powershell
docker compose logs api order-service | Select-String "<el id anotado>"
```

- [x] Aparece en el log de **`api`** (línea "Orden ... registrada").
- [x] Aparece en el log de **`order-service`** (línea "Orden procesada").
- [x] Es el mismo valor en ambos.

## 7. Cierre

```powershell
docker compose down
```

(Sin `-v`, para conservar los datos de Docker. Con `-v` queda todo limpio.)

- [x] Los contenedores se detienen sin errores.

---

## Incidencias

| Paso | Qué pasó | Esperado | ¿Resuelto? |
|---|---|---|---|
| Ninguna | Recorrido completo ejecutado el 18/12/2026 sin incidencias. | — | — |
