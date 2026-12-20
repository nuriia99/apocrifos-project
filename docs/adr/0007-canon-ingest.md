# ADR 0007 — Ingesta del canon con embeddings locales y pgvector

- Estado: Aceptada
- Fecha: 2026-12-20

## Contexto

F3a necesita indexar `content/canon/*.md` para que F3b pueda buscar y F3c pase
fragmentos relevantes al Máster con citas. El canon no debe salir de la máquina, el coste
tiene que seguir siendo 0 €, el esquema debe vivir en el PostgreSQL/pgvector del proyecto
y las respuestas del juego tienen que funcionar bien en español.

## Decisión

- **Chunking** por encabezados Markdown (`#`/`##`). Los párrafos se empaquetan hasta 800
  caracteres; un párrafo largo se parte por frases y, si hace falta, por palabras. Cada
  chunk recibe un `id` determinista `source#anchor`, donde `anchor` es el slug ASCII del
  encabezado (`Los tachones` → `los-tachones`), con sufijo `-2`, `-3`… si se repite. La
  cita es `canon:{id}`; el `heading` se guarda aparte.
- **Embeddings locales multilingües** con `ElBruno.LocalEmbeddings` 1.6.8 +
  `ElBruno.LocalEmbeddings.EmbeddingGemma` 1.6.8 (MIT). Modelo Google EmbeddingGemma 2,
  cuantizado Q4 en ONNX, 768 dimensiones, en proceso. Los documentos se embeben con
  `EmbeddingGemmaPrompts.CreateDocument(texto, title: encabezado)`. F3b debe usar
  `EmbeddingGemmaPrompts.CreateSearchQuery` para las consultas: el modelo espera ese
  formato asimétrico.
- **Modelo**: tres ficheros (`onnx/model_q4.onnx`, `onnx/model_q4.onnx_data` y
  `tokenizer.model`, ~171 MB en total) verificados por SHA-256. El paquete los descarga en
  el primer uso a su caché local (`%LOCALAPPDATA%\ElBruno\LocalEmbeddings` en Windows);
  `EmbeddingGemmaOptions` permite fijar `ModelPath`, `CacheDirectory` o
  `EnsureModelDownloaded = false` para uso offline. Para F3c habrá que decidir cómo
  llevarlos a la imagen.
- **Vector store** con `Microsoft.Extensions.VectorData.Abstractions` 10.11.1 y
  `CommunityToolkit.VectorData.PgVector` 1.0.2. La colección `canon_chunks` se crea con
  `EnsureCollectionExistsAsync`: clave `id`, datos `source`, `heading`, `citation`,
  `content` (sin índice full-text del conector; F3b crea el índice español, ADR 0008) y
  `updated_at`, y vector `embedding` de 768 dimensiones con índice HNSW y distancia
  coseno.
- **Ingesta** desde `Apocrifo.Tools.Cli ingest [ruta-canon]`, con la cadena de conexión en
  `ConnectionStrings__Default`. Hace upsert de los chunks actuales y borra los que ya no
  existen, de modo que reejecutarla deja la tabla igual.
- La tabla la gestiona el conector de VectorData, no una migración de EF Core.

## Versiones y riesgos

- `ElBruno.LocalEmbeddings` 1.6.8 es la última versión alineada con
  `Microsoft.Extensions.AI` 10.x. La 1.6.9 exige la major 11.1.0; se pospone el salto de
  major. `CommunityToolkit.VectorData.PgVector` 1.0.2 es la última alineada con
  `Microsoft.Extensions.AI` 10.x; la 1.0.3 también exige la 11.
- El modelo pesa ~171 MB, mucho más que un modelo orientado a inglés (~17 MB), y la
  primera ingesta necesita red para descargarlo. Se elige así porque el canon está en
  español y la búsqueda semántica debe entenderlo; sigue sin coste y sin salir de la
  máquina en inferencia.
- La licencia del modelo es la de Google EmbeddingGemma 2 (Apache 2.0 con términos Gemma
  4); hay que revisarla antes de distribuir la imagen. El paquete es MIT.
- El índice full-text que creaba el conector usaba `english` por defecto; F3b lo
  sustituye por el índice `spanish` en `ingest` (ADR 0008).
- El build ya no descarga el modelo (solo lo hace el primer `ingest`); la imagen WebApi
  no lo incluye hasta que F3c lo necesite.

## Alternativas descartadas

- **`SmartComponents.LocalEmbeddings` 0.1.0-preview10148**: era la elección inicial del
  stack; se descartó por ser preview, no actualizarse desde 2024 y usar un modelo
  orientado a inglés (bge-micro-v2, 384 dims).
- **`ElBruno.LocalEmbeddings` 1.6.9**: estable, pero arrastra `Microsoft.Extensions.AI`
  11; se fija 1.6.8 para no actualizar toda la pila de IA en F3a.
- **`SentenceTransformers.MiniLM`**: estable y con modelo incluido, pero su modelo por
  defecto es inglés y no usa `Microsoft.Extensions.AI`; la variante multilingüe cambia a
  640 dims y descarga modelo.
- **Starling `multilingual-e5-small`**: multilingüe y 384 dims, pero el paquete va por
  0.5, Windows está marcado como experimental y el modelo pesa ~487 MB.
- **`Qavren.Edge.Embeddings.Onnx`**: integración con .NET AI 10.11, pero proyecto joven
  y con provisión de modelo manual.
- **Embeddings por API**: coste por token y el canon sale de la máquina.
- **ONNX y tokenizador a mano**: `Microsoft.ML.OnnxRuntime` + `Microsoft.ML.Tokenizers`
  es viable, pero añade tokenización, pooling y gestión del modelo que ElBruno ya resuelve.
- **SQL a mano con `Pgvector` y Npgsql**: menos piezas, pero acopla la ingesta y F3b a SQL
  y deja fuera `Microsoft.Extensions.VectorData`.
- **Chunks de tamaño fijo**: rompe secciones y citas; el anclaje por encabezado es más
  útil para el Máster y para los evals.
- **Migración EF Core para `canon_chunks`**: duplicaría el esquema que ya define el
  conector y obligaría a mantener ambos.
