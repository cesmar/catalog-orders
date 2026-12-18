# Uso de IA en el proyecto

## 1. Herramientas

| Herramienta | Para qué la usé |
|---|---|
| **Claude** (conversación) | Planificación, decisiones de arquitectura y redacción de las instrucciones de cada bloque (`docs/bloque-N-*.md`) |
| **Claude Code** (CLI, en el repositorio) | Implementación por secciones: código, pruebas y documentación, siempre con mi revisión |

En ambas herramientas usé **Claude Opus**. Claude trabajó en un proyecto con memoria y archivos compartidos, y Claude Code en mi equipo sobre el repositorio. No usé otros asistentes.

## 2. Forma de trabajo

El ciclo fue el mismo en cada bloque:

1. **Decisiones numeradas** (`docs/decisiones-arquitectura.md`, D1 a D25 y supuestos S1 a S8). Cada una la **confirmé yo** antes de construir; por ejemplo, Angular 22 con Material (D24) y las fechas con desfase fijo `-0500` (D25).
2. **Instrucciones por bloque** (6 bloques), con el orden de las secciones.
3. **Plan corto por sección** (archivos y paquetes) y **espera de mi OK** antes de escribir código.
4. **Implementación** de esa sola sección y **parada**, con la lista de lo hecho y cómo verificarlo.
5. **Yo ejecuto, pruebo, reviso el diff y hago el commit.** La IA **no hizo ningún commit ni cambió la visibilidad del repositorio**.
6. Antes de cada commit pedía una **revisión previa**: estado de git, compilación sin advertencias, restos de depuración y búsqueda de mis secretos en los archivos modificados.

Reglas fijas que dejé en `CLAUDE.md`: controllers delgados, un servicio de aplicación por agregado, sin AutoMapper ni repositorios genéricos, y **ningún secreto en archivos versionados** (`user-secrets` o `.env`, solo se versiona `.env.example`).

## 3. Qué generó la IA

| Bloque | Qué se generó | Ajustes míos |
|---|---|---|
| 1. Base | Solución .NET 8 con administración central de paquetes, scripts T-SQL de `db/init/`, `docker-compose.yml`, Dockerfiles | Corregí los nombres reales de la BD y los esquemas (`db_dev_catalogOrders`, `Sec`/`Cat`/`Sale`) y el `GRANT` de lectura para el servicio interno. Resolví a mano los problemas de Docker con WSL |
| 2. Auth y catálogo | JWT con roles, CRUD de categorías y productos, validadores, errores `ProblemDetails`, auditoría | Probé cada endpoint con los `.http` y Swagger (401, 403, 409) y lo levanté en Docker antes del push |
| 3. Órdenes | Servicio interno con API key, cliente HTTP con reintentos, registro transaccional con descuento condicional de stock, anulación, historial por días de Lima | Verifiqué cada sección con mis pruebas y pospuse dos pruebas manuales hasta tener el frontend |
| 4. Frontend | Angular 22 + Material: login, categorías, productos, órdenes, interceptores, imagen con nginx | Muchos ajustes de interfaz pedidos por mí durante las pruebas (ver sección 4) |
| 5. Pruebas | 23 pruebas según `dotnet test`: 14 unitarias (11 métodos; 3 con `[Theory]` y varios casos) y 9 de integración con Testcontainers, y la lista del recorrido E2E | Ejecuté todo y comprobé que fallaran al romper una regla |
| 6. Entrega | README, este informe y la prueba desde un clon limpio | Revisé el README siguiéndolo paso a paso y ajusté lo que no coincidía con mi entorno |

## 4. Qué se corrigió y por qué

Casos concretos, con el origen de cada uno.

