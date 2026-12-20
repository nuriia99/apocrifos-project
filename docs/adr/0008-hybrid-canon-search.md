# ADR 0008 — Búsqueda híbrida del canon con reranking simple

- Estado: Aceptada
- Fecha: 2026-12-20

## Contexto

F3b necesita recuperar los fragmentos del canon más relevantes para una consulta antes de
que F3c se los pase al Máster. Solo con similitud vectorial se pierden coincidencias
exactas de nombres o términos; solo con búsqueda léxica se pierden paráfrasis. El canon
está en español y el modelo de embeddings (EmbeddingGemma, ADR 0007) espera formatos
distintos para documentos y consultas.

## Decisión

- **Embedding de consulta** con `EmbeddingGemmaPrompts.CreateSearchQuery`; los documentos
  ya se embebieron con `CreateDocument` (ADR 0007).
- **Dos listas de candidatos** (20 cada una) desde Postgres:
  - Vectorial: top 20 por distancia coseno (`embedding <=> query`), con similitud
    `1 - distancia`.
  - Léxica: top 20 con full-text de Postgres en configuración `spanish`. La consulta se
    convierte con `plainto_tsquery` y se cambian los `&` por `|` para recuperar cualquier
    término (el ranking pondera cuántos coinciden); la puntuación es `ts_rank_cd`.
  - El índice GIN `ix_canon_chunks_content_spanish` sobre
    `to_tsvector('spanish', content)` se crea (y se elimina el índice inglés del conector)
    al ejecutar `ingest`. La búsqueda no usa el full-text del conector de VectorData.
- **Fusión** por Reciprocal Rank Fusion: para cada fragmento,
  `RRF = Σ 1 / (60 + posición)` en las listas donde aparezca. Un fragmento en ambas listas
  queda por delante de uno que solo esté en una.
- **Reranking simple** y determinista encima de RRF:
  `Score = RRF + 0.005 * solapeTérminos + 0.003 * solapeEncabezado`.
  Los términos de la consulta se normalizan (sin acentos, minúsculas, longitud ≥ 3) y se
  ignoran palabras vacías frecuentes en español.
- **Caso de uso** `SearchCanonHandler` (en `Application.Impl`) devuelve como máximo 5
  resultados por defecto (`CanonSearchHit` con cita, puntuación final, vectorial y léxica).
  Los puertos son `ICanonEmbedder.EmbedQueryAsync` e `ICanonChunkSearchStore`; la
  implementación SQL vive en `Infrastructure.Impl` (`PgVectorCanonChunkSearchStore`).
- **CLI**: `Apocrifo.Tools.Cli search <consulta>` muestra los resultados con su cita y
  puntuaciones para depurar antes de F3c.

## Consecuencias

- La búsqueda entiende tanto paráfrasis (vector) como nombres y términos exactos (léxico).
- El índice full-text ya está en español; no queda deuda del índice inglés de ADR 0007.
- El ranking es heurístico y fácil de testear; se calibrará con los evals de F4.
- Los pesos (`0.005`, `0.003`, `k=60`, 20 candidatos) son constantes; si los evals piden
  cambios, se ajustan sin tocar el esquema.
- Las consultas SQL no tienen test automático (AGENTS prohíbe integración); se han
  verificado contra Postgres local. El ranking y el caso de uso sí tienen tests unitarios.

## Alternativas descartadas

- **Solo búsqueda vectorial**: pierde coincidencias exactas de nombres y términos raros.
- **Solo búsqueda léxica**: pierde paráfrasis y preguntas en lenguaje natural.
- **`HybridSearchAsync` del conector VectorData**: fusiona por su cuenta, pero el índice
  full-text lo crea en inglés por defecto y da menos control sobre la consulta en español
  y sobre las puntuaciones que queremos inspeccionar.
- **Suma ponderada de similitud y `ts_rank`**: exige normalizar escalas muy distintas y es
  más frágil que RRF; se descartó para F3b.
- **Reranker con modelo cruzado o LLM**: mejor calidad potencial, pero coste/latencia y
  otra dependencia; F4 decidirá si el reranking simple se queda o se sustituye.
- **Websearch `&` estricto**: recupera poco en consultas naturales; el OR entre términos
  da más cobertura y el ranking por `ts_rank_cd` ordena por coincidencias.
