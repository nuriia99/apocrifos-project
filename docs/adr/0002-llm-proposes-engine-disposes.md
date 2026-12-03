# ADR 0002 — El LLM propone, el motor dispone

- Estado: Aceptada
- Fecha: 2026-12-03

## Contexto

El Máster debe improvisar respuestas a acciones escritas en lenguaje natural sin romper el
canon, el estado de la partida ni las reglas. Un LLM puede alucinar, inventar objetos,
contradecir escenas o devolver JSON inválido.

El juego necesita que la autoridad sea determinista y que el modelo sea intercambiable.

## Decisión

- El LLM **nunca** muta el estado directamente.
- Devuelve una propuesta JSON con `narration`, `accepted`, `rejectionReason`,
  `stateChanges` y `citations`.
- El motor valida, en este orden:
  1. JSON válido y conforme al schema.
  2. `path` existente y escribible.
  3. `op` permitido para ese `path`.
  4. invariantes del dominio.
  5. máximo de 5 cambios por turno.
- Si la propuesta es inválida: un reintento y, después, degradación a "no es posible".
- Las reglas viven en `Domain`; `Application.Contracts` define `IGameMaster` e
  `Infrastructure.Impl` lo implementa.
- Se prefieren structured outputs del proveedor; temperatura 0.2-0.4 y máximo de 1.500
  tokens de salida por turno.
- `action_log` guarda input, propuesta, veredicto, latencia, tokens y coste.
- Los evals de F4 bloquean merges si la calidad baja.

## Consecuencias

- Hay que escribir validación y tests de invariantes, no solo prompts.
- El modelo se puede cambiar sin tocar las reglas.
- El sistema es evaluable, depurable y barato.
- Una acción imposible se rechaza con motivo, sin corromper la partida.

## Alternativas descartadas

- **Dejar que el LLM mutile el estado**: imposible de testear y de auditar.
- **Parsear texto libre**: frágil y no verificable.
- **Confiar solo en el prompt**: el prompt no es una garantía; las reglas deben ser código.
- **Reintentos infinitos**: coste y latencia sin límite; un reintento y degradación.
