# Bloque 7 — Integración continua con GitHub Actions

Instrucciones para Claude Code. Reto VIKTALEA, versión 1.1 — 21/12/2026 (después de la entrega `v1.0`).

**Estado: cerrado el 22/12/2026.** PR #1 fusionado con merge commit (`1b44598`), checks `backend`, `frontend` y `docker` en verde en la corrida de `main` y la insignia del README en verde. Ruleset `main-protection` activo; el push directo a `main` fue rechazado (GH013). **No se creó el tag `v1.1`** (decisión de Carlos: el tag se reserva para el próximo entregable, como el despliegue); `v1.0` sigue en `02558ed`. Duraciones medidas: `backend` 1 min 8 s, `frontend` 22 s, `docker` 40 s. Corrección durante la ejecución: el job `docker` genera un `.env` aleatorio, porque `.env.example` va vacío y el compose exige las variables.

Cambios v1.1: **no se hace push ni merge a `main`** mientras Viktalea no responda. El PR queda abierto y la sección D se divide en D1 (ahora) y D2 (después de la respuesta). Se trabaja en el mismo repositorio, no en un fork.
Tiempo estimado: 1 a 2 h, contando un par de corridas fallidas en Actions. Referencia obligatoria: `docs/decisiones-arquitectura.md` (D22, secciones 7 y 9), `docs/bloque-5-pruebas.md` y `CLAUDE.md`.

## Forma de trabajo

1. Lee `docs/decisiones-arquitectura.md`, `docs/bloque-5-pruebas.md` y `backend/tests/CatalogOrders.IntegrationTests/ApiFixture.cs` antes de empezar.
2. Trabaja por secciones (A → D). Antes de cada sección presenta un plan corto: archivos a crear o cambiar. Espera mi OK.
3. Al terminar cada sección, detente y lista lo que hiciste y cómo verificarlo. Yo ejecuto, reviso, hago el commit y el push. No hagas commits ni push.
4. **El tag `v1.0` no se toca.** Todo el trabajo va en la rama `ci/github-actions`, creada desde `main`, y entra a `main` por pull request.
5. **Prohibido hacer push o merge a `main`** hasta que Viktalea responda: el evaluador puede seguir revisando `main`. Los push van solo a `ci/github-actions`; el PR se abre pero **no se fusiona ni se le activa auto-merge**. Si algún paso implica tocar `main`, detente y avísame.
6. **No hay secretos en el workflow.** `ApiFixture` genera contraseñas y claves aleatorias en cada corrida y usa el entorno `Testing`, que no carga user-secrets. Si alguna prueba pidiera un secreto, detente y avísame; no agregues secretos de GitHub por tu cuenta.
7. Nunca desactives, marques como `Skip` ni filtres una prueba para que el CI pase en verde. Si una prueba falla en el runner y no en mi PC, se investiga la causa.
8. **Carlos está aprendiendo DevOps.** En cada plan explica en 2 o 3 líneas el concepto que usas y por qué (tabla de abajo).

## Conceptos que usa este bloque (para explicar a Carlos)

| Concepto | Qué es | Dónde se usa |
|---|---|---|
| Workflow | Archivo YAML en `.github/workflows/` que GitHub ejecuta ante un evento (push, PR, botón manual) | `ci.yml` |
| Job y step | Un job corre en su propia máquina virtual limpia (runner); los jobs corren en paralelo. Los steps de un job corren en orden y comparten disco | `backend`, `frontend`, `docker` |
| Runner `ubuntu-latest` | Máquina virtual de GitHub, gratuita en repos públicos, que ya trae Docker, .NET y Node | Los 3 jobs |
| Action | Paso reutilizable publicado por terceros (`uses: actions/checkout@vN`) | checkout, setup-dotnet, setup-node, cache, upload-artifact |
| Caché | Guarda carpetas entre corridas (paquetes NuGet, npm) con una clave; si la clave no cambia, no se vuelven a descargar | NuGet y npm |
| Artefacto | Archivo que el workflow guarda al terminar y se descarga desde la corrida | Resultados `.trx` de las pruebas |
| `concurrency` | Si llega un push nuevo a la misma rama, cancela la corrida anterior | Encabezado del workflow |
| `permissions` | Permisos del token que GitHub entrega al workflow; `contents: read` solo permite leer el código | Encabezado del workflow |
| Status check | Resultado (verde o rojo) de cada job, visible en el commit y en el PR | Sección D |
| Ruleset | Regla de GitHub sobre una rama: exigir PR, exigir checks, bloquear force push | Sección D |

