# ADR 0006 — action_log por turno, con telemetría del Máster

- Estado: Aceptada
- Fecha: 2026-12-12

## Contexto

El Máster puede rechazar una acción, proponer cambios inválidos, agotar el reintento o
degradarse. Para depurar y, sobre todo, para construir los evals de F4, hace falta saber
qué pidió el jugador, qué propuso el modelo, qué decidió el motor y cuánto costó cada
llamada. Sin ese registro no se puede distinguir una alucinación de una regla del dominio.

La llamada al modelo puede fallar después de consumir tokens, devolver JSON inválido o
necesitar un reintento. Guardar solo los turnos aceptados dejaría fuera justo los casos
que interesa evaluar.

## Decisión

- Se escribe **una fila por turno de acción libre** en `action_log`, en cuanto se han
  cargado la sesión y la carta.
- La fila guarda `session_id`, `turn`, `card_id`, `player_action`, `model` y `proposal`.
  `proposal` es el **texto crudo** del modelo, no `jsonb`: si el modelo devuelve JSON
  inválido, hay que poder verlo.
- El veredicto es un enum: `Applied`, `Rejected`, `Degraded` o `Failed`. Se acompañan
  `verdict_reason`, `error_code`, `attempt_count` y `retry_reason` para explicar el
  resultado.
- La telemetría (`latency_ms`, `input_tokens`, `output_tokens`, `cost_usd`) se acumula
  sobre todos los intentos del turno. El coste se calcula en `ChatClientGameMaster` con
  `Ai:InputCostPerMillionTokens` y `Ai:OutputCostPerMillionTokens`; por defecto 0.
- La persistencia del log es **best-effort**: si falla, se registra un warning y la acción
  del jugador sigue su curso. Perder una fila de auditoría no debe romper la partida.
- No hay endpoint de lectura ni retención todavía. Los evals de F4 leerán la tabla.

## Consecuencias

- Cada acción libre añade una fila; el crecimiento es pequeño y controlable.
- Los errores del modelo y los reintentos quedan registrados con sus tokens y latencia.
- El coste solo es tan exacto como la configuración de precios; en el free tier es 0.
- La escritura best-effort puede dejar huecos si la base de datos falla. Se ven en los
  logs estructurados y se pueden añadir alertas más adelante.
- `player_action` es texto libre: no debe contener datos personales. El juego es de un
  solo jugador y no hay cuentas.

## Alternativas descartadas

- **Guardar solo los turnos aceptados**: se pierden rechazos, degradaciones y reintentos,
  que son los casos que los evals necesitan.
- **`proposal` como `jsonb`**: rechaza el JSON inválido, justo el que hay que diagnosticar.
- **Una fila por intento**: permite más detalle, pero complica las consultas y duplica
  columnas. `attempt_count` + `retry_reason` bastan para F2c.
- **Hacer fallar la acción si el log no se escribe**: convierte la observabilidad en un
  punto único de fallo para el jugador.
- **Logs solo en OpenTelemetry**: sirven para trazas, pero no para consultas de evals ni
  para reconstruir una partida.
