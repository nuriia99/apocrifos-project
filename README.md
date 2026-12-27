# Apócrifo

> Una aventura narrativa por cartas donde escribes lo que te da la gana
> y el mundo responde **sin romperse**.

Apócrifo es un juego web de un solo jugador. Avanzas por una historia de cartas, eliges
entre las opciones que te ofrece cada escena, y cuando ninguna te convence **escribes tu
propia acción en lenguaje natural**. Un Máster (un LLM) narra la consecuencia: improvisa,
pero no puede contradecir el mundo.

Detrás hay un motor de reglas determinista que decide qué es posible. El modelo **propone**;
el motor **dispone**.

Repositorio: [nuriia99/apocrifos-project](https://github.com/nuriia99/apocrifos-project).

[![ci](https://github.com/nuriia99/apocrifos-project/actions/workflows/ci.yml/badge.svg)](https://github.com/nuriia99/apocrifos-project/actions/workflows/ci.yml)

---

## La premisa

Véspera es una ciudad donde **lo que se escribe en el Canon se vuelve verdad**.

Tú eres el último escriba que recuerda cómo era el mundo antes de los tachones. Alguien
está borrando, y cada corrección reescribe la realidad. Tienes veintiocho cartas para decidir
qué se queda escrito.

La premisa y la tecnología son la misma cosa: el juego va de qué es canon y qué no, y el
sistema va de mantener al modelo dentro del canon.

---

## Cómo se juega

- **Con botones:** cada carta ofrece entre 2 y 4 opciones, algunas bloqueadas por el estado
  de la partida.
- **Con texto libre:** escribes lo que quieras intentar. Si es coherente con el mundo, pasa;
  si es imposible, el Máster lo rechaza y te dice por qué, sin romper nada.
- **Sin cuentas:** una partida, una cookie. Se guarda y se retoma.
- **28 cartas, 3 actos y 3 rutas con su propio misterio y desenlace resuelto.**

---

## Cómo funciona

```
jugador ──► acción ──► Máster (LLM) ──► propuesta de cambios (JSON)
                                              │
                                              ▼
                                        motor de reglas
                                        (valida invariantes)
                                              │
                                     aplica ──┴── rechaza y explica
```

### El principio no negociable

**El LLM nunca modifica el estado directamente.** Devuelve una propuesta de cambios que el
motor valida contra el esquema del juego y sus invariantes. Si la propuesta es inválida, se
rechaza, se registra el motivo y se reformula una sola vez; después se degrada a "no es
posible".

Esto hace el sistema testeable, evaluable y barato. Y es lo que permite responder a la
pregunta importante: *¿cómo sabes que el modelo no está rompiendo tu juego?*

Con **evaluaciones automáticas** que corren en cada pull request y bloquean el merge si la
calidad baja.

---

## Estado

| Fase | Qué añade | Estado |
|---|---|---|
| **F0** | Esqueleto: solución, Postgres, CI/CD a Azure, PR flow | ✅ |
| **F1** | Dominio, motor de cartas y las 28 cartas. Jugable con botones | ✅ |
| **F2** | El Máster: texto libre, validación, trazas | ✅ |
| **F3** | Canon y RAG: el Máster cita la lore y no inventa | ✅ |
| **F4** | Evals y gate en CI: la calidad no puede bajar sin que salte | ✅ |
| **F5** | Pulido (opcional) | En curso |

**F0 completada** (F0a-F0c). **F1 completada**: dominio, motor, 28 cartas, API y WebApp.
**F2a completada**: puerto `IGameMaster` y `ChatClientGameMaster` con structured outputs.
**F2b completada**: validación en dominio, reintento único, degradación y acción libre.
**F2c completada**: `action_log` con input, propuesta, veredicto, latencia, tokens y coste.
**F2d completada**: trazas `gen_ai.*` de cada llamada al modelo (source `Apocrifo.Ai`) y
prompt ajustado con pruebas manuales. **F2 completada**.
**F3a completada**: `ingest` trocea el canon, calcula embeddings locales multilingües
(768 dims, ONNX) y hace upsert en `canon_chunks` (pgvector).
**F3b completada**: búsqueda híbrida (vector + full-text español) con RRF y reranking
simple; comando `search` en el CLI.
**F3c completada**: el Máster recibe los 5 fragmentos más relevantes del canon, cita solo
los proporcionados y la API/UI muestran las fuentes. **F3 completada**.
**F4a completada**: `Apocrifo.Tools.Evals` con 12 casos deterministas (formato e
invariancia) y caché de respuestas por hash de prompt/modelo.
**F4b completada**: 8 casos más con juez LLM (canon y tono), caché compartida y
`content/evals/baseline.json` con umbrales y scores (20/20 en la baseline actual).
**F4c completada**: gate de evals en CI dentro del check obligatorio `ci`, en modo caché y
sin secretos; una regresión de calidad bloquea el merge. **F4 completada**.

**F5 en curso (pulido parcial)**: accesibilidad y metadatos de la WebApp, modelo de reserva
gratuito ante 429, caché en memoria de búsquedas del canon, cabeceras de seguridad y CSP con
nonce, endurecimiento de `.gitignore` y sincronización de documentación. Queda valorar
sonido y otros pulidos opcionales; la fase no se da por cerrada.

Cada fase termina desplegada y jugable. Si una fase se alarga, se recorta alcance, no plazo.

Ritmo: **2-3 horas por semana**. Sin prisa. El progreso se mide en hitos, no en semanas.

Coste: **0 €/mes**. Todo corre en free tiers (Container Apps, GHCR, Neon y Google AI Studio).

---

## Stack

- **.NET 10 (LTS)** · ASP.NET Core MVC controllers · Blazor Web App
- **PostgreSQL 17 + pgvector** · EF Core 10 · `Microsoft.Extensions.VectorData` + `CommunityToolkit.VectorData.PgVector`
- **Microsoft.Extensions.AI** con `IChatClient`; el `ChatClientGameMaster` es agnóstico y el proveedor se elige con `Ai:Endpoint`, `Ai:Model` y `Ai:ApiKey`. Por defecto, **Google AI Studio** (Gemini 3.5 Flash Lite, gratis)
- **Embeddings locales multilingües** con `ElBruno.LocalEmbeddings` 1.6.8 + `EmbeddingGemma` (768 dims, ONNX en proceso; el canon no sale de la máquina)
- **Docker Compose** para Postgres local · **OpenTelemetry** con atributos `gen_ai.*`
- **xUnit v3 + FluentAssertions 7.x** · **NetArchTest** para la regla de dependencias
- **GitHub Actions** → **Azure Container Apps** (OIDC, sin secretos estáticos)

### Arquitectura

Clean Architecture pragmática, con la regla de dependencias verificada por un test:

```
Presentation.WebApi ──► Infrastructure.Impl ──► Application.Contracts ──► Domain
        │                        │
        └──► Application.Impl ◄──┘
```

Si alguien mete EF Core en el dominio, el build falla. Eso es todo el truco.

---

## Arrancar en local

Requisitos: .NET 10 SDK y Docker (en Windows, Docker Desktop con WSL2).

```bash
docker compose up -d
ASPNETCORE_ENVIRONMENT=Development dotnet ef database update \
  --project src/4.Infrastructure/Apocrifo.Infrastructure.Impl \
  --startup-project src/1.Presentation/Apocrifo.Presentation.WebApi
dotnet run --project src/1.Presentation/Apocrifo.Presentation.WebApi
# en otra terminal, la UI:
dotnet run --project src/1.Presentation/Apocrifo.Presentation.WebApp
```

La API queda en http://localhost:5080 y la WebApp en http://localhost:5075. La WebApp
llama a la API con `Api:BaseUrl` (por defecto `http://localhost:5080`). La página de la API
enlaza con `/health`, que comprueba Postgres. Postgres escucha en `localhost:5433` para no
chocar con un 5432 local; las credenciales por defecto están en `.env.example`.

Para el Máster (F2), configura **Google AI Studio** (Gemini 3.5 Flash Lite, free tier sin
tarjeta):

1. Entra en https://aistudio.google.com/app/apikey con tu cuenta de Google.
2. **Create API key**, elige o crea un proyecto y copia la key (`AIza...`).
3. Guárdala en user-secrets:

```bash
dotnet user-secrets set "Ai:ApiKey" "<AIza...>" \
  --project src/1.Presentation/Apocrifo.Presentation.WebApi
```

El endpoint y el modelo se configuran en `appsettings.json` (`Ai:Endpoint` y `Ai:Model`).
En Azure se pasan como variables de entorno `Ai__Endpoint`, `Ai__Model` y `Ai__ApiKey`
(esta última como secreto de Container Apps).
El coste del `action_log` se calcula con `Ai:InputCostPerMillionTokens` y
`Ai:OutputCostPerMillionTokens` (USD por millón de tokens); por defecto 0 en el free tier.
Si Google AI Studio agota la cuota gratuita (429) y no hay reserva configurada, la API
responde con el código `master_quota_exhausted` y el mensaje «Se ha agotado el modo
gratuito del Máster. Vuelve a intentarlo más tarde.», y pausa las llamadas 60 s para no
insistir. La partida no cambia.

Opcionalmente se puede configurar un modelo de reserva gratuito (por ejemplo Groq) bajo
`Ai:Fallback` con `Endpoint`, `Model`, `ApiKey` y, si aplica, sus costes por millón de
tokens. Solo se usa ante un 429 del principal, con pausas independientes de 60 s; ver
[ADR 0015](docs/adr/0015-reserve-model-fallback.md). En Azure se pasan como variables de
entorno `Ai__Fallback__Endpoint`, `Ai__Fallback__Model` y `Ai__Fallback__ApiKey` (esta
última como secreto).

Valores locales:

- `https://generativelanguage.googleapis.com/v1beta/openai/`
- `gemini-3.5-flash-lite`

Para que la API use esa base de datos en local:

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=apocrifo;Username=apocrifo;Password=apocrifo_dev" --project src/1.Presentation/Apocrifo.Presentation.WebApi
```

```bash
dotnet build
dotnet test
```

En `Development`, OpenTelemetry exporta trazas y métricas a consola. Las llamadas al
Máster salen con la source `Apocrifo.Ai` y atributos `gen_ai.*` (modelo, temperatura,
tokens y motivos de fin).

La persistencia usa EF Core 10 + Npgsql. La API usa la tabla `sessions` (`id`, `state`
`jsonb`, `updated_at`, `expires_at`) cuando hay `ConnectionStrings:Default`; si no, cae a
memoria para poder arrancar sin base de datos. La WebApp guarda la sesión de la API en una
cookie propia HttpOnly (`apocrifo.webapp.session`) y la retoma con
`GET /api/sessions/current` al recargar la página, también tras reiniciar la WebApp. El
diario visible se reinicia al recargar; el estado de la partida no.
La tabla `canon_chunks` (pgvector) la crea el conector de VectorData al ejecutar `ingest`;
no tiene migración de EF Core.

---

## Jugar por consola

No necesita Postgres, Docker ni el Máster. Carga las 28 cartas de la aventura desde
`content/cards`:

```bash
dotnet run --project tools/Apocrifo.Tools.Cli -- play
```

Elige una opción por número o `q` para salir. Si una opción está bloqueada, el motor
explica qué requisito falta.

---

## Canon y RAG

`ingest` lee `content/canon/*.md`, trocea por encabezados Markdown (≤ 800 caracteres),
calcula embeddings locales multilingües (EmbeddingGemma, 768 dims) y hace upsert en
`canon_chunks`:

```bash
ConnectionStrings__Default="Host=localhost;Port=5433;Database=apocrifo;Username=apocrifo;Password=apocrifo_dev" \
  dotnet run --project tools/Apocrifo.Tools.Cli -- ingest
```

Admite otra carpeta como argumento (`ingest content/canon`). Es idempotente: actualiza los
chunks existentes y borra los que ya no están en el canon. Necesita Postgres con pgvector
(`docker compose up -d`). La primera ejecución descarga en local el modelo de embeddings
(~171 MB) y lo cachea; las siguientes funcionan sin red. Para precargarlo o usar una copia
local:

```bash
dotnet run --project tools/Apocrifo.Tools.Cli -- download-model
Embeddings__ModelPath="/ruta/a/embeddinggemma-2" \
  dotnet run --project tools/Apocrifo.Tools.Cli -- search "los tachones"
```

También se puede indicar `Embeddings__CacheDirectory` para cambiar la carpeta de caché.

Para buscar en el canon (búsqueda híbrida: similitud vectorial + texto completo en español
+ reranking simple):

```bash
ConnectionStrings__Default="Host=localhost;Port=5433;Database=apocrifo;Username=apocrifo;Password=apocrifo_dev" \
  dotnet run --project tools/Apocrifo.Tools.Cli -- search "los tachones"
```

Devuelve los 5 fragmentos más relevantes con su cita `canon:...`, puntuación vectorial y
léxica. La consulta se embebe con el formato de búsqueda de EmbeddingGemma. Las búsquedas
exitosas se cachean en memoria 5 minutos (máximo 256 entradas) para evitar repetir
embedding y consulta; ver [ADR 0016](docs/adr/0016-canon-search-cache.md).

En las acciones libres, el Máster recibe esos 5 fragmentos y devuelve sus `citations`; la
aplicación elimina cualquier cita que no corresponda a los fragmentos entregados. La API
las expone en `FreeActionResponse.Citations` y la WebApp añade una línea «Fuentes: ...» al
diario. Si no hay base de datos o la búsqueda falla, se juega sin fragmentos y las citas
quedan vacías.

---

## Evals

`Apocrifo.Tools.Evals` ejecuta los **20 casos** de `content/evals/cases.jsonl`: 6 de
formato, 6 de invariancia y 8 con juez LLM (canon y tono):

```powershell
$env:Ai__Model = "gemini-3.5-flash-lite"
dotnet run --project tools/Apocrifo.Tools.Evals
```

Las respuestas del Máster y del juez se guardan en `content/evals/cache` con el SHA-256
del prompt y el modelo; si están en caché el comando no llama a ninguna API y funciona sin
red (solo necesita `Ai__Model`). Para regenerarlas contra el modelo real, define también
`Ai__Endpoint` y `Ai__ApiKey` y añade `--refresh` (opcionalmente `--delay-ms 3000` para no
agotar el free tier).

El comando compara los resultados con `content/evals/baseline.json` (formato ≥ 99 %,
invariancia 100 %, canon ≥ 90 %, tono ≥ 80 %) y sale con código 1 si no se cumplen o si el
modelo no coincide con el de la baseline. La baseline solo se actualiza explícitamente con
`--write-baseline` y se revisa en el PR. El gate se ejecuta en cada PR dentro del check
obligatorio `ci` en modo caché, sin `Ai__Endpoint` ni `Ai__ApiKey`: una caché incompleta o
un umbral incumplido hace fallar la PR.

---

## Docker

```bash
docker build -t apocrifo-webapi .
docker run --rm -p 8080:8080 \
  -e ConnectionStrings__Default="Host=host.docker.internal;Port=5433;Database=apocrifo;Username=apocrifo;Password=apocrifo_dev" \
  apocrifo-webapi
```

En Docker Desktop, `host.docker.internal` apunta al host. La imagen escucha en 8080 e
incluye el modelo EmbeddingGemma (~171 MB) en `/app/models/embeddinggemma-2`; el `docker
build` lo descarga una vez con la CLI y en ejecución no necesita red para los embeddings.
CI (`.github/workflows/ci.yml`) ejecuta build, tests, evals en modo caché, formato y `docker build` en cada PR.

---

## Despliegue

API dev: https://ca-apocrifo-dev.ambitiousgrass-2dffc4b2.northeurope.azurecontainerapps.io —
`/health` responde `200 Healthy` con Neon conectado y el canon ingerido (sin base de datos
responde `200 Degraded`).

WebApp dev: https://ca-apocrifo-web-dev.ambitiousgrass-2dffc4b2.northeurope.azurecontainerapps.io

La infraestructura de Azure, el OIDC y el primer despliegue están documentados en
[`docs/deploy.md`](docs/deploy.md). Neon está conectado en `dev` (migraciones + ingest con
el workflow `db`). Para reproducirlo, guarda `NEON_CONNECTION_STRING` como secret del repo,
ejecuta el workflow manual `db` y relanza `cd`.

---

## Seguridad

- Postgres local atado a `127.0.0.1`, no a todas las interfaces.
- Sesión con token de 256 bits en cookie `HttpOnly`/`SameSite=Strict`; hash SHA-256 en BD; CSRF y rate limiting.
- Dependabot semanal para NuGet, GitHub Actions y Docker.
- Actions fijadas por SHA.
- Cabeceras de seguridad y HSTS en `WebApi`; cabeceras de seguridad, CSP con nonce de importmap y WebSocket same-origin en `WebApp` (ADR 0017).
- `main`: PR, `ci` y `pr-security` required, signed commits y admins sin bypass.

---

## Estructura

```
src/        # 1.Presentation · 2.Application · 3.Domain · 4.Infrastructure · 5.XCutting
tests/      # Presentation · Domain · Application · Infrastructure · XCutting · Tools.Evals · Architecture
content/    # cards/*.json · canon/*.md · evals/cases.jsonl · evals/cache/*.json
tools/      # Apocrifo.Tools.Cli · Apocrifo.Tools.Evals
docker/     # init de Postgres (pgvector)
docs/       # ADRs, backlog y despliegue
```

---

## Qué no es

- No es un producto comercial ni tiene usuarios que atender.
- No hay multijugador, cuentas, app móvil ni panel de administración.
- No usa microservicios, Kubernetes ni colas "porque mola".
- No contiene datos, código ni propiedad intelectual de ninguna aerolínea.

---

## Sobre el proyecto

Proyecto personal de **Nuria**: recuperar las ganas construyendo algo que apetezca jugar, y
practicar ingeniería .NET e IA en producción de verdad — arquitectura con reglas
verificables, evaluación de modelos, observabilidad, coste y un historial de PRs que explique
cada decisión.

Las decisiones de arquitectura están en [`docs/adr/`](docs/adr). Las convenciones de trabajo,
en [`AGENTS.md`](AGENTS.md).

---

## Licencia

MIT © 2026 Nuria Antón Calle. Ver [`LICENSE`](LICENSE).
