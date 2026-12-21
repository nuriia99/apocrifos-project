# ADR 0012 - Gate de evals en CI

- Estado: Aceptada
- Fecha: 2026-12-21

## Contexto

F4a y F4b dejaron un runner con 20 casos, caché por hash de prompt/modelo y una baseline
con umbrales congelados. Hasta ahora el runner solo se ejecutaba a mano: una regresión de
calidad en el prompt, el juez, las cartas o la caché podía mergearse sin que nada la
detuviera. El repo ya tiene `main` protegida con el check obligatorio `ci` desde F0.

El gate tiene que cumplir tres condiciones:

- Ejecutarse en cada PR sin gastar cuota del free tier ni necesitar secretos.
- Ser determinista y fallar si falta una entrada de caché o si un umbral baja.
- Bloquear el merge de verdad, no quedarse en un aviso.

## Decisión

- **Un paso más dentro del job `ci`** en `.github/workflows/ci.yml`, después de `Test` y
  antes de `Format`: ejecuta `Apocrifo.Tools.Evals` en configuración `Release`, con
  `--no-build --no-restore` y `--model gemini-3.5-flash-lite`. El modelo se contrasta en
  un test con el de `content/evals/baseline.json`.
- **Modo caché obligatorio**: el workflow no define `Ai__Endpoint` ni `Ai__ApiKey` y no usa
  `--refresh`. Si falta una respuesta cacheada, el runner falla con un error claro y el job
  `ci` termina en rojo. Si un umbral no se cumple o el modelo no coincide con la baseline,
  el runner sale con código 1 y el paso falla.
- **Mismo required check**: no se crea un check nuevo ni se toca la protección de rama.
  `ci` ya es el check obligatorio de `main`; al incluir los evals dentro de ese job, una
  regresión de calidad bloquea el merge sin depender de configuración adicional.
- **Baseline sin cambios automáticos**: el gate solo lee `content/evals/baseline.json`.
  Regenerar la caché o actualizar la baseline sigue siendo un acto explícito que se revisa
  en el PR (`--refresh` y `--write-baseline`).
- **Prueba de regresión**: se abrió la [PR temporal #46](https://github.com/nuriia99/apocrifos-project/pull/46)
  que alteraba una respuesta cacheada de invariancia para aceptar una acción imposible. El
  job `ci` falló en el paso `Evals` (invariancia 5/6, 83,3 % < 100 %) y la PR quedó
  `BLOCKED`; después se cerró sin mergear y se borró la rama.

## Consecuencias

- Cualquier cambio en el prompt del Máster, el juez, las cartas, los casos o el modelo
  invalida entradas de caché y hace fallar el gate hasta regenerarlas y revisar el diff.
- El gate es gratuito, offline y reproducible: no hay llamadas a Google AI Studio en CI.
- Cambiar el modelo de la baseline exige actualizar también el `--model` del workflow; el
  test `CiWorkflowTests` lo detecta antes de mergear.
- El registro de ejecuciones en `eval_runs` y las métricas reales de latencia/coste no
  entran en este gate porque la ejecución desde caché no mide latencia real y el coste del
  free tier es 0. Quedan para F5 si se añade telemetría de evals en producción.

## Alternativas descartadas

- **Job o required check separado (`evals`)**: obliga a modificar la protección de rama y
  deja bloqueadas las PRs abiertas que no incluyan el nuevo workflow; además `cd` ya se
  dispara por el workflow `ci`, así que añadir el paso al job existente consigue el mismo
  bloqueo con menos piezas.
- **Llamar al modelo real en CI**: gasta cuota del free tier, necesita secreto y no es
  determinista; convertiría el gate en una fuente de fallos intermitentes.
- **Solo ejecutar evals en local o como aviso no obligatorio**: no impide que una
  regresión llegue a `main`.
- **Actualizar la baseline automáticamente cuando falla**: eliminaría la revisión humana y
  haría que el gate nunca bloqueara una bajada de calidad.