1. **Un `.csproj` reescrito perdió el `Sdk.Web`.** Al reescribir el archivo de proyecto de la API se perdió ese SDK y hubo que restaurarlo. *Lección: revisar el diff de los archivos de proyecto, no solo del código.*
2. **Un dato de prueba en mi base de datos local.** Una prueba rápida de la IA creó un producto (id 14) en mi BD, porque la categoría de prueba estaba activa. Me lo informó, y **solo con mi OK** lo eliminó. *Lección: ninguna prueba que escriba datos contra mi base sin avisarme.*
3. **Visual Studio regeneró `launchSettings` con https** y los puertos cambiaron. Se devolvieron a http 5080 y 5090, que es lo que dicen la documentación y el proxy del frontend.
4. **"Buscar" recargaba toda la página.** En categorías, el formulario de filtros no estaba enlazado a un `FormGroup`, y el navegador lo enviaba como un formulario normal. Lo vi al probar; se corrigió y se aplicó el mismo patrón en productos y en el historial. Antes yo había pedido que los filtros se aplicaran con un botón y no al cambiar cada filtro.
5. **El autocompletado de Nueva orden no mostraba resultados con la tercera letra.** Escribía "pa", luego "pac", y se hacía la petición pero la lista no se abría: la IA había desactivado el componente por debajo de 3 letras, y la decisión de abrirlo se toma antes de que el cambio se aplicara. Lo detecté probando a mano; se quitó la desactivación.
6. **Una prueba que no protegía nada.** Para verificar las pruebas unitarias se cambió a propósito `<` por `<=` en la regla de stock y **ninguna falló**: faltaba probar el límite exacto (pedir justo el stock disponible). Se agregó esa prueba, y con el cambio roto ahora falla.
7. **El stock de una línea no se actualizaba al volver a buscar.** Tras un 409 por stock, volvía a elegir el producto y la grilla conservaba el valor viejo. Lo señalé yo; ahora la línea toma el stock y el precio nuevos.
8. **El calendario en español inflaba el paquete.** Registrarlo de forma global subía el paquete inicial de 796 a 906 kB; se movió solo a la pantalla del historial.

9. **Nombres de BD, esquemas y tablas.** La propuesta inicial usaba `Catalog` y `Sales`. Yo ya tenía definida la BD `db_dev_catalogOrders` con los esquemas `Sec`, `Cat` y `Sale`. Recreamos la BD dos veces para corregir y revisar los nombres de la base, los esquemas y las tablas, y se actualizaron las decisiones y los scripts. *Lección: la IA no conoce mis convenciones si no se las doy.*
10. **Docker con WSL.** Primero los procesos de WSL quedaron colgados y los terminé a mano. Luego Docker falló con `ERROR_NO_SYSTEM_RESOURCES` en mi equipo de 16 GB; lo resolví limitando WSL con `.wslconfig` (4 GB de memoria, 4 procesadores) y `wsl --shutdown`.
11. **Anulación y servicio caído.** Verifiqué a mano el 403 del operador, el 409 por doble anulación, la devolución de stock dentro de la transacción y el 503 al apagar el servicio interno.

Varios ajustes de interfaz salieron de **mis pruebas manuales**, no del plan inicial: botón **Buscar** en las listas, confirmación **Sí/No** antes de guardar y de quitar una línea, acciones con íconos de color y tooltip, detalle desde un botón y no desde el nombre, categorías inactivas fuera de los selectores, búsqueda de productos desde 3 letras y un modal informativo al expirar la sesión.

## 5. Cómo se validó

- **Pruebas automatizadas:** 23 pruebas según `dotnet test`: 14 unitarias (11 métodos; 3 con `[Theory]` y varios casos) y 9 de integración contra un SQL Server real. Verifiqué que fallan al romper una regla (cambio del límite de stock y quitar la condición del `UPDATE`).
- **Archivos `http/`:** una petición por caso de cada endpoint, incluidos los errores esperados (401, 403, 409, 503).
- **Recorrido E2E manual:** `docs/e2e-checklist.md`, 28 pasos con Docker desde cero, ejecutado por mí sin incidencias.
- **Revisión de cada cambio antes del commit:** diff, compilación sin advertencias y búsqueda de mis secretos en lo modificado.

## 6. Qué no se delegó

- **Decisiones de arquitectura y de alcance:** las propuso la IA y las decidí yo (por ejemplo, el filtro de órdenes por día, los supuestos S1 a S8, y recortar lo que no entraba en el tiempo).
- **Seguridad y secretos:** la política de `user-secrets` y `.env`, qué datos de prueba se documentan y la revisión final de que no haya secretos en el repositorio.
- **Todos los commits y el envío:** `git commit`, `git push` y la publicación del repositorio.
- **La verificación final:** las pruebas manuales y la ejecución de todo antes de cada entrega parcial.

Donde más ayudó fue en convertir el análisis en decisiones numeradas y en avanzar rápido en código repetitivo (CRUD, validadores, `.http`). También me sirvió para aprender lo que no dominaba, como las pruebas automatizadas con Testcontainers. Hubo que desconfiar en los detalles que solo aparecen al ejecutar: archivos de proyecto reescritos, una prueba que no protegía nada, comportamientos de la interfaz. Por eso no subí nada sin probarlo. Lo que haría distinto: daría mis convenciones (nombres de BD, puertos) desde el inicio y escribiría las pruebas junto con cada bloque, no al final.
