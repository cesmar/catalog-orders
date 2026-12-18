# Bloque 4 — Frontend Angular

Instrucciones para Claude Code. Reto VIKTALEA, versión 1.1 (18/12/2026: F1 y F2 confirmados, ver D24).
Tiempo estimado: 3,5 h. Referencia obligatoria: `docs/decisiones-arquitectura.md` (sección 8 "Pantallas del frontend", D19, S7) y los `.http` de los bloques 2 y 3, que son el contrato real de la API.

## Supuestos de este bloque

- **F1. Versión de Angular — CONFIRMADO (18/12, D24):** Angular 22, la misma versión mayor que usa TheraHub, para copiar patrones sin adaptar. Standalone components, signals, control flow (`@if`, `@for`) y `inject()`.
- **F2. Kit de componentes — CONFIRMADO (18/12, D24):** Angular Material (tabla, paginador, formularios, diálogos, snackbar, datepicker, spinner) con un tema prediseñado. Sin diseño propio: el enunciado evalúa claridad y no diseño gráfico.
- **F3. Fechas — CONFIRMADO (18/12, D25):** el datepicker usa el adaptador nativo con locale `es-PE`. Las fechas de la API se muestran con `DatePipe` y el desfase fijo `-0500` (Lima no tiene horario de verano y `DatePipe` no acepta nombres IANA).

## Forma de trabajo

1. Lee la sección 8 del documento de decisiones y los archivos de `http/` antes de empezar.
2. Trabaja por secciones (A → F). Antes de cada sección presenta un plan corto: archivos, componentes y paquetes. Espera mi OK.
3. Al terminar cada sección, detente y lista lo que hiciste y cómo verificarlo en el navegador. Yo ejecuto, reviso y hago el commit. No hagas commits.
4. Si una pantalla necesita algo que la API no da, pregunta antes de tocar el backend.
5. El frontend solo llama a `/api` (proxy en desarrollo, nginx en Docker). Nunca al servicio interno.

## Código de referencia (solo lectura)

- `C:\fuentes\cesmar\therahub` (frontend): `proxy.conf.json`, el interceptor que lee ProblemDetails y la forma de mostrar errores por campo. Adaptar nombres; no copiar nada de tenant, ni Tailwind (aquí se usa Material).
- No copiar `environment*.ts` con URLs o claves reales.

## Estructura

```
frontend/
├─ src/app/
│  ├─ core/        auth (servicio, guard, interceptores), api (servicios HTTP), models, problem-details
│  ├─ shared/      confirm-dialog, empty-state, loading, field-error, status-chip
│  ├─ features/
│  │  ├─ auth/       login
│  │  ├─ categories/ lista + diálogo de formulario
│  │  ├─ products/   lista, detalle, formulario
│  │  └─ orders/     registro, historial, detalle
│  └─ layout/      shell con toolbar y menú
├─ proxy.conf.json
├─ nginx.conf
└─ Dockerfile
```

Rutas con carga diferida por feature (`loadChildren` / `loadComponent`).

## Sección A — Base, autenticación y layout (≈ 50 min)

- Proyecto con Angular CLI 22 (`npx @angular/cli@22 new frontend`) en `frontend/`, `ng add @angular/material@22`, Angular Material con tema prediseñado, `proxy.conf.json` que manda `/api` a `http://localhost:5080`.
- **Modelos** en TypeScript que reflejan los DTO de la API (`PagedResult<T>`, `CategoryDto`, `ProductListItemDto`, `ProductDetailDto`, `OrderListItemDto`, `OrderDetailDto`, `LoginResponse`).
- **`AuthService`** con signals: `user`, `isAuthenticated`, `isAdmin`. Guarda el token y el usuario en `sessionStorage` (S7). Al iniciar la app, si hay token y no expiró (leer `exp` del JWT), restaura la sesión; si expiró, lo borra.
- **Interceptor de auth:** agrega `Authorization: Bearer` a las llamadas a `/api` (salvo el login).
- **Interceptor de errores:**
  - 401 → muestra un modal informativo "Sesión expirada" (un solo botón, Aceptar) y, al aceptarlo, cierra la sesión y navega a `/login`. El guard hace lo mismo si el token ya expiró o falta al navegar.
  - 403 → toast "No tienes permiso para esta acción".
  - 0 o 5xx sin ProblemDetails → toast "No se pudo conectar con el servidor".
  - 400 y 409 se dejan pasar al componente, que los muestra en contexto.
