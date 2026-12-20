# ADR 0007 — Ingesta del canon con embeddings locales y pgvector

- Estado: Aceptada
- Fecha: 2026-12-20

## Contexto

F3a necesita indexar `content/canon/*.md` para que F3b pueda buscar y F3c pase
fragmentos relevantes al Máster con citas. El canon no debe salir de la máquina, el coste
tiene que seguir siendo 0 € y el esquema debe vivir en el PostgreSQL/pgvector que ya usa
el proyecto. El stack de `AGENTS.md` fija `SmartComponents.LocalEmbeddings` y
`Microsoft.Extensions.VectorData`.

## Decisión

- **Chunking** por encabezados Markdown (`#`/`##`). Los párrafos se empaquetan hasta 800
  caracteres; un párrafo largo se parte por frases y, si hace falta, por palabras. Cada
  chunk recibe un `id` determinista `source#anchor`, donde `anchor` es el slug ASCII del
  encabezado (`Los tachones` → `los-tachones`), con sufijo `-2`, `-3`… si se repite. La
  cita es `canon:{id}`; el `heading` se guarda aparte y se antepone al texto que se embebe.
- **Embeddings locales** con `SmartComponents.LocalEmbeddings` 0.1.0-preview10148
  (bge-micro-v2 cuantizado, 384 dimensiones, ONNX en proceso). El modelo (~17 MB) se
  descarga en build y se copia a la salida; en runtime no hay red ni API.
- **Vector store** con `Microsoft.Extensions.VectorData.Abstractions` 10.11.1 y
  `CommunityToolkit.VectorData.PgVector` 1.0.2. La colección `canon_chunks` se crea con
  `EnsureCollectionExistsAsync`: clave `id`, datos `source`, `heading`, `citation`,
  `content` (con índice full-text) y `updated_at`, y vector `embedding` de 384
  dimensiones con índice HNSW y distancia coseno.
- **Ingesta** desde `Apocrifo.Tools.Cli ingest [ruta-canon]`, con la cadena de conexión en
  `ConnectionStrings__Default`. Hace upsert de los chunks actuales y borra los que ya no
  existen, de modo que reejecutarla deja la tabla igual.
- La tabla la gestiona el conector de VectorData, no una migración de EF Core.

## Versiones y riesgos

- El conector 1.0.2 es la última versión estable alineada con `Microsoft.Extensions.AI`
  10.x. La 1.0.3 exige la major 11.1.0; se pospone el salto de major.
- `SmartComponents.LocalEmbeddings` solo existe como preview
  (`0.1.0-preview10148`). El `AGENTS.md` del proyecto lo fija expresamente por ser local
  y gratuito; queda como riesgo asumido y candidato a sustitución si aparece una versión
  estable o la API cambia.
- El índice full-text que crea el conector usa la configuración `english` por defecto.
  F3b debe ajustarlo a `spanish` o crear su propio índice.
- El build necesita red para descargar el modelo desde HuggingFace; el caché del paquete
  queda en NuGet y la imagen publicada lo incluye.

## Alternativas descartadas

- **Embeddings por API**: coste por token y el canon sale de la máquina.
- **ONNX a mano con `Microsoft.ML.OnnxRuntime` y un tokenizer propio**: más control, pero
  tokenización, pooling y descarga del modelo son trabajo de F3a que no aporta al MVP.
- **`ElBruno.LocalEmbeddings` 1.6.9 (estable)**: cumple la regla global de no usar
  preview, pero no es el paquete que fija el stack del proyecto. Se puede cambiar más
  adelante sin tocar el dominio ni la API de ingesta.
- **SQL a mano con `Pgvector` y Npgsql**: menos piezas, pero acopla la ingesta y F3b a SQL
  y deja fuera `Microsoft.Extensions.VectorData`.
- **Chunks de tamaño fijo**: rompe secciones y citas; el anclaje por encabezado es más
  útil para el Máster y para los evals.
- **Migración EF Core para `canon_chunks`**: duplicaría el esquema que ya define el
  conector y obligaría a mantener ambos.
