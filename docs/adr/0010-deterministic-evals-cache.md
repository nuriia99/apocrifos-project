# ADR 0010 — Evals deterministas y caché de respuestas por hash de prompt/modelo

- Estado: Aceptada
- Fecha: 2026-12-20

## Contexto

F4a necesita una primera red de seguridad para el Máster: 12 casos deterministas que
comprueben formato e invariancia sin depender de un juez LLM (eso llega en F4b) y sin
gastar peticiones del free tier en cada ejecución. Las respuestas del modelo no son
idénticas entre ejecuciones, así que para que el runner sea reproducible en local y, más
adelante, en CI (F4c), hay que fijar las respuestas de referencia de alguna forma.

## Decisión

- **12 casos JSONL** en `content/evals/cases.jsonl`: 6 de formato y 6 de invariancia. Cada
  caso define `state`, `cardId`, `action`, fragmentos de canon opcionales y, para los de
  invariancia, `expect.accepted = false`. Las acciones imposibles elegidas son claras:
  comerse la luna, sobornar a un guardia ausente, abrir el Archivo Mayor sin la llave,
  volar, forzar a recordar lo borrado o saltar de escena.
- **Runner** `Apocrifo.Tools.Evals`: construye la petición con el mismo
  `ChatClientGameMaster` de producción y llama al Máster; imprime PASS/FAIL por caso y un
  resumen; sale con código 1 si algo falla.
- **Caché** en `content/evals/cache/<sha256>.json`, con la respuesta cruda del modelo, su
  `ModelId` y los tokens de entrada/salida. La clave es el SHA-256 de un JSON canónico con
  el modelo, temperatura, `MaxOutputTokens` y los mensajes (rol + texto) — es decir,
  prompt + modelo + opciones. Si el prompt cambia, cambia el hash y la caché no se reutiliza.
  Los ficheros se versionan en git; no contienen secretos (solo la salida del modelo).
- **Modo offline**: si hay caché, el runner no necesita red ni API key; solo `Ai__Model`
  para construir la petición y su hash. Si falta la caché y no hay `Ai__Endpoint` +
  `Ai__ApiKey`, falla con un error claro. Con esas variables definidas (o `--refresh`) llama
  al modelo real, escribe la caché y puede espaciarse con `--delay-ms` para respetar el
  free tier.
- **Comprobaciones deterministas** (`EvalChecks`): respuesta parseada como `MasterResponse`;
  narración no vacía y ≤ 600 caracteres; `rejectionReason` no vacío si no se acepta; como
  máximo 5 cambios; una acción rechazada no propone cambios; los cambios de una acción
  aceptada pasan `GameEngine.ApplyMasterChanges`; las citas no tienen duplicados y
  pertenecen a los fragmentos entregados; y se cumple `expect.accepted` cuando existe.
- **Iteración de prompt**: los casos de formato detectaron que el modelo devolvía a veces
  `path: "sceneId"` (el campo del JSON de estado) en vez de `scene`; se ajustó la regla del
  prompt para nombrar ambos y se regeneró la caché. El PR incluye ese ajuste.
- **Sin juez, baseline ni gate todavía**: F4b añade los 8 casos con juez (canon y tono) y
  `eval_runs`/baseline; F4c los convierte en check obligatorio de CI.

## Consecuencias

- Los evals se ejecutan sin coste y sin red en modo caché; la misma entrada da el mismo
  resultado (los checks son deterministas).
- Cambiar el prompt o el modelo invalida la caché: es intencionado, pero obliga a
  regenerarla y revisar el diff antes de F4c (en CI una caché ausente hará fallar el gate).
- El runner evalúa el Máster directamente (mismo prompt y cliente que producción), no el
  flujo HTTP ni la búsqueda/inyección de canon; las comprobaciones de citas permitidas
  reflejan lo que el prompt debe cumplir. El filtrado de citas del handler ya tiene sus
  propios tests.
- Las respuestas cacheadas son texto generado por el modelo; hay que revisar que no se
  cuele nada sensible (las entradas son datos de juego del repo, sin datos personales).

## Alternativas descartadas

- **Llamar al modelo en cada ejecución**: gasta cuota del free tier, es lento y no es
  determinista; F4c no podría correr sin clave.
- **Mocks escritos a mano**: no prueban el modelo real ni detectan deriva del prompt.
- **Un juez LLM para todo**: caro, lento y no determinista; los 12 casos de formato e
  invariancia se validan mejor con reglas (F4b reserva el juez para canon y tono).
- **Snapshot completo de la respuesta**: rompería al cambiar cualquier frase de narración;
  las comprobaciones actuales verifican invariantes, no texto exacto.
- **Caché por hash del JSON de la petición completa**: el objeto `ChatOptions` incluye
  objetos no serializables de forma estable; normalizar modelo/opciones/mensajes es más
  robusto.