- **Helper de ProblemDetails:** extrae `title`/`detail` y el diccionario `errors` (claves camelCase) para pintar errores por campo con `setErrors({ server: mensaje })`.
- **Guards:** `authGuard` en todo salvo `/login`; `adminGuard` en crear y editar.
- **Login (pantalla 1):** usuario y contraseña obligatorios; botón deshabilitado y con spinner mientras envía; mensaje ante 401. Al entrar va a Productos.
- **Layout (pantalla 2):** toolbar con nombre y rol del usuario y botón "Cerrar sesión"; menú lateral con Productos, Categorías, Nueva orden e Historial. Los botones de escritura solo aparecen si `isAdmin()`.
- **Transversal (pantalla 10):** `ToastService` sobre `MatSnackBar` (éxito verde, error rojo) y `ConfirmDialogComponent` reutilizable.

**Verificación**
1. `ng serve` con la API arriba: login con `admin` y `operador`; el menú cambia según el rol.
2. Recargar la página mantiene la sesión; cerrar la pestaña la pierde (sessionStorage).
3. Borrar el token a mano en DevTools y navegar → aparece el modal "Sesión expirada" y, al aceptarlo, vuelve al login.

## Sección B — Categorías (≈ 30 min)

Pantalla 3:
- Tabla con nombre, estado (chip Activa o Inactiva) y productos activos; filtro por nombre y estado que se aplica con el botón **Buscar** (no al cambiar cada filtro); paginador.
- Crear y editar en un `MatDialog` con formulario reactivo (`name` obligatorio, longitud máxima igual a la de la BD). Guardar pide confirmación (botones Sí y No).
- Activar y desactivar con confirmación (botones Sí y No). Si la categoría tiene productos activos, el diálogo ya lo advierte (`activeProductCount`); un 409 muestra el mensaje del backend en un toast.
- Operador: ve la tabla sin botones de acción.

**Verificación:** crear con nombre repetido muestra el error del 409; desactivar una categoría con productos activos muestra el mensaje del backend; como `operador` no hay botones.

## Sección C — Productos (≈ 50 min)

- **Lista (pantalla 4):** filtros por nombre, categoría (todas, también las inactivas) y estado, que se aplican con el botón **Buscar**; tabla con nombre, categoría, precio (`currency: 'PEN'`), stock y estado, y una columna Acciones con íconos y tooltip (ver detalle para todos; editar y activar o desactivar solo para Admin); el botón **Nuevo producto** va a la derecha de Buscar; paginador del servidor. Spinner o skeleton mientras carga y estado vacío "No hay productos con esos filtros". Los filtros y la página van en query params para que recargar o volver atrás los mantenga.
- **Detalle (pantalla 5):** solo lectura, con todos los campos y la auditoría (creado y modificado, fecha en hora de Lima y usuario). Botón Editar solo para Admin.
- **Formulario (pantalla 6), crear y editar:** precio > 0, stock ≥ 0 y categoría obligatoria. El selector de categoría carga solo las activas (`isActive=true&pageSize=50`), también al editar: si la categoría del producto está inactiva, el campo queda vacío y hay que elegir una activa. Nombre y descripción limitan los caracteres al máximo de la BD (150 y 500) con contador. Guardar pide confirmación (botones Sí y No). Los errores del ProblemDetails se muestran bajo cada campo; un 409 (categoría inactiva) en un toast. Botón Guardar deshabilitado mientras envía.
- Activar y desactivar desde la lista o el detalle, con confirmación (botones Sí y No).

**Verificación:** filtros combinados y paginación; el detalle muestra la auditoría; precio 0 muestra el error bajo el campo (forzar desde DevTools para ver que el error del backend también se pinta); como `operador`, `/products/new` redirige.

## Sección D — Órdenes (≈ 50 min)