## Sección A — Workflow `ci.yml` (≈ 30 min)

Crear la rama `ci/github-actions` desde `main` (la crea Carlos) y el archivo `.github/workflows/ci.yml` con nombre `CI`.

**Encabezado:**
- Disparadores: `push` a `main`, `pull_request` a `main` y `workflow_dispatch`. **Sin filtros `paths`**: un check obligatorio que no corre deja el PR esperando para siempre (sección D).
- `concurrency`: grupo `${{ github.workflow }}-${{ github.ref }}` con `cancel-in-progress: true`.
- `permissions: contents: read`.
- Variables de entorno globales: `DOTNET_NOLOGO: true` y `DOTNET_CLI_TELEMETRY_OPTOUT: true`.
- Comentario al inicio: **los ids y nombres de los jobs (`backend`, `frontend`, `docker`) son los checks obligatorios del ruleset de `main`; si cambian, hay que actualizar el ruleset o el merge queda bloqueado.**

**Versiones de las actions:** usar la última versión mayor (`@vN`) de `actions/checkout`, `actions/setup-dotnet`, `actions/setup-node`, `actions/cache` y `actions/upload-artifact`. Verifícalas en la página de releases de cada una antes de escribir el archivo y dime cuáles usaste.

**Job `backend`** (`name: backend`, `runs-on: ubuntu-latest`, `timeout-minutes: 20`):
1. Checkout.
2. `actions/setup-dotnet` con `global-json-file: backend/global.json`.
3. Caché de NuGet con `actions/cache` sobre `~/.nuget/packages`, clave con el SO y `hashFiles('backend/**/*.csproj', 'backend/Directory.Packages.props')`. No uses `cache: true` de `setup-dotnet`: exige archivos `packages.lock.json`, que el repo no tiene.
4. `dotnet restore backend/CatalogOrders.sln`.
5. `dotnet build backend/CatalogOrders.sln -c Release --no-restore`.
6. Pruebas unitarias (fallan rápido, sin Docker): `dotnet test backend/tests/CatalogOrders.UnitTests -c Release --no-build --logger "trx;LogFileName=unit.trx" --results-directory TestResults`.
7. Pruebas de integración (Testcontainers usa el Docker del runner): lo mismo sobre `backend/tests/CatalogOrders.IntegrationTests` con `integration.trx`.
8. `actions/upload-artifact` con `if: always()`, nombre `test-results` y la carpeta `TestResults`, para descargar los `.trx` aunque algo falle.

**Job `frontend`** (`name: frontend`, `timeout-minutes: 15`, `defaults.run.working-directory: frontend`):
1. Checkout.
2. `actions/setup-node` con `node-version: 22` (igual que `frontend/Dockerfile`; Angular 22 pide `^22.22.3`), `cache: npm` y `cache-dependency-path: frontend/package-lock.json`.
3. `npm ci`.
4. `npm run build`.

Sin `ng lint` ni `ng test`: el repo no tiene lint configurado ni archivos `.spec.ts`. Queda como mejora (sección C).

**Job `docker`** (`name: docker`, `timeout-minutes: 20`):
1. Checkout.
2. `cp .env.example .env` (solo existe dentro del runner; nunca se versiona).
3. `docker compose config --quiet` (valida el YAML y las variables).
4. `docker compose build`.

**Verificación (local, antes del push):**
1. El YAML es válido: ábrelo en VS Code con la extensión "GitHub Actions" o pásalo por `actionlint` si está a mano. No es obligatorio.
2. Los mismos comandos corren en mi PC desde la raíz: `dotnet build -c Release`, las dos pruebas con `--no-build`, `npm ci && npm run build` en `frontend/` y `docker compose build`.

