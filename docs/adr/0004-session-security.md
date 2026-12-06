# ADR 0004 — Sesión por cookie opaca y token hasheado

- Estado: Aceptada
- Fecha: 2026-12-06

## Contexto

Apócrifo no tiene cuentas ni login. La partida se identifica con una sesión que el jugador
puede retomar. La auditoría de seguridad señaló que un identificador de sesión en la URL
aparece en logs, historial y cabeceras `Referer`, y que guardar el token en claro en la base
de datos convierte una fuga de datos en un robo de partidas.

El juego es de un solo jugador y no necesita sesiones compartidas ni tokens stateless.

## Decisión

- El servidor genera un token aleatorio de **256 bits** (32 bytes) codificado en base64url.
- El token en claro **solo** viaja en una cookie; nunca se guarda en la base de datos ni en
  la URL.
- La base de datos guarda `SHA-256(token)` en `sessions.id`; el repositorio busca por ese
  hash.
- La cookie de sesión es `HttpOnly`, `Secure` sobre HTTPS, `SameSite=Strict`, `Path=/` y
  caduca a los **7 días**. No hay identificador de sesión en la URL.
- Endpoints de sesión:
  - `POST /api/sessions`
  - `GET /api/sessions/current`
  - `POST /api/sessions/current/actions`
- Las peticiones que cambian estado exigen antiforgery de ASP.NET Core con cabecera
  `X-CSRF-TOKEN`; el token se obtiene de un endpoint `GET /api/antiforgery/token`.
- Las sesiones expiradas se excluyen en la lectura. La limpieza periódica de filas queda
  para una fase posterior.
- Los errores y logs no incluyen el token en claro.

## Consecuencias

- Una fuga de la base de datos no permite reutilizar sesiones.
- El token no aparece en logs de acceso ni en `Referer`.
- La WebApp debe gestionar cookie y cabecera CSRF; no puede usar `localStorage`.
- La migración `AddSessionExpiry` deja las sesiones anteriores como expiradas
  (`expires_at = -infinity`); es aceptable porque no hay usuarios en producción.
- El modelo sigue siendo stateful: una sesión es una fila, no un JWT.

## Alternativas descartadas

- **GUID en la URL**: cómodo, pero el identificador se filtra en logs e historial y, si es
  la única credencial, cualquiera que lo lea entra en la partida.
- **Guardar el token en claro como clave**: una fuga de base de datos entrega sesiones
  activas.
- **JWT stateless**: añade firma, rotación y revocación sin resolver ningún problema de este
  MVP; el estado ya vive en Postgres.
- **`localStorage`**: accesible desde JavaScript y expuesto a XSS; la cookie `HttpOnly` es
  mejor para este caso.