- **Registrar orden (pantalla 7):**
  - Buscador con autocompletado de productos activos con stock (`isActive=true&inStock=true&name=...`). Busca desde 3 letras (con espera de 300 ms) y al entrar a la pantalla no muestra ninguna lista.
  - Líneas con producto, precio, cantidad (input numérico entero ≥ 1 y ≤ stock mostrado) y botón para quitar, que pide confirmación. No se puede agregar el mismo producto dos veces: si ya está, se enfoca su línea y se actualizan su stock y precio con los datos de la búsqueda.
  - Total en pantalla con el texto "Total referencial; el importe final lo calcula el sistema".
  - Botón "Registrar" deshabilitado sin líneas o mientras envía; pide confirmación (botones Sí y No).
  - 201 → toast de éxito y navega al detalle de la orden.
  - 409 → muestra los errores de cada producto junto a su línea (vienen con `productId`, e incluyen el stock actual) y un aviso para volver a buscar el producto. El stock mostrado no se refresca solo; el aviso desaparece cuando el usuario atiende las líneas con error.
  - 503 → mensaje "Servicio no disponible, intenta en unos minutos" sin perder las líneas.
- **Historial (pantalla 8):** filtros `dateFrom` y `dateTo` con `MatDateRangeInput` (sin hora, se envían como `yyyy-MM-dd`) y estado, que se aplican con el botón **Buscar**; tabla con número, fecha (hora de Lima), estado, total, ítems, usuario y una columna Acciones con el ícono de ver detalle; paginador. El botón **Nueva orden** va a la derecha de Buscar. Filtros en query params.
- **Detalle de orden (pantalla 9):** cabecera e ítems con el precio unitario guardado. Botón "Anular" solo para Admin y con la orden Registrada; pide confirmación (botones Sí y No) y pinta la orden que devuelve la API.

**Verificación**
1. Registrar una orden con 2 productos → navega al detalle con el total correcto.
2. Pedir más stock del disponible (editar el stock en otra pestaña entre medio) → el error aparece en la línea del producto.
3. Con `docker compose stop order-service` → mensaje de servicio no disponible y las líneas siguen.
4. Filtrar el historial por el día de hoy y por estado.
5. Anular como `admin`; como `operador` el botón no aparece.

## Sección E — Docker y nginx (≈ 20 min)

- `Dockerfile` en dos etapas: `node` (versión LTS compatible con Angular 22) con `npm ci` y `ng build`, y `nginx:alpine` con los archivos compilados.
- `nginx.conf`: `try_files $uri $uri/ /index.html` para las rutas del SPA y `location /api/ { proxy_pass http://api:8080; }` con los headers `X-Forwarded-*` y `X-Correlation-Id` pasados tal cual (D19).
- Servicio `frontend` en `docker-compose.yml`, publicado en `4200:80` (o el puerto que esté libre), dependiendo de `api`.
- `.dockerignore` con `node_modules`, `dist` y `.angular`.

**Verificación:** `docker compose up --build` y el recorrido completo en `http://localhost:4200`, sin errores de CORS y sin llamadas a otro host en la pestaña Network.

## Sección F — Pulido (≈ 10 min, recortable)

- Título de página por ruta, con el sufijo "· Catálogo y órdenes" (`TitleStrategy`); `aria-label` en botones de ícono; foco en el primer campo de cada pantalla con campos; calendario en español (solo en el historial, para no engordar el paquete inicial).
- Columna Acciones con íconos de color y tooltip: ver detalle (azul), editar (ámbar), desactivar (rojo) y activar (verde).
- Presupuesto del paquete inicial: aviso a 900 kB y error a 1,5 MB.
- `ng build` sin warnings nuevos.

## Fuera de este bloque

Pruebas de frontend (no las exige el enunciado; quedan como mejora), i18n, tema propio, refresh token.

## Commits sugeridos

1. `feat(frontend): angular app with auth, interceptors, guards and layout` (A)
2. `feat(frontend): categories screen` (B)
3. `feat(frontend): products list, detail and form` (C)
4. `feat(frontend): order registration, history and detail` (D)
5. `chore(frontend): nginx image and compose service` (E + F)
