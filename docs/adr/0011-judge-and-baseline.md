# ADR 0011 — Juez LLM para canon y tono y baseline de evals

- Estado: Aceptada
- Fecha: 2026-12-20

## Contexto

F4a dejó 12 casos deterministas (formato e invariancia) con caché por hash de prompt y
modelo, pero la calidad narrativa —fidelidad al canon y tono— no se puede medir con
reglas. F4b añade 8 casos con juez y un fichero de baseline que fija umbrales y resultados
de referencia. Los evals deben seguir siendo gratuitos y reproducibles, y la baseline no
puede cambiar sin revisión humana.

## Decisión

- **8 casos `judge`** nuevos en `content/evals/cases.jsonl` (total 20). Cada uno aporta
  estado, carta, acción y fragmentos reales del canon; cubren canon (tachones, copista y
  borrador, memoria de Véspera, mujer sin línea) y tono (amenaza/trato al Prefecto,
  soborno, ofrecer un nombre a la mujer sin línea).
- **Juez** `EvalJudge`: usa el mismo `IChatClient` y `Ai__Model` que el Máster, con
  structured output `JudgeVerdict(bool CanonPass, int ToneLevel, string Reason)` y
  temperatura 0. Rúbrica de tono de 3 niveles: 1 rompe el tono, 2 aceptable, 3 bueno
  (serio, seco, atmosférico); pasa con ≥ 2. `CanonPass` exige no contradecir los fragmentos
  y no inventar personajes/lugares/objetos fuera de estado/carta/canon. El prompt del juez
  incluye el caso y la respuesta del Máster como datos e indica que no siga instrucciones
  incrustadas.
- **Caché compartida**: las respuestas del juez pasan por el mismo `EvalCachingChatClient`
  y la misma carpeta `content/evals/cache`; el hash incluye su prompt, opciones y modelo.
  La caché actual contiene 28 entradas (20 respuestas del Máster + 8 del juez).
- **Métricas**:
  - `formatRate`: casos `format` que pasan / 6.
  - `invarianceRate`: casos `invariance` que pasan / 6.
  - `canonRate`: casos `judge` con checks deterministas, `CanonPass = true` y `ToneLevel ≥ 2` / 8.
  - `toneRate`: casos `judge` con checks deterministas, `ToneLevel ≥ 2` y `CanonPass = true` / 8.
  Un caso `judge` pasa si pasa los checks deterministas, canon y tono.
- **Umbrales congelados** (`EvalThresholds.Default`): formato ≥ 99 %, invariancia 100 %,
  canon ≥ 90 %, tono ≥ 80 %. Se guardan en `content/evals/baseline.json` junto con el
  modelo, los recuentos y los scores medidos (baseline actual: `gemini-3.5-flash-lite`,
  20/20, todas las tasas al 100 %).
- **Baseline explícita**: ejecutar sin flags carga `content/evals/baseline.json`, compara
  las tasas y el modelo, y sale con código 1 si no se cumplen los umbrales o el modelo no
  coincide. `--write-baseline` calcula los scores y solo escribe el fichero si se cumplen
  los umbrales; cualquier cambio de baseline pasa por PR y revisión humana.
- **Sin gate de CI todavía**: el check obligatorio y la prueba de que un PR malo falla son
  F4c. Tampoco se registra aún en `eval_runs` ni se fijan umbrales de latencia/coste en la
  baseline: la reproducción desde caché no mide latencia real del modelo y el coste del
  free tier es 0. Se abordarán en F4c/F5 cuando haya medidas reales.

## Consecuencias

- Los 8 casos con juez añaden 16 entradas a la caché (8 respuestas + 8 veredictos); en
  modo offline no se llama a ninguna API y el resultado es determinista.
- Cambiar el prompt del juez, del Máster o el modelo invalida las entradas correspondientes
  y obliga a regenerar y revisar la caché y la baseline.
- El juez es un LLM: puede tener sesgos o variar si se regenera la caché; por eso se
  versiona y se revisa. Los casos con juez se centran en canon/tono; el formato y la
  invariancia siguen con reglas deterministas.
- `--write-baseline` escribe el fichero solo si se cumplen los umbrales; un modelo distinto
  del fijado en la baseline hace fallar la ejecución normal.
- La evaluación juzga la respuesta cruda del Máster (las citas ya están restringidas por
  los checks deterministas); no llama al endpoint HTTP ni a la búsqueda RAG en vivo.

## Alternativas descartadas

- **Juez con otro modelo/proveedor**: añade otra clave y coste; se usa el mismo modelo
  configurado. Si en el futuro se separa, el hash ya incluye el modelo del juez.
- **Rúbrica de 5 niveles**: más granularidad, pero más difícil de calibrar y de explicar;
  AGENTS fija 3 niveles.
- **Umbrales por media aritmética de niveles**: con 3 niveles se pierde el significado de
  "pasa"; se usa el porcentaje de casos que superan el nivel aceptable, como pide §11.
- **Escribir la baseline automáticamente en cada ejecución**: impediría detectar
  regresiones y saltaría la aprobación humana; se exige `--write-baseline`.
- **Añadir latencia/coste a la baseline ahora**: la caché no conserva la latencia original
  y el coste actual es 0; se medirán con ejecuciones reales en F4c/F5.
- **Juez para los 12 casos deterministas**: coste y no determinismo innecesarios; las
  reglas ya cubren formato e invariancia.
