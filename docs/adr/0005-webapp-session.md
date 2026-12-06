# ADR 0005 — Sesión de la WebApp por circuito

- Estado: Aceptada
- Fecha: 2026-12-06

## Contexto

La API usa una cookie de sesión `HttpOnly` con un token opaco (ADR 0004). La WebApp es
Blazor Web App con interactividad de servidor: los componentes se ejecutan en el servidor
y llaman a la API desde allí.

El navegador no puede enviar la cookie de la API directamente a la WebApp si la API vive en
otro host, y la WebApp no debe guardar el token en `localStorage`.

## Decisión

- La WebApp crea un `HttpClient` **scoped por circuito** con un `CookieContainer`.
- El cliente obtiene el token CSRF y llama a la API desde el servidor; la cookie de sesión
  de la API se queda en la memoria del circuito.
- La cookie de la API no se expone al navegador.
- La partida vive mientras vive el circuito de Blazor Server. Una recarga completa de la
  página empieza un circuito nuevo y una partida nueva.
- No hay proxy ni CORS en F1d-1.

## Consecuencias

- No hay que abrir CORS ni cambiar `SameSite`; la cookie de la API nunca está en el
  navegador.
- La primera UI jugable es pequeña y testeable.
- Recargar la página pierde la partida visible; la sesión de la API queda huérfana hasta
  que expira. El "guardar y retomar" entre recargas queda para una fase posterior.
- El despliegue de la WebApp en ACA es F1d-2.

## Alternativas descartadas

- **Cookie propia cifrada en la WebApp**: permite retomar entre recargas, pero exige
  DataProtection, leer la cookie inicial y sincronizarla con el circuito.
- **Proxy same-origin**: conserva la cookie de la API en el navegador y la sesión completa,
  pero añade proxy, CSRF y interoperabilidad JavaScript.
- **Llamadas directas del navegador con CORS**: obliga a `SameSite=None`, CORS con
  credenciales y más superficie; no aporta nada para un solo jugador.
