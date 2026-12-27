# Backlog

Ideas fuera del MVP. No se abren antes de F5.

## F5 — candidatos de pulido (sin compromiso)

- Sonido opcional para girar cartas / lacre, con control de silencio.
- Validación de opciones al arranque (`CanonSearchOptions`, `CanonSearchCacheOptions`).
- Logs/métricas de hits y misses en la caché de búsquedas del canon.
- Estilo del tema del Archivo y jerarquía de encabezados en `Error`/`NotFound`.
- Revisar el rate limiting WebApp → API y la IP de partición.
- Revisar con `EXPLAIN` la consulta léxica y el `replace(plainto_tsquery(...))` si el canon crece.
