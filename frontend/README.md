# Frontend

Aplicación Angular 22 con Angular Material (D24). Solo llama a `/api`: en desarrollo, el proxy de Angular lo
redirige a la API en `http://localhost:5080`; en Docker lo hará nginx (D19). Nunca llama al servicio interno.

## Requisitos

- Node.js 22 (LTS) y npm.
- La API en marcha en `http://localhost:5080` (ver el README de la raíz).

## Comandos

Desde esta carpeta:

| Comando | Qué hace |
|---|---|
| `npm install` | Instala las dependencias (o `npm ci` para una instalación exacta desde `package-lock.json`) |
| `npm start` | Servidor de desarrollo en `http://localhost:4200`, con el proxy de `/api` |
| `npm run build` | Compila a `dist/frontend` |

Usuarios de prueba: `admin` y `operador` (contraseñas en `http/auth.http`).

## Estructura

```
src/app/
├─ core/
│  ├─ auth/      AuthService (sesión en sessionStorage), guards e interceptor del token
│  ├─ http/      interceptor de errores y helper de ProblemDetails
│  └─ models/    tipos de los DTO de la API
├─ shared/       toast, diálogo de confirmación y componentes reutilizables
├─ features/     una carpeta por pantalla o grupo de pantallas (con carga diferida)
└─ layout/       shell con la barra superior y el menú lateral
```

## Cómo funciona

- **Sesión:** el token y el usuario se guardan en `sessionStorage` (S7), así que se pierden al cerrar la
  pestaña. En cada navegación se revisa que el token exista y no haya expirado (`exp` del JWT); si no,
  se muestra el aviso "Sesión expirada" en un modal y, al aceptarlo, se vuelve al login.
- **Roles:** el Operador consulta y registra órdenes; solo el Admin crea, edita, activa o desactiva
  categorías y productos, y anula órdenes. La interfaz oculta lo que no corresponde, pero la API es la
  que decide.
- **Errores:** el 401 muestra el aviso de sesión expirada y cierra la sesión; el 403 y los errores de conexión muestran un aviso; el 400 y el 409
  los muestra cada pantalla en contexto, con los mensajes de la API.
- **Fechas:** se muestran con el desfase fijo `-0500` (Lima, D25) y los filtros por día se envían como
  `yyyy-MM-dd`.
