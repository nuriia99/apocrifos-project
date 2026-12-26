# ADR 0015 - Modelo de reserva gratuito ante un 429

- Estado: Aceptada
- Fecha: 2026-12-26

## Contexto

El Máster usa Google AI Studio en su free tier. Cuando el proveedor devuelve 429 por cuota
agotada, la partida no avanza y se pausa el Máster 60 s (`master_quota_exhausted`). El
proyecto ya contemplaba un proveedor de reserva gratuito distinto (por ejemplo Groq)
detrás del mismo `IChatClient`, pero no había forma de activarlo por configuración.

El coste objetivo sigue siendo 0 €/mes: la reserva debe ser otro modelo gratuito, nunca un
proveedor de pago. La reserva es opcional: sin ella, el comportamiento actual no cambia.

## Decisión

- **Reserva opcional por configuración** en `Ai:Fallback`:
  `Endpoint`, `Model`, `ApiKey`, `InputCostPerMillionTokens` y
  `OutputCostPerMillionTokens`. Las tres primeras son obligatorias si se define cualquier
  campo de la sección; los costes por defecto son 0.
- **Solo se usa ante un 429 del proveedor principal.** Si el principal falla por red,
  timeout, error 5xx o JSON inválido, se devuelve el error correspondiente sin probar la
  reserva. La reserva recibe el mismo prompt y `ChatOptions` (structured outputs,
  temperatura y límite de tokens); no se relaja la validación del motor.
- **Pausa independiente de 60 s por proveedor.** Un 429 del principal activa su pausa y
  se reintenta la misma petición con la reserva. Mientras el principal está en pausa, las
  peticiones van directamente a la reserva; cuando expira la pausa se vuelve a probar el
  principal. Si la reserva también devuelve 429, se activa su pausa y se devuelve
  `master_quota_exhausted`.
- **Trazabilidad real**: `MasterCall.Model` y el coste usan el proveedor que respondió;
  `action_log` guarda ese modelo y su coste. Los logs de OpenTelemetry de cada cliente
  mantienen el nombre del modelo realmente usado.
- La reserva se inyecta en `ChatClientGameMaster` mediante `GameMasterClients`; el
  Máster sigue dependiendo solo de `IChatClient` y `IGameMaster`.

## Consecuencias

- Con la reserva configurada, un 429 del proveedor principal deja de bloquear la partida.
- Si no se configura, el comportamiento y los tests existentes no cambian.
- El coste sigue siendo 0 €/mes mientras ambos proveedores sean free tier; el coste
  configurado de cada ruta se registra por separado.
- Las evals y la CLI siguen construyendo el Máster con un único cliente; no se ven
  afectadas ni necesitan cambios en la baseline.
- Para activarla en dev/prod hay que añadir los secretos/variables de la reserva
  (`Ai__Fallback__Endpoint`, `Ai__Fallback__Model`, `Ai__Fallback__ApiKey`) además de los
  del principal.

## Alternativas descartadas

- **Fallback de pago automático**: rompe el objetivo de 0 €/mes y la decisión de no usar
  fallback de pago.
- **Reintentar con el mismo proveedor**: un 429 de cuota diaria no se arregla insistiendo;
  solo añade latencia.
- **Enrutado por calidad o coste por tarea**: no hay varias tareas de modelo en el MVP y
  complicaría las evals; se pospone si algún día hay más de un modelo de reserva.
- **Fallback ante cualquier error**: podría ocultar fallos de configuración o de red del
  proveedor principal; solo el 429 justifica cambiar de proveedor.
