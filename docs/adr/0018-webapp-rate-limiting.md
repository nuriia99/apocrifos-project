# ADR 0018 - Rate limiting por IP de cliente en la WebApp

- Estado: Aceptada
- Fecha: 2026-12-27

## Contexto

La API limita las peticiones de sesión a 30/min por IP (`SessionPolicy`), usando la IP
resuelta tras `UseForwardedHeaders`. La WebApp llama a la API desde el servidor (el mismo
`HttpClient` del circuito), así que para la API todas las peticiones salen de la IP del
contenedor de la WebApp. Además, la WebApp no tenía rate limiting propio en su único
endpoint HTTP que crea sesiones (`POST /session/start`): un cliente podía insistir en crear
partidas desde el navegador y compartir el cupo de la API con el resto.

El juego es de un solo jugador, pero la WebApp es pública y conviene acotar el abuso del
endpoint de inicio sin añadir infraestructura.

## Decisión

- La WebApp aplica `UseForwardedHeaders` (igual que la API: `X-Forwarded-For`/`Proto`,
  `ForwardLimit = 1`, sin proxies conocidos) para particionar por IP real del cliente
  detrás de Container Apps.
- Política `webapp-session-start`: ventana fija de **10 peticiones/minuto por IP**, sin
  cola, sobre `SessionController.Start` (`POST /session/start`).
- Al rechazar devuelve `429`, cabecera `Retry-After: 60` y un texto plano breve; no genera
  HTML desde C#.
- La API mantiene su política de 30/min por IP. La IP de partición se extrae en un helper
  interno `ResolveClientPartitionKey` para poder testearla.

## Consecuencias

- Crear partidas desde la WebApp queda acotado por cliente, no por el contenedor compartido.
- El límite de la API para las acciones del circuito sigue siendo por IP del contenedor de
  la WebApp (30/min global); es aceptable para un único jugador y para el free tier. Si el
  juego crece a varios jugadores habría que propagar identidad de sesión o mover el límite
  por circuito.
- `AddApocrifoForwardedHeaders` en la WebApp asume que solo el ingress de Container Apps
  puede alcanzarla, igual que en la API.

## Alternativas descartadas

- **Solo confiar en el límite de la API**: todas las peticiones de la WebApp comparten una
  única IP de salida y un cliente podía consumir el cupo de todos.
- **Rate limiting en el circuito de Blazor**: las acciones del juego no pasan por un
  endpoint HTTP propio; la API ya limita esas llamadas.
- **Middleware o servicio externo (API Management, Redis)**: coste y complejidad para un
  juego de un jugador; la ventana fija en proceso es suficiente.
