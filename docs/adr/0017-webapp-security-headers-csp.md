# ADR 0017 - Cabeceras de seguridad y CSP con nonce en la WebApp

- Estado: Aceptada
- Fecha: 2026-12-27

## Contexto

La API aplica cabeceras de seguridad y CSP estricta desde F0, pero la WebApp Blazor solo
tenía las cabeceras por defecto del framework (`frame-ancestors 'self'`,
`X-Frame-Options: SAMEORIGIN`) y ningún CSP sobre scripts, estilos, fuentes o conexiones.

La WebApp sirve él mismo el HTML y usa Blazor Server: necesita WebSocket hacia el mismo
origen y un `<script type="importmap">` inline generado por el componente `ImportMap` para
resolver los assets con hash. Un CSP con `script-src 'self'` a secas bloquearía ese
importmap; usar `'unsafe-inline'` permitiría cualquier script inline.

## Decisión

- Middleware propio `UseApocrifoSecurityHeaders` en `Presentation.WebApp/Extensions/`,
  con la política en `Security/WebAppSecurityHeaders`.
- Cabeceras: `X-Content-Type-Options`, `Referrer-Policy`, `X-Frame-Options: DENY`,
  `Permissions-Policy`, `Cross-Origin-Opener-Policy`, `Cross-Origin-Resource-Policy`,
  `X-Permitted-Cross-Domain-Policies`, HSTS y CSP.
- CSP: `default-src 'self'`; `script-src 'self' 'nonce-<nonce>'`; `connect-src 'self'`
  (cubre el WebSocket same-origin de Blazor); `style-src`, `font-src` e `img-src` solo
  locales; `frame-ancestors 'none'`; `base-uri` y `form-action` self; `object-src 'none'`.
- Un nonce aleatorio de 16 bytes por petición se guarda en `HttpContext.Items`; el
  middleware lo añade al CSP en `OnStarting` y `App.razor` lo pasa a `ImportMap` mediante
  `nonce`, que se renderiza en el `<script type="importmap">` del prerender.
- Se añade `AddHttpContextAccessor()` para leer el nonce en `App.razor`; los scripts
  externos (`blazor.web.js`, `ReconnectModal.razor.js`) se sirven por `'self'`.

## Consecuencias

- La WebApp queda con una CSP estricta sin `'unsafe-inline'` ni `'unsafe-eval'`.
- Cada respuesta HTML lleva un nonce distinto; el resto de recursos estáticos también
  reciben las cabeceras (incluido `X-Frame-Options: DENY`).
- Cualquier script inline nuevo (por ejemplo un interop futuro) requerirá nonce o pasar a
  archivo externo; los scripts externos nuevos siguen permitidos por `'self'`.
- Verificado en navegador: CSS, fuentes, importmap con nonce, `blazor.web.js` y WebSocket
  `ws://.../_blazor` cargan sin violaciones de CSP.

## Alternativas descartadas

- **`script-src 'self' 'unsafe-inline'`**: habilitaría scripts inline arbitrarios ante un
  XSS; se descarta.
- **Hash del importmap**: cambia con los fingerprints de cada build y obligaría a
  recalcular el CSP en cada despliegue; el nonce es más simple y estable.
- **Reutilizar `SecurityHeaders` de la API**: la WebApp no debe depender de `WebApi` y su
  CSP necesita WebSocket y el nonce del importmap.
- **Solo `X-Frame-Options` y `Referrer-Policy`**: insuficiente frente a XSS y carga de
  recursos externos.
