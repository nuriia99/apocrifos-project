# ADR 0014 - Modelo de embeddings incluido en la imagen de la API

- Estado: Aceptada
- Fecha: 2026-12-21

## Contexto

La API usa EmbeddingGemma 2 en proceso para embeber las consultas del canon. El modelo pesa
unos 171 MB (`tokenizer.model` + `model_q4.onnx` + `model_q4.onnx_data`). Por defecto
`ElBruno.LocalEmbeddings` lo descarga en la carpeta de aplicación local del usuario la
primera vez que se crea el generador.

En Azure Container Apps la API escala a cero y el sistema de archivos del contenedor es
efímero. Sin el modelo en la imagen, cada arranque en frío tendría que descargar 171 MB
desde Hugging Face antes de poder buscar en el canon, con riesgo de timeout o de depender
de la red.

## Decisión

- **Incluir el modelo en la imagen de la API** en `/app/models/embeddinggemma-2`. El
  Dockerfile lo descarga durante el build con el nuevo subcomando
  `Apocrifo.Tools.Cli download-model /app/models`, usando el downloader fijado por
  revisión y verificado por SHA-256 del paquete `ElBruno.LocalEmbeddings.EmbeddingGemma`.
- **Configuración por entorno**: `EmbeddingGemmaCanonEmbedder` acepta
  `Embeddings:ModelPath` y `Embeddings:CacheDirectory`. Si hay `ModelPath`, pone
  `EnsureModelDownloaded = false` y carga directamente los archivos locales. El Dockerfile
  fija `Embeddings__ModelPath=/app/models/embeddinggemma-2`; la CLI lee
  `Embeddings__ModelPath` y `Embeddings__CacheDirectory` de variables de entorno.
- **Descarga explícita para desarrollo**: `Apocrifo.Tools.Cli download-model` permite
  precargar el modelo en local; sin ruta usa la caché por defecto de ElBruno.
- **Build de Docker**: `.dockerignore` deja de ignorar `tools/` para que el build stage
  pueda compilar la CLI y descargar el modelo. La capa de descarga queda cacheada en builds
  locales; en CI se descarga una vez por ejecución.

## Consecuencias

- La imagen de la API crece ~171 MB, pero GHCR es gratuito para paquetes públicos y el
  arranque en frío no depende de Hugging Face.
- Los builds de Docker necesitan red para descargar el modelo; si Hugging Face falla, el
  build falla de forma visible en vez de degradar el arranque en producción.
- El modelo se puede sustituir sin cambiar código apuntando `Embeddings__ModelPath` a otra
  carpeta con los mismos archivos.
- Los tests unitarios no cargan el modelo: comprueban las opciones del generador y los
  caminos de error; la carga real se verificó ejecutando `download-model` y `search` con
  `Embeddings__ModelPath` en local.

## Alternativas descartadas

- **Descargar el modelo al arrancar el contenedor**: cada scale-to-zero pagaría 171 MB de
  descarga y podría superar el timeout de arranque de Container Apps.
- **Guardar el modelo en un volumen de Azure Files**: añade recurso, coste y configuración
  para un único archivo estático; la imagen ya es inmutable y versionada.
- **Publicar el modelo como release aparte y descargarlo en runtime**: misma dependencia de
  red que la descarga al arrancar, con un paso operativo más.
- **Usar un proveedor de embeddings por API**: rompe la premisa de que el canon no sale de
  la máquina y añade coste/credenciales.
