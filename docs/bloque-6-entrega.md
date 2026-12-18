# Bloque 6 — Entrega

Instrucciones para Claude Code. Reto VIKTALEA, versión 1.
Tiempo estimado: 1,5 h (+ 20 min de CI solo si la holgura sigue intacta). Referencia obligatoria: el enunciado (secciones 7.5, 9 y 12), `docs/decisiones-arquitectura.md` y `CLAUDE.md`.

## Forma de trabajo

1. Antes de cada sección presenta el índice o la lista de cambios. Espera mi OK.
2. Al terminar cada sección, detente. Yo reviso y hago el commit. No hagas commits ni cambies la visibilidad del repositorio.
3. Todo lo que diga el README debe ser verdad en el código actual: cada comando se prueba antes de escribirlo.
4. Ningún secreto real en archivos versionados. Las credenciales de los usuarios de prueba sí se documentan (S8).

## Sección A — README (≈ 35 min)

`README.md` en la raíz, en español, con este índice:

1. **Qué es:** dos o tres líneas del reto y un diagrama ASCII de la sección 1 del documento de decisiones.
2. **Prerrequisitos:** .NET SDK 8 (versión de `global.json`), Node LTS y Angular CLI (versión del bloque 4), Docker Desktop. Con enlaces oficiales.
3. **Inicio rápido con Docker (recomendado):**
   - `cp .env.example .env` (y en PowerShell, `Copy-Item`), qué variables cambiar y requisitos de la contraseña de `sa`.
   - `docker compose up --build`.
   - URLs: frontend, Swagger de la API, `/health`.
4. **Ejecución sin Docker (D23):**
   - SQL Server local o solo el contenedor `sqlserver`.
   - Scripts en orden con `sqlcmd -v AppPassword=... ReaderPassword=...` (comando exacto) o SSMS en modo SQLCMD.
   - Comandos `dotnet user-secrets set` exactos para la API y el servicio interno.
   - `dotnet run` de ambos proyectos (puertos 5080 y 5090) y `npm ci && ng serve` en `frontend/`.
5. **Usuarios de prueba:** tabla con `admin` / `Admin123!` (Admin) y `operador` / `Operador123!` (Operador), y qué puede hacer cada uno (sección 3 de decisiones).
6. **Datos semilla:** qué categorías y productos vienen y cuáles sirven para probar reglas (stock 0, stock 2, producto inactivo, categoría inactiva).
7. **Flujo de una orden:** la secuencia de la sección 5 de decisiones resumida, con los códigos HTTP posibles (201, 400, 409, 503).
8. **Cómo probar la API:** archivos de `http/` y Swagger con el botón Authorize.
9. **Pruebas:** `dotnet test backend/CatalogOrders.sln`; aclarar que las de integración necesitan Docker (Testcontainers) y cuánto tardan.
10. **Estructura del repositorio:** árbol corto con una línea por carpeta.
11. **Documentación:** enlaces a `docs/decisiones-arquitectura.md`, `docs/uso-de-ia.md` y `docs/e2e-checklist.md`.
12. **Problemas comunes:** puerto 5080 o 14330 ocupado, `run.sh` con CRLF, Docker sin memoria suficiente para SQL Server (mínimo 2 GB), certificado de `sqlcmd` (`-C`).

**Verificación:** Sección D de este bloque.

## Sección B — Decisiones finales (≈ 10 min)

- Revisar `docs/decisiones-arquitectura.md` contra el código y corregir lo que cambió durante la implementación (nombres, códigos HTTP, paquetes).
- Marcar la versión final y agregar en la sección 7 la deuda real que quedó (por ejemplo, lo que se recortó por tiempo).
- Añadir al final una sección corta "Cómo se cumple cada punto del enunciado": tabla con requisito, dónde está y cómo verificarlo. Ayuda al evaluador y a la sustentación.

## Sección C — Uso de IA (≈ 20 min)

`docs/uso-de-ia.md` (entregable obligatorio, punto 9 del enunciado). Claude Code arma la estructura y el borrador; **Carlos completa y corrige con su experiencia real**, porque esto se sustenta en la entrevista.

1. **Herramientas:** Claude (planificación, decisiones y redacción de instrucciones por bloque) y Claude Code (implementación por secciones con revisión humana).
2. **Forma de trabajo:** decisiones numeradas → confirmación de Carlos → instrucciones por bloque → plan por sección → OK → implementación → revisión, ejecución y commit por Carlos.
3. **Qué generó la IA:** por bloque, en una tabla (bloque, qué se generó, cuánto se ajustó).
4. **Qué se corrigió y por qué:** 4 a 6 casos concretos. Candidatos ya conocidos: la inconsistencia de `db-init` en el bloque 1, el renombre de esquemas a `Cat` y `Sale` y la BD `db_dev_catalogOrders`, los problemas de Docker con WSL, y lo que haya salido en los bloques 2 a 5.
5. **Cómo se validó:** pruebas automatizadas, archivos `.http`, recorrido E2E y revisión de cada diff antes del commit.
6. **Qué no se delegó:** decisiones de arquitectura y alcance, revisión de seguridad y de secretos.

## Sección D — Prueba desde un clon limpio (≈ 15 min)

La prueba más importante de la entrega: "el evaluador no debe adivinar pasos".

1. Clonar el repositorio en una carpeta nueva (`git clone ... C:\temp\catalog-orders-check`).
2. Seguir el README **al pie de la letra**, sin usar nada que no diga, primero con Docker.
3. Hacer login, registrar una orden y abrir Swagger.
4. Cada paso que falle o que haya que adivinar se corrige en el README.
5. Si da tiempo, repetir la ruta sin Docker.

## Sección E — Secretos y publicación (≈ 10 min)

1. Confirmar que `.env` nunca se versionó: `git log --all --full-history -- .env` sin resultados.
2. Buscar secretos en todo el historial con gitleaks:
   `docker run --rm -v "${PWD}:/repo" zricethezav/gitleaks:latest git /repo -v`
3. Si aparece un secreto real (no las contraseñas de prueba documentadas), **detente y avísame** antes de reescribir el historial: se cambia el secreto y se decide cómo limpiar.
4. Etiqueta `v1.0` en el commit final.
5. Carlos cambia la visibilidad del repositorio a público en GitHub (Settings → General → Danger Zone → Change visibility) y abre el enlace en una ventana privada para confirmar que se ve.
6. Carlos envía el correo de entrega con el enlace.

## Sección F — CI (opcional, ≈ 20 min, solo con holgura intacta)

`.github/workflows/ci.yml`, en `push` y `pull_request` a `main`:
- Job `backend` en `ubuntu-latest`: `actions/setup-dotnet` con `global.json`, `dotnet restore`, `dotnet build --no-restore`, `dotnet test --no-build` (Testcontainers funciona porque el runner trae Docker).
- Job `frontend`: `actions/setup-node` con caché de npm, `npm ci` y `npm run build` en `frontend/`.
- Insignia de estado en el README.

**Verificación:** el workflow pasa en verde en GitHub tras el push. Si falla y no se arregla en 10 minutos, se quita y queda como mejora en la sección 7.

## Fuera de este bloque

Despliegue en la nube, CD, cambios funcionales.

## Commits sugeridos

1. `docs: readme with docker and local setup, test users and flow` (A)
2. `docs: final architecture decisions and requirements map` (B)
3. `docs: ai usage report` (C)
4. `docs: readme fixes from clean clone test` (D, si hubo cambios)
5. `ci: build and test workflow` (F, opcional)