## Sección B — Primera corrida y corrección de fallos (≈ 20 a 45 min)

1. Carlos hace commit, `git push -u origin ci/github-actions` y abre el PR hacia `main` (título `ci: build, test and docker workflow`).
2. En la pestaña **Actions** (o en el PR, sección Checks) se ve cada job. Claude Code explica cómo leer un fallo: abrir el job rojo, expandir el step rojo, buscar la primera línea de error (no la última), y para las pruebas descargar el artefacto `test-results` y abrir el `.trx`.
3. Carlos pega en Claude Code el log del step que falló. Claude Code propone la corrección, explica la causa y espera OK. Un commit por corrección (`ci: fix ...`).

Causas probables y qué revisar primero:

| Síntoma | Causa probable | Qué hacer |
|---|---|---|
| `run.sh: $'\r': command not found` | Finales de línea CRLF | `.gitattributes` ya tiene `*.sh text eol=lf`; confirmar con `git ls-files --eol db/init/run.sh` |
| Integración tarda o vence el tiempo | Descarga de la imagen de SQL Server (≈ 1,5 GB) en el runner | Normal la primera vez (2 a 3 min). Si pasa de 20 min, revisar el log de Testcontainers |
| `db/init was not found` | `FindInitFolder` no encuentra la carpeta desde `bin/Release` | Revisar la ruta impresa en el error; no cambiar el código de producción sin avisar |
| Diferencias de mayúsculas en rutas | Linux distingue mayúsculas y Windows no | Corregir el nombre del archivo o de la referencia |
| `npm ci` falla por el lockfile | `package-lock.json` desincronizado con `package.json` | Regenerar en local con `npm install` y commitear el lockfile |
| `ng build` falla por budgets | Límites de tamaño de `angular.json` | Mostrarme los números antes de subir el límite |
| `docker compose` pide variables | Falta alguna en `.env.example` | Agregarla a `.env.example` con un valor de ejemplo |

**Verificación:** los tres checks (`backend`, `frontend`, `docker`) en verde en el PR. Anotar cuánto tardó cada job.

## Sección C — Documentación (≈ 15 min)

Se agrega a la misma rama y PR.

1. **README:**
   - Insignia al inicio, debajo del título: `[![CI](https://github.com/cesmar/catalog-orders/actions/workflows/ci.yml/badge.svg)](https://github.com/cesmar/catalog-orders/actions/workflows/ci.yml)`.
   - Sección corta "Integración continua" junto a "Pruebas": qué corre cada job, cuándo se dispara, cuánto tarda (dato de la sección B) y que `main` solo acepta cambios por PR con los tres checks en verde.
2. **`docs/decisiones-arquitectura.md` → v1.8:**
   - Nueva decisión **D26 — CI y protección de `main`**: workflow con 3 jobs en paralelo, sin secretos, ruleset estricto sin excepciones, auto-merge.
   - Sección 7: el punto "Pipeline de CI" pasa de "sin hacer" a "hecho después de la entrega (v1.1)". Agregar como mejoras pendientes: fijar las actions por SHA, lint y pruebas de frontend, y CD (despliegue).
   - Sección 9: fila nueva "CI" con dónde está (`.github/workflows/ci.yml`) y cómo verificarlo (insignia y pestaña Actions).
3. **`CLAUDE.md`:** en "Comandos", el CI y cómo correr en local lo mismo que el workflow. En "Forma de trabajo", una regla nueva: **todo cambio, incluidos los de docs, va en una rama con PR; nunca push directo a `main`.**
4. Copiar este archivo a `docs/bloque-7-ci.md`.

**Verificación:** el PR vuelve a pasar en verde con los cambios de docs (confirma que no hay filtros `paths`). La insignia en la vista del README de la rama puede decir "no status" hasta el merge, porque muestra la rama por defecto: es normal.

## Sección D — Protección de `main`, merge y tag (la hace Carlos en GitHub)

Sin código. Claude Code solo guía y revisa. Se divide en dos partes: **D1 se hace ahora** (no cambia el contenido de `main`) y **D2 espera la respuesta de Viktalea**. El ruleset funciona porque el repo es público (en un repo privado de cuenta gratuita la regla no se aplica).

