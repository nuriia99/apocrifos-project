# ADR 0013 - Retomar partida entre recargas en la WebApp

- Estado: Aceptada
- Fecha: 2026-12-21

## Contexto

El ADR 0005 dejó la sesión de la WebApp limitada al circuito de Blazor Server: la cookie de
la API vivía en el `CookieContainer` del `HttpClient` scoped del circuito, así que recargar
la página creaba un circuito nuevo y empezaba una partida nueva aunque la sesión siguiera
guardada en la API.

La API ya expone `GET /api/sessions/current` y acepta la cookie opaca de sesión. Hace falta
que el navegador conserve esa sesión entre recargas sin exponer el token a JavaScript ni
guardarlo en `localStorage`.

## Decisión

- **Cookie propia de la WebApp** (`apocrifo.webapp.session`): HttpOnly, Secure cuando la
  petición es HTTPS, SameSite=Strict, path `/` y expiración configurable con
  `WebAppSession:LifetimeDays` (7 días por defecto). Contiene el mismo token opaco de
  sesión de la API; no se expone a JavaScript.
- **Alta de partida con formulario POST** a `/session/start` (controller MVC de la WebApp)
  con token antiforgery de Blazor. El controller llama a la API con el `GameApiClient`,
  lee el token de la cookie de la API desde `GameApiCookieJar`, fija la cookie de la WebApp
  y redirige a `/`. Los botones «Nueva partida» son formularios estándar, no eventos
  Blazor, porque hace falta una respuesta HTTP para fijar la cookie HttpOnly.
- **Lectura al cargar**: en el prerender, `Home.razor` lee la cookie desde `HttpContext` y
  pasa el token al circuito interactivo con `PersistentComponentState`. El circuito siembra
  su `CookieContainer` con `GameApiCookieJar.SeedSession` y llama a `GET
  /api/sessions/current` (`GameSessionState.ResumeAsync`).
- **Sesión ausente o caducada**: si la API responde `session_token_missing` o
  `session_not_found`, la WebApp muestra el prólogo sin error y permite empezar una partida
  nueva; la cookie antigua se sobrescribe al iniciar.
- **Estado del diario**: el diario sigue viviendo en memoria del circuito y se reinicia al
  recargar; lo que se retoma es la partida de la API (carta, turno, banderas, inventario).
  El registro persistente de turnos sigue en `action_log`.

## Consecuencias

- Recargar la página retoma la partida en la carta y turno actuales, también tras un
  reinicio o scale-to-zero de la WebApp, porque el token está en el navegador y la partida
  en la API.
- La cookie de la API nunca se expone al navegador; el navegador solo ve la cookie HttpOnly
  de la WebApp.
- Cambiar el nombre de la cookie de la API exige actualizar `WebAppSessionCookie.ApiCookieName`;
  un test comprueba que coincide con `SessionCookie.Name` de la WebApi.
- Iniciar una partida nueva desde una partida en curso crea una sesión nueva en la API y
  deja la anterior huérfana hasta que expira, igual que antes.

## Alternativas descartadas

- **Guardar el token en memoria del servidor por identificador de navegador**: se pierde al
  reiniciar o escalar a cero la WebApp y añade estado compartido innecesario.
- **`localStorage` o cookie no HttpOnly**: expone el token a XSS y contradice la política de
  sesión del ADR 0004.
- **Proxy same-origin completo**: conserva la cookie de la API en el navegador, pero añade
  proxy, CSRF y llamadas JavaScript; más superficie para el mismo resultado.
- **Cifrar el token con DataProtection**: no aporta si el token ya es opaco y la cookie es
  HttpOnly, y añade dependencia de un anillo de claves persistente para sobrevivir reinicios.
