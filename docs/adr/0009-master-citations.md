# ADR 0009 — Fragmentos del canon en el Máster y filtrado de citas

- Estado: Aceptada
- Fecha: 2026-12-20

## Contexto

F3c cierra el RAG: el Máster debe responder usando la lore y devolver `citations` que
apunten a fragmentos reales del canon. Hasta ahora el puerto `IGameMaster` recibía estado,
carta y acción, pero no los fragmentos de F3b; además, `citations` era un campo libre que
el modelo podía rellenar con identificadores inventados. El juego debe seguir funcionando
si la búsqueda no está disponible (por ejemplo, sin base de datos en local).

## Decisión

- **Búsqueda antes del Máster**: `PlayFreeActionHandler` pide a `ICanonSearcher` (puerto en
  `Application.Contracts`; implementación `SearchCanonHandler`) los 5 fragmentos más
  relevantes para la acción libre. `MasterRequest` incorpora `CanonExcerpts`
  (`citation`, `heading`, `content`).
- **Búsqueda opcional**: si la búsqueda devuelve error o lanza una excepción, se registra
  un warning y la acción sigue sin fragmentos. Sin cadena de conexión, la WebApi inyecta
  `EmptyCanonSearcher` (devuelve lista vacía) y no necesita el modelo de embeddings.
- **Prompt**: el prompt de usuario incluye un array `canon` con los fragmentos; el sistema
  indica que es la única fuente para hechos del mundo, que las `citations` deben ser los
  `citation` exactos usados y que si no hay fragmentos o no cubren un dato no se invente.
- **Validación de citas**: tras cada respuesta del Máster se filtran las `citations` a las
  citas exactas de los fragmentos entregados, eliminando duplicados e inventadas. El
  `proposal` crudo del modelo se sigue guardando en `action_log` para depurar/evals. No se
  gasta un reintento extra por una cita inválida.
- **Exposición**: `FreeActionResponse` añade `Citations` (DTO HTTP); la WebApp muestra una
  línea «Fuentes: ...» en el diario cuando hay citas. El `action_log` no cambia.
- **Composición**: con cadena de conexión, `AddInfrastructure` registra `AddCanonSearch` y
  la WebApi registra `SearchCanonHandler`/`ICanonSearcher`; sin base de datos se inyecta
  `EmptyCanonSearcher`. Los handlers de ingest/search del CLI se registran en el CLI, no en
  `AddApplication`, para que un WebApi sin canon no falle al validar el contenedor.

## Consecuencias

- El Máster responde con fragmentos reales y las citas que llegan al jugador son siempre
  verificables contra el canon; las inventadas se eliminan.
- Si se cae Postgres o falta el canon, el juego degrada a «sin RAG» en vez de romperse.
- La primera acción libre con base de datos configurada carga EmbeddingGemma en el proceso
  de la API (~171 MB de modelo, ya en caché si se ejecutó `ingest`). En el contenedor de
  Azure habrá que decidir cómo llevarlo (el despliegue dev actual no tiene Neon, así que
  usa `EmptyCanonSearcher`).
- El filtrado de citas no garantiza que la narración no alucine; los evals de F4 medirán
  canon y tono. Un canon malicioso o un texto libre podrían intentar inyección de prompt;
  el prompt delimita los fragmentos y la salida se valida contra el esquema.
- Los pesos de la búsqueda (ADR 0008) influyen en qué fragmentos llegan; se calibrarán con
  evals.

## Alternativas descartadas

- **RAG obligatorio**: hace fallar la acción libre si la búsqueda o el modelo fallan;
  peor experiencia para un juego offline.
- **Reintentar cuando llega una cita inventada**: coste y latencia extra; el filtrado deja
  una respuesta válida y el log conserva la propuesta original para análisis.
- **Exponer las citas del modelo sin filtrar**: permitiría citas inventadas en la UI.
- **Meter los fragmentos en el prompt de sistema**: el prompt de usuario ya viaja como
  JSON junto al estado y la acción; mantenerlos ahí separa las reglas estables del
  contenido variable.
- **Tool calling / function calling para buscar**: más piezas y latencia; la búsqueda
  determinista en servidor es suficiente para F3c.