### D1 — Ruleset, sin merge (≈ 10 min, después de la primera corrida en verde)

Se hace después de la primera corrida en verde, porque GitHub solo ofrece como checks obligatorios los que ya vio. Crear el ruleset ahora es útil: además de proteger `main`, impide un merge o push accidental mientras se espera.

1. **Settings → General → Pull Requests:** activar **Allow auto-merge** y **Automatically delete head branches**. Solo habilita las opciones; no fusiona nada.
2. **Settings → Rules → Rulesets → New ruleset → New branch ruleset:**
   - Nombre: `main-protection`. Enforcement status: **Active**.
   - Bypass list: **vacía** (sin excepciones, ni siquiera para Carlos).
   - Target branches: **Include default branch**.
   - Reglas:
     - **Restrict deletions.**
     - **Require a pull request before merging**, con *Required approvals* en **0** (GitHub no deja aprobar el PR propio).
     - **Require status checks to pass**, con **Require branches to be up to date before merging**, y los checks `backend`, `frontend` y `docker` (buscarlos por nombre; si no aparecen, la primera corrida aún no terminó).
     - **Block force pushes.**
   - Guardar.
3. **No activar auto-merge en el PR ni pulsar Merge.** El PR queda abierto, con los checks en verde.

**Verificación D1:**
1. En el PR, la caja de merge muestra las reglas del ruleset y los tres checks como requeridos.
2. `main` sigue en el mismo commit que antes: `git ls-remote origin main` da el mismo hash que `git rev-parse v1.0` (si `v1.0` era el último commit de `main`).

### D2 — Merge y tag (≈ 10 min, solo después de la respuesta de Viktalea)

1. En el PR, **Enable auto-merge** (método *Squash and merge* o *Create a merge commit*, el que Carlos prefiera). Si los checks están verdes, se fusiona al momento y la rama se borra sola. Si `main` no cambió desde que se abrió el PR, no hace falta actualizar la rama.
2. En local: `git switch main`, `git pull` y `git branch -d ci/github-actions`.
3. **Probar la regla:** `git commit --allow-empty -m "test: direct push"` y `git push origin main`. Debe ser rechazado con un mensaje que menciona el ruleset. Después, deshacer el commit local con `git reset --hard origin/main`.
4. **Tag (omitido, ver el estado al inicio):** `git tag -a v1.1 -m "CI con GitHub Actions y protección de main"` y `git push origin v1.1`. El ruleset protege ramas, no tags, así que este push pasa.

**Verificación D2:**
1. La pestaña Actions muestra la corrida del `push` a `main` (la del merge) en verde.
2. El push directo del paso 3 fue rechazado.
3. `v1.0` sigue apuntando al mismo commit: `git rev-parse v1.0` da el mismo hash que antes.
4. La insignia del README en la página principal del repo está en verde.

## Forma de trabajar después de D2

Cada ajuste futuro, incluidos los de portafolio (mientras D2 no se haga, los cambios esperan en su rama sin merge):
1. `git switch -c <tipo>/<tema>` (por ejemplo `fix/readme-typo`, `feat/...`, `docs/...`).
2. Commit y `git push -u origin <rama>`.
3. Abrir el PR y activar auto-merge.
4. Cuando el CI pasa, GitHub fusiona y borra la rama. En local: `git switch main && git pull`.

Para varios cambios chicos, agruparlos en una sola rama. Para un typo, editar desde la web de GitHub, que crea la rama y el PR.

## Fuera de este bloque

CD (despliegue automático), Dependabot, análisis de código (CodeQL), lint y pruebas de frontend, cobertura, actions fijadas por SHA. Quedan como mejoras en la sección 7 de decisiones.

## Commits sugeridos

Todos van a la rama `ci/github-actions`; ninguno a `main`.

1. `ci: build, test and docker workflow` (A)
2. `ci: fix ...` (B, uno por corrección, si hace falta)
3. `docs: ci badge, workflow notes and decisions v1.8` (C)
