# ADR 0019 - Rate limiting de acciones de la API por sesión

- Estado: Aceptada
- Fecha: 2026-12-27

## Contexto

La API aplicaba una única política de 30 peticiones/minuto por IP a todo
`SessionsController`. La WebApp llama a la API desde el servidor, así que todas las
peticiones de todos los jugadores salen de la misma IP del contenedor: una sesión podía
agotar el cupo compartido y bloquear a las demás.

El inicio de sesión (`POST /api/sessions`) sigue necesitando un límite por IP, ni siquiera
la WebApp quiere permitir creación masiva de partidas. Pero las acciones de una partida ya
identificada pueden separarse por sesión.

## Decisión

- `SessionPolicy` (30/min por IP) se aplica solo a `POST /api/sessions`.
- `SessionActionPolicy` (30/min) se aplica a `GET /api/sessions/current`,
  `POST /api/sessions/current/actions` y `POST /api/sessions/current/free-action`.
- La partición de `SessionActionPolicy` usa `session:<SHA-256 del token>` a partir de la
  cookie HttpOnly de sesión, reutilizando `ISessionTokenService`. Si no hay cookie, cae a
  `ip:<IP>` para que las peticiones sin sesión también queden acotadas.
- El límite sigue siendo una ventana fija en memoria por instancia y no guarda el token en
  claro como clave.

## Consecuencias

- Varias sesiones pueden compartir la IP de salida de la WebApp sin consumir el cupo de las
  demás.
- Un cliente que borre o rote la cookie de sesión cae al cupo por IP.
- El límite de acciones deja de ser global para el contenedor de la WebApp.

## Alternativas descartadas

- **Propagar `X-Forwarded-For` del navegador hasta la API**: cabecera falsificable desde el
  cliente si la API es accesible; añade confianza entre servicios que no compensa.
- **Subir el límite global de 30/min**: seguía permitiendo que una sesión agotara el cupo
  de todas y abría la puerta a abuso.
- **Limitar solo en la WebApp**: las acciones del circuito de Blazor no pasan por un
  endpoint HTTP propio; la API debe seguir siendo la última barrera.
