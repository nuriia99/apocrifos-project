# ADR 0016 - Caché en memoria de búsquedas exitosas del canon

- Estado: Aceptada
- Fecha: 2026-12-26

## Contexto

Cada acción libre del jugador llama a `SearchCanonHandler`: embebe la consulta con el
modelo local de embeddings, ejecuta la búsqueda híbrida (vectorial + full-text) en
Postgres y aplica el reranking. El canon solo cambia al ejecutar manualmente `ingest`, así
que repetir exactamente la misma consulta y el mismo límite de resultados no debería
pagar de nuevo el coste de embedding y consulta.

El juego tiene un jugador y la API puede escalar a cero; no hay tráfico suficiente para
justificar infraestructura de caché compartida.

## Decisión

- **Caché en proceso con `IMemoryCache`** en `Apocrifo.Application.Impl`, separada de la
  búsqueda en dos servicios:
  - `CanonSearchCache`: concentra la configuración de la caché, la clave por `query` y
    `maxResults`, el límite y la expiración.
  - `CachedCanonSearcher` (implementación de `ICanonSearcher`): decora a
    `SearchCanonHandler`, que queda como búsqueda pura sin conocer la caché.
- Clave por `query` y `maxResults` (el reranking depende del límite); solo se guardan
  búsquedas **exitosas**, nunca fallos ni embeddings inválidos.
- Valores por defecto de caché en `CanonSearchCacheOptions` (`CanonSearchCache:SizeLimit`
  = 256, `CanonSearchCache:Duration` = 5 min, `Size = 1` por entrada) y de búsqueda en
  `CanonSearchOptions` (`CanonSearch:DefaultMaxResults` = 5, `CanonSearch:CandidateCount`
  = 20), configurables por `IOptions<T>`.
- El registro de `IMemoryCache`, `CanonSearchCache`, `SearchCanonHandler` y
  `CachedCanonSearcher` como `ICanonSearcher` vive en `AddApplication()`; API y CLI
  resuelven el puerto sin duplicar wiring.
- Ingesta y búsqueda no comparten proceso: si se reingiere el canon, la caché puede
  servir resultados anteriores como máximo durante 5 minutos.

## Consecuencias

- Las consultas repetidas evitan embedding local y consulta a Postgres; la latencia
  percibida baja y el free tier se cuida.
- La memoria está acotada por el límite de entradas y los resultados son inmutables
  (`IReadOnlyList` de registros).
- Los fallos transitorios de BD no quedan cacheados y se reintentan en la siguiente
  llamada.
- El canon recién ingerido puede tardar hasta 5 minutos en reflejarse en búsquedas ya
  cacheadas; aceptable para un único jugador y se resuelve esperando o reiniciando la API.
- Se añade la dependencia `Microsoft.Extensions.Caching.Memory` a `Application.Impl`.

## Alternativas descartadas

- **`ConcurrentDictionary` sin expiración**: crece sin límite y no invalida entradas.
- **Redis o caché distribuida**: añade infraestructura, coste y configuración para un
  único jugador.
- **HTTP output cache**: las respuestas dependen de sesión y estado; no aplica.
- **Cachear sesiones o respuestas del Máster**: mayor riesgo de inconsistencia y de
  servir narrativa potencialmente desactualizada; las evals ya tienen su propia caché.
