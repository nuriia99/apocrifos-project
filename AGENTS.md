# AGENTS.md — Proyecto "Apócrifo"

> Documento de arranque para cualquier agente de IA (o humana) que trabaje en este repo.
> Léelo entero antes de escribir código. Si algo aquí contradice a una petición puntual,
> pregunta antes de improvisar.

---

## 0. Estado

| Campo | Valor |
|---|---|
| Fase actual | **F5 en curso** (pulido parcial: accesibilidad, reserva de modelo, caché de canon, cabeceras WebApp y `.gitignore`) |
| Última actualización | 2026-12-27 |
| Responsable | Nuria (única aprobadora de PRs) |
| Repo | GitHub, **público** (`nuriia99/apocrifos-project`) |
| CI/CD | GitHub Actions |
| Hosting | Azure Container Apps (`dev`, free tier): API y WebApp + GHCR público + Neon free |
| Runtime | ASP.NET Core sobre **.NET 10 (LTS)** |
| Ritmo | **2-3 h/semana** (una sesión) |
| Presupuesto | **0 €/mes** (todo en free tier, ver §5) |

> **Consecuencia del ritmo:** una sesión = un PR pequeño. Si una tarea no cabe en 2-3
> horas, se parte en dos. Ninguna fase debe durar más de 6 semanas: si se alarga, se
> recorta alcance.

---

## 1. Qué es esto

Una **aventura narrativa por cartas** jugable en web, donde el jugador puede escribir
acciones en lenguaje natural y un **Máster** (LLM) responde improvisando **sin romper el
canon** del mundo.

- Las cartas definen el estado del mundo: escenas, objetos, personajes, decisiones.
- El jugador elige entre las opciones de la carta **o escribe lo que quiera**.
- El Máster narra la consecuencia, pero **el motor de reglas determinista es la autoridad**.
- Un set de **evaluaciones** garantiza que el Máster no alucina, no contradice el canon y
  no rompe el juego.

### El pitch de una frase

> "Escribes lo que te da la gana y el mundo responde sin romperse."

### La premisa (propuesta, vetable)

Véspera es una ciudad donde **lo que se escribe en el Canon se vuelve verdad**. Tú eres el
último escriba que recuerda cómo era el mundo antes de los tachones. Alguien está borrando,
y cada corrección reescribe la realidad.

La gracia es que la premisa y la tecnología son la misma cosa: el juego va de qué es canon
y qué no, y el sistema va de mantener al LLM dentro del canon. El motor de reglas es, en la
ficción, el propio Canon.

---

## 2. Por qué existe (contexto, no relleno)

Objetivo personal de la autora: recuperar la motivación construyendo algo que le apetezca
jugar, y de paso practicar ingeniería .NET de verdad e integración de IA en producción
(estructura, evaluación, observabilidad, coste).

**El proyecto debe seguir siendo divertido.** Si una decisión técnica lo hace más
"profesional" pero menos divertido de construir, gana la diversión. La profesionalidad se
demuestra en las prácticas (tests, CI, evals, ADRs, PRs), no en la ambición del dominio.

**No es un producto comercial. No hay usuarios que atender.**

---

## 3. Alcance

### MVP (lo que SÍ)

- Un arco narrativo jugable de principio a fin, **28 cartas exactas**.
- Un jugador. Sin cuentas, sin login, sin multijugador.
- Acciones por botón (opciones de carta) **y** por texto libre.
- El Máster responde en español y devuelve siempre JSON válido.
- Persistencia de partida (guardar y retomar).
- Set de evaluación de 20 casos con gate en CI.
- Un despliegue en Azure (`dev`) con pipeline en GitHub Actions.

### No-objetivos (explícitos)

- ❌ Editor visual de cartas (las cartas son ficheros JSON en git).
- ❌ Multijugador, tiempo real, chat entre jugadores.
- ❌ Autenticación, roles, panel de administración.
- ❌ App móvil, PWA, notificaciones.
- ❌ Más de un arco narrativo.
- ❌ Microservicios, Kubernetes, colas "porque mola".
- ❌ CQRS/MediatR: no hay dos modelos de lectura que lo justifiquen.
- ❌ Datos, código o propiedad intelectual de la empresa de la autora. **Nunca.**

Si una idea no está en el MVP, va a `docs/backlog.md` y se ignora hasta F5.

---

## 4. Principios

### P1. El LLM propone, el motor dispone

El modelo **nunca** muta el estado de la partida directamente. Devuelve una *propuesta* de
cambios (`stateChanges`) que el motor de reglas valida contra el esquema y las invariantes.
Si la propuesta es inválida, se rechaza, se registra el motivo y se reformula (máximo 1
reintento; después se degrada a "no es posible").

Consecuencias:

- `Apocrifo.Domain` **no tiene ninguna dependencia de IA ni de infraestructura**.
- `Apocrifo.Application.Contracts` define el puerto `IGameMaster`; `Apocrifo.Infrastructure.Impl` lo implementa.
- Todas las reglas del juego viven en el dominio, no en el prompt.

### P2. Clean Architecture pragmática

Clean Architecture **sí**, como regla de dependencias verificable, no como ceremonia de
carpetas. La dirección de dependencias es siempre hacia dentro:

```
Presentation.WebApi ──► Infrastructure.Impl ──► Application.Contracts ──► Domain
        │                        │
        └──► Application.Impl ◄──┘
```

- `Domain`: entidades, value objects, invariantes, errores e **interfaces de repositorio** en `RepositoryContracts/`. **Cero paquetes.**
- `Application.Contracts`: **puertos** de caso de uso y DTOs de aplicación. Solo depende de `Domain`.
- `Application.Impl`: casos de uso. Depende de `Domain` y `Application.Contracts`.
- `Infrastructure.Impl`: EF Core, pgvector, `IChatClient`, repos, ficheros. Implementa puertos.
- `Presentation.Contracts`: DTOs HTTP. Sin lógica.
- `Presentation.WebApi`: controllers MVC y **composition root** (el único sitio que conoce todo).
- `Presentation.WebApp`: Blazor. Habla con `WebApi` y usa `Presentation.Contracts`, no toca la base de datos.
- `XCutting`: `OperationResult`, errores y helpers transversales. No depende de nadie.

La regla se comprueba con un test (`Apocrifo.Architecture.Tests`, NetArchTest). Si alguien
mete EF Core en `Domain`, **el build falla**. Eso es Clean Architecture de verdad; lo
demás es dibujar círculos.

**Antídogma:** una interfaz se crea cuando hay dos implementaciones o una necesidad real de
test. Clean Architecture no es una carpeta por palabra.

### P3. Todo cambio pasa por PR

Ver §9. Ni la IA ni la humana hacen push a `main`. Nunca.

---

## 5. Stack

| Capa | Decisión | Notas |
|---|---|---|
| Runtime | **.NET 10 (LTS)** | `global.json` fijado en 10.0.404. .NET 11 se revisa al final |
| Web framework | **ASP.NET Core 10**, MVC controllers + `[ApiController]` | OpenAPI nativo + Scalar UI |
| UI | **Blazor Web App** (interactive server) | Todo en C#. Fallback: Razor Pages + htmx |
| Orquestación local | **Docker Compose** | Postgres 17 + pgvector; sin Aspire |
| Datos | **PostgreSQL 17 + pgvector** | Contenedor local; **Neon free** en dev y prod (0,5 GB) |
| ORM | **EF Core 10** | Dapper solo si aparece un cuello real |
| IA | `Microsoft.Extensions.AI` (`IChatClient`) | Cambiar de proveedor es una línea de configuración |
| **Modelo** | **Google AI Studio** (Gemini 3.5 Flash Lite, gratis) | API key de AI Studio; sin tarjeta; endpoint OpenAI-compatible |
| Modelo (reserva) | Groq (free tier) | Mismo `IChatClient`. Se activa por configuración ante un 429 |
| Modelo (opcional) | Azure OpenAI o Console por créditos (~0,03 €/partida) | Solo si algún día quieres el camino "de producción" |
| Modelo (local) | Ollama | Fuera del camino crítico |
| Vector store | `Microsoft.Extensions.VectorData` sobre pgvector | No casarse con una librería |
| Embeddings | **ElBruno.LocalEmbeddings 1.6.8 + EmbeddingGemma 1.6.8** (ONNX en proceso, multilingüe) | Gratis, sin API; modelo (~171 MB) se descarga una vez o se aporta local; el canon no sale de la máquina |
| Resiliencia | `Microsoft.Extensions.Http.Resilience` (Polly v8) | Timeouts, reintentos, circuit breaker |
| Tests | xUnit v3 + **FluentAssertions 7.x** | Sin tests de integración ni Testcontainers; v8 es comercial |
| Arch tests | **NetArchTest.Rules** | Verifica P2 en CI |
| Observabilidad | OpenTelemetry en `WebApi` + atributos `gen_ai.*` | Traza de cada llamada al modelo |
| Repo | **GitHub** (público) | `main` protegida |
| CI/CD | **GitHub Actions** + OIDC a Azure | Sin secretos estáticos |
| Hosting | **Azure Container Apps** con scale-to-zero | Free grant: 180k vCPU-s/mes y 2M peticiones |
| Registry | **GHCR, paquete público** | Gratis y sin credenciales de pull. Sustituye al ACR |

> **Coste objetivo: 0 €/mes.** Container Apps (free grant con scale-to-zero), GHCR público,
> Neon free, Google AI Studio y los 2.000 minutos de Actions. No hay nada de pago en el camino
> crítico: si algo se sale del free tier, se ve en la factura y se corrige.
>
> **El precio de gratis es el límite de peticiones.** Google AI Studio impone límites por
> modelo. Por eso los evals cachean respuestas (§10, F4a) y el proveedor es intercambiable
> por configuración.

### Librerías prohibidas (licencia comercial 2025-26)

`MediatR`, `AutoMapper`, `FluentAssertions 8.x`, `IdentityServer/Duende`.

Alternativas: casos de uso a mano, `Mapperly` (source generator),
`FluentAssertions 7.x` (Apache 2.0), `Microsoft.AspNetCore.Identity` o Entra ID.

---

## 6. Arquitectura

```
┌───────────────────────────────────────────────────────────────┐
│  Apocrifo.Presentation.WebApp  (Blazor interactive server)     │
│  pinta carta, estado y log de narración                       │
└───────────────┬───────────────────────────────────────────────┘
                │ HTTP + Presentation.Contracts
┌───────────────▼───────────────────────────────────────────────┐
│  Apocrifo.Presentation.WebApi  (composition root)              │
│  POST /api/sessions · POST /api/sessions/current/actions       │
│  GET /api/sessions/current · sin id de sesión en la URL        │
└───────┬───────────────────────────────────┬───────────────────┘
        │                                   │
┌───────▼──────────────┐      ┌─────────────▼──────────────────┐
│ Application.Impl     │      │ Infrastructure.Impl            │
│ - StartSession       │      │ - EF Core / pgvector           │
│ - GetSession         │      │ - ChatClientGameMaster         │
│ - PlayChoice         │      │ - SessionRepository            │
│ - PlayFreeAction     │      │ - CardCatalog                  │
└───────┬──────────────┘      └────────────────────────────────┘
        │
┌───────▼───────────────────────────────────────────────────────┐
│  Application.Contracts  (puertos + DTOs de aplicación)         │
└───────┬───────────────────────────────────────────────────────┘
        │
┌───────▼───────────────────────────────────────────────────────┐
│  Domain  (puro)                                               │
│  GameState · Card · Choice · Invariants · StateChange         │
│  RepositoryContracts/ISessionRepository · apply(patch)         │
└───────────────────────────────────────────────────────────────┘

  XCutting: OperationResult/OperationResult<T>

  PostgreSQL 17 + pgvector
  cards · sessions · canon_chunks · action_log · eval_runs
```

### Carpetas

```
/src
  1.Presentation/
    Apocrifo.Presentation.Contracts/    # DTOs HTTP
    Apocrifo.Presentation.WebApi/       # controllers + composition root
      Controllers/
      Views/
      Extensions/
    Apocrifo.Presentation.WebApp/       # Blazor (F1d)
  2.Application/
    Apocrifo.Application.Contracts/     # puertos + DTOs de aplicación
    Apocrifo.Application.Impl/          # casos de uso
  3.Domain/
    Apocrifo.Domain/                    # entidades + RepositoryContracts/
  4.Infrastructure/
    Apocrifo.Infrastructure.Impl/       # EF Core, pgvector, IA
  5.XCutting/
    Apocrifo.XCutting/                  # OperationResult
/tests
  Apocrifo.Domain.Tests/                # unitarios, sin red ni BD
  Apocrifo.Application.Tests/
  Apocrifo.Infrastructure.Tests/        # solo clases testables, sin integración
  Apocrifo.XCutting.Tests/
  Apocrifo.Presentation.Tests/          # controllers y vistas (creado en F0b)
  Apocrifo.Tools.Evals.Tests/           # tests unitarios del runner de evals
  Apocrifo.Architecture.Tests/          # la regla de dependencias
/content
  cards/*.json                          # 28 cartas
  canon/*.md                            # lore troceada para RAG
  evals/cases.jsonl                     # 12 casos deterministas (F4a) + 8 con juez (F4b)
  evals/baseline.json                   # umbrales congelados y scores de referencia (F4b)
  evals/cache/<hash>.json               # respuestas cacheadas por hash de prompt/modelo
/tools
  Apocrifo.Tools.Cli/                   # play (F1a), ingest (F3) y search (F3b)
  Apocrifo.Tools.Evals/                 # runner de evaluación (F4)
/docs
  adr/                                  # decisiones
  backlog.md
  deploy.md                             # Azure, OIDC y despliegue
/docker
  postgres/init/01-enable-pgvector.sql  # extensión vector
/docker-compose.yml                     # Postgres 17 + pgvector (5433)
/.env.example                           # credenciales locales de ejemplo
```

---

## 7. Modelo de datos y formato de carta

```csharp
// Apocrifo.Domain
public sealed record GameState(
    string SceneId,
    IReadOnlyDictionary<string, int> Stats,
    IReadOnlySet<string> Flags,
    IReadOnlySet<string> Inventory,
    int Turn);

public sealed record Card(
    string Id,
    int Act,
    CardType Type,                 // Scene | Event | Item | Ending
    string Title,
    string Body,
    IReadOnlyList<Choice> Choices,
    IReadOnlyList<StateChange>? Effects);

public sealed record Choice(
    string Id,
    string Text,
    string? Requires,
    IReadOnlyList<StateChange>? Effects);

public sealed record StateChange(string Op, string Path, JsonElement Value);
//  Op: "set" | "inc" | "add" | "remove" | "move"
```

- `ISessionRepository` vive en `Apocrifo.Domain/RepositoryContracts/`; `IGameMaster` en `Apocrifo.Application.Contracts`.
- El estado se persiste como `jsonb` en `sessions.state`.
- Las cartas son **datos versionados en git**, no filas de BD. Se cargan al arrancar.
- `action_log` guarda **todo**: input crudo, propuesta del modelo, veredicto del motor,
  latencia, tokens y coste. Sin esto no hay evals ni debugging.
  Una fila por turno de acción libre: `session_id`, `turn`, `card_id`, `player_action`,
  `model`, `proposal` (texto crudo, para conservar también el JSON inválido), `verdict`
  (`Applied`/`Rejected`/`Degraded`/`Failed`), `verdict_reason`, `error_code`,
  `attempt_count`, `retry_reason`, `latency_ms`, `input_tokens`, `output_tokens`,
  `cost_usd` y `created_at`.
- El coste se calcula con `Ai:InputCostPerMillionTokens` y `Ai:OutputCostPerMillionTokens`
  (USD por millón de tokens); por defecto 0 en el free tier. La escritura es *best-effort*:
  si falla, se registra un warning y la acción del jugador no se pierde.

### Ejemplo de carta (formato vinculante)

```json
{
  "id": "acto1-03",
  "act": 1,
  "type": "scene",
  "title": "El sello de cera",
  "body": "Tu oficio te obliga a investigar. La pista del tachón te lleva al Archivo Menor, donde se guardan los folios que el Canon no reconoce. La puerta del Archivo Menor está cerrada con llave y un sello de lacre rojo del Prefecto cubre la cerradura.",
  "choices": [
    {
      "id": "a",
      "text": "Romper el sello.",
      "requires": null,
      "effects": [{ "op": "set", "path": "scene", "value": "acto1-04" }]
    },
    {
      "id": "b",
      "text": "Buscar la llave del prefecto.",
      "requires": "flag:llave_prefecto",
      "effects": [{ "op": "set", "path": "scene", "value": "acto1-05" }]
    },
    {
      "id": "c",
      "text": "Volver antes de que te vean.",
      "requires": null,
      "effects": [{ "op": "set", "path": "scene", "value": "acto1-04" }]
    }
  ],
  "effects": [
    { "op": "add", "path": "flags.sello_visto", "value": true }
  ]
}
```

Reglas de contenido:

- `body` ≤ 400 caracteres. Nada de párrafos de novela.
- 2-4 opciones por carta. Siempre al menos una opción sin requisito.
- Los `effects` de la carta se aplican siempre; los de la elección, después. El total no
  puede superar 5 cambios por turno.
- `requires` soporta `flag:` e `item:` en F1a; `stat:` y expresiones quedan para después.
- `move` queda reservado para cuando haya inventario real; F1a no lo usa.
- Los `effects` son deterministas. Lo que narra el Máster **no** cambia el estado.
- Los textos van en español; los `id` en ASCII y kebab-case.

### Arco narrativo (28 cartas)

| Acto | Cartas | Función |
|---|---|---|
| I. El sello roto | acto1-01 … acto1-09 | Descubrimiento. Enseña las reglas del mundo y presenta al Prefecto, su lista y el testigo |
| II. La mano que borra | acto2-01 … acto2-11 | Tres rutas exclusivas: Prefecto, copista y mujer sin línea |
| III. Lo que no debe escribirse | acto3-01 … acto3-08 | Cada ruta resuelve su misterio con un final cerrado |

Las escribe el agente (yo) en F1, a partir de la premisa de §1. La autora veta tono y
personajes antes de que se mergee.

---

## 8. Contrato del Máster

Salida **siempre** validada contra JSON Schema antes de tocar nada:

```json
{
  "narration": "string (máx. 600 caracteres)",
  "accepted": true,
  "rejectionReason": null,
  "stateChanges": [
    { "op": "inc", "path": "stats.fatiga", "value": 1 }
  ],
  "citations": ["canon:el-canon#tachones"]
}
```

Validación (en `Apocrifo.Domain`, no en el prompt):

1. JSON válido y conforme al schema → si no: 1 reintento, luego degradación.
2. `path` debe existir y ser escribible.
3. `op` permitido para ese `path`.
4. Invariantes (`stats.fatiga >= 0`, no usar objeto no poseído, etc.).
5. Máximo 5 cambios por turno, sumando carta y elección.

Temperatura 0.2-0.4. Presupuesto: **máx. 1.500 tokens de salida** por turno.
Structured outputs del proveedor antes que "por favor, responde en JSON".

Si el proveedor principal devuelve 429 (cuota gratuita agotada) y hay modelo de reserva
configurado (`Ai:Fallback:*`), se pausa el principal 60 s y se reintenta la misma petición
con la reserva; mientras dure la pausa, las llamadas van directas a la reserva. Si no hay
reserva o la reserva también devuelve 429, el Máster devuelve `master_quota_exhausted` con
el mensaje «Se ha agotado el modo gratuito del Máster. Vuelve a intentarlo más tarde.»,
la API responde 429 y se pausan las llamadas del proveedor afectado 60 s para no insistir.
La reserva es opcional y siempre gratuita; nunca hay fallback automático a proveedores de pago.

RAG (F3c): el Máster recibe hasta 5 fragmentos del canon (`CanonExcerpt`: `citation`,
`heading`, `content`) obtenidos con la búsqueda híbrida. Sus `citations` se filtran a las
citas exactas de esos fragmentos (se eliminan duplicados e inventadas). Si la búsqueda falla
o no hay base de datos, la acción sigue sin fragmentos (`EmptyCanonSearcher`) y las citas
quedan vacías; el `proposal` crudo se conserva en `action_log`.

---

## 9. Flujo de trabajo: PR obligatoria

**Regla dura: `main` está protegida. Nadie hace push directo. Ni la IA ni la humana.**

La IA no ejecuta `git commit`, `git push`, `git tag` ni cambios de historial sin petición
explícita. Los commits van firmados y son convencionales.

```
1. Rama desde main: feat/<slug> | fix/<slug> | docs/<slug> | chore/<slug>
2. Commits convencionales, pequeños y con intención.
3. gh pr create --base main  (plantilla obligatoria, ver abajo)
4. CI en verde: build + tests + arch tests (+ evals desde F4)
5. Nuria revisa y aprueba. La IA NO hace merge ni se autoaprueba.
6. Squash merge. La rama se borra.
```

### Plantilla de PR (obligatoria)

```md
## Qué cambia
(2-4 líneas, en lenguaje llano)

## Por qué
Qué problema resuelve y **qué alternativas se descartaron**. Si es una decisión
arquitectónica, enlace al ADR.

## Cómo se ha probado
Tests añadidos, comandos ejecutados, o "probado a mano así".

## Riesgos / impacto
Qué puede romperse, qué queda pendiente, qué se ha dejado fuera a propósito.

## Checklist
- [ ] Tests que cubren el comportamiento nuevo
- [ ] Architecture tests en verde
- [ ] Eval ejecutado (si toca prompts/modelos)
- [ ] ADR escrito (si es una decisión)
- [ ] Sin secretos ni datos personales
```

### Límites de tamaño

- Un PR = **un asunto**. Si mezcla refactor y feature, se parte.
- Objetivo: **< 250 líneas** de diff a este ritmo. Por encima, se justifica.
- **Un PR debe poder revisarse en menos de 20 minutos.** Si no, es demasiado grande.

### Protección de `main` (configurar en F0)

- Require pull request before merging.
- **0 approvals** mientras haya un solo colaborador; subir a 1 cuando exista otra cuenta.
- Require status checks (`ci`).
- Require signed commits.
- Enforce admins (sin bypass).
- No force push, no deletions.
- Historial lineal y conversaciones resueltas.

> Esto no es burocracia: en un proyecto personal el historial de PRs **es** el portfolio.
> Un entrevistador ve decisiones razonadas, no un `git log` de "wip".

---

## 10. Fases

Cada fase termina con algo **desplegado, jugable y mergeado**. Ninguna fase supera las 6
semanas; si se acerca, se recorta alcance, no plazo.

**Regla de la sesión:** cada sesión de 2-3 h produce **un PR**. Si la tarea no cabe, se
parte. El progreso se mide en hitos, no en semanas.

### F0 — Esqueleto y cauce · 3-6 semanas

**Objetivo: que el camino esté limpio antes de que haya juego.**

| Sub-hito | Sesión | Entregable |
|---|---|---|
| F0a | 1 | Repo `nuriia99/apocrifos-project`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `.gitattributes`, `.gitignore`, solución con **12 proyectos** (7 de producción + 5 de test), **arch tests** |
| F0b | 2 | `docker-compose.yml` con Postgres/pgvector (5433) + health check de Postgres + `/health` + OpenTelemetry + página inicial |
| F0c-1 | 3 | `ci.yml` + `Dockerfile` + `.dockerignore`; build, tests, formato y `docker build` en CI |
| F0c-2a | 4 | Azure infra + OIDC + secrets/vars + `docs/deploy.md` |
| F0c-2b | 5 | `cd.yml` a Azure (GHCR + Container Apps + OIDC) + primer despliegue |
| F0c-3 | 6 | ADRs 0001-0003 + required check `ci` |

**DoD:** `docker compose up -d` + `dotnet run --project src/1.Presentation/Apocrifo.Presentation.WebApi`
levantan todo; los PRs de F0 están mergeados; la URL de dev responde `/health`; `main` protegida.

### F1 — Dominio, motor y contenido · 6 semanas

| Sub-hito | Sesión | Entregable |
|---|---|---|
| F1a | 1-2 | `Apocrifo.Domain` + `Apocrifo.Application.Impl` (`StartSession`, `PlayChoice`), tests de invariantes y **`Apocrifo.Tools.Cli play` con 5 cartas** ← *primer momento "esto es un juego"* |
| F1b | 3 | `Apocrifo.Infrastructure.Impl`: EF Core, migraciones, repositorio de sesiones; tests unitarios de clases testables (sin integración) |
| F1c | 4 | `Apocrifo.Presentation.WebApi`: controllers de sesión y acción + tests unitarios en `Apocrifo.Presentation.Tests` (ya creado) |
| F1d | 5 | `Apocrifo.Presentation.WebApp`: UI Blazor jugable con opciones y log |
| F1e | 6 | Las **28 cartas** + `content/canon/*.md` con la lore |

**DoD:** partida completa de principio a fin, solo con botones, desplegada en dev y jugada
por la autora, que veta el tono.

### F2 — El Máster · 4 semanas

| Sub-hito | Sesión | Entregable |
|---|---|---|
| F2a | 1 | Puerto `IGameMaster` en `Application.Contracts` + `ChatClientGameMaster` con **structured outputs** |
| F2b | 2 | Validación en dominio, reintento único y degradación |
| F2c | 3 | `action_log` completo: input, propuesta, veredicto, latencia, tokens, coste |
| F2d | 4 | Trazas OTel `gen_ai.*` + ajuste del prompt con pruebas manuales |

**DoD:** "intento sobornar al guardia" responde coherente; "me como la luna" se rechaza
con motivo, sin romper nada.

### F3 — Canon y RAG · 4 semanas

| Sub-hito | Sesión | Entregable |
|---|---|---|
| F3a | 1-2 | Subcomando `ingest` de `Apocrifo.Tools.Cli`: troceado, embeddings, upsert en pgvector |
| F3b | 3 | Búsqueda híbrida (léxica + vectorial) + reranking simple |
| F3c | 4 | El Máster recibe fragmentos relevantes y devuelve `citations` |

**DoD:** el Máster cita el canon y no inventa personajes ni lugares.

### F4 — Evals y gate · 4 semanas ← *la fase que importa*

| Sub-hito | Sesión | Entregable |
|---|---|---|
| F4a | 1-2 | `Apocrifo.Tools.Evals` + **12 casos deterministas** (invariancia y formato) + **caché de respuestas** por hash de prompt/modelo |
| F4b | 3 | **8 casos con juez** (canon y tono) + `evals/baseline.json` |
| F4c | 4 | **Gate en CI** como required check + prueba de que un PR malo falla |

**DoD:** se demuestra que un PR con una regresión de calidad **no puede mergearse**.

### F5 — Pulido (opcional, solo si apetece)

Rate limiting, caché, enrutado de modelos, accesibilidad, sonido, publicar el repo.
Nada de esto antes de F4.

### Calendario realista

| Hito | Semana |
|---|---|
| Primer `health` en Azure | 3 |
| Primera partida jugable (consola) | 5 |
| Partida completa en web | 9 |
| Texto libre funcionando | 13 |
| RAG con citas | 17 |
| **Gate de evals** | **21** |

A 2-3 h/semana, sin contar imprevistos. Con buffer: **~6 meses**. Si en algún momento se
quiere acelerar, el recorte natural es F3 (RAG): el juego funciona sin él, y la historia de
evals se sostiene igual.

---

## 11. Evals: qué se mide

| Dimensión | Cómo | Umbral |
|---|---|---|
| Formato | JSON válido contra schema | ≥ 99% |
| Invariancia | No permite acciones imposibles | 20/20 |
| Canon | No contradice la lore (judge + citas) | ≥ 90% |
| Tono | Judge con rúbrica de 3 niveles | ≥ 80% |
| Latencia | p95 por turno | < 3 s |
| Coste | € por turno | < 0,01 € |

Un eval que no puede fallar no es un eval. Los umbrales se calibran en F4 y se congelan.
La baseline solo se actualiza con aprobación humana explícita en el PR.

---

## 12. Convenciones de código

- Código, nombres, ramas y commits **en inglés**; contenido y UI **en español**.
- `record` para DTOs; clases `sealed` por defecto.
- `async` de arriba abajo; `CancellationToken` en toda firma async pública.
- Excepciones solo para lo excepcional; `OperationResult`/`OperationResult<T>` para fallos esperados.
- Sin `null` en el dominio: valores por defecto explícitos o `Option`-style.
- Sin abstracciones preventivas: la interfaz aparece con la segunda implementación.
- Presentación con controllers MVC, no minimal APIs; controllers finos y `OperationResult` traducido a `ProblemDetails` en un filtro global.
- Composición del host en `Extensions/`, un archivo por responsabilidad; `Program.cs` solo compone.
- HTML en Razor views o archivos estáticos, nunca en C#.
- Tests con xUnit + FluentAssertions 7.x; sin tests de integración.
- Commits: `feat(domain): ...`, `fix(master): ...`, `docs(adr): ...`.
- Un ADR por decisión que alguien pueda cuestionar en 6 meses.

### SOLID, aplicado con criterio

| Principio | Cómo se ve aquí | Anti-patrón a evitar |
|---|---|---|
| **S** | Un caso de uso, una clase, una razón para cambiar | `GameService` de 800 líneas |
| **O** | Nuevos tipos de carta/acción por polimorfismo | `switch` gigante en el dominio |
| **L** | Si implementas un puerto, cumples su contrato (test de contrato) | Implementaciones que lanzan `NotSupportedException` |
| **I** | Puertos pequeños: `ISessionRepository`, no `IGameRepository` de 30 métodos | Interfaces "Dios" |
| **D** | `Application.Contracts` declara el puerto; `Infrastructure.Impl` lo implementa; `WebApi` inyecta | `new HttpClient()` dentro del dominio |

Si una regla de SOLID te obliga a crear tres clases vacías para diez líneas de lógica,
**no la apliques**. El objetivo es código que se pueda cambiar, no un diagrama bonito.

---

## 13. Comandos

```bash
dotnet build
dotnet test
dotnet format --verify-no-changes
docker compose up -d                                                  # Postgres 5433 + pgvector
docker compose down                                                   # parar Postgres
curl http://localhost:5080/health                                     # health check
ASPNETCORE_ENVIRONMENT=Development dotnet ef database update --project src/4.Infrastructure/Apocrifo.Infrastructure.Impl --startup-project src/1.Presentation/Apocrifo.Presentation.WebApi
dotnet run --project src/1.Presentation/Apocrifo.Presentation.WebApi  # API en 5080
dotnet run --project src/1.Presentation/Apocrifo.Presentation.WebApp # UI en 5075
dotnet run --project tools/Apocrifo.Tools.Cli                        # jugar sin web (F1a)
dotnet run --project tools/Apocrifo.Tools.Cli -- ingest              # reindexar el canon (F3)
dotnet run --project tools/Apocrifo.Tools.Evals                      # evaluaciones (F4)
gh pr create --base main                                              # abrir PR
gh pr checks                                                          # estado del CI
```

---

## 14. Definición de "hecho" (por PR)

- [ ] Compila con warnings-as-errors.
- [ ] Tests que cubren comportamiento, no líneas.
- [ ] Sin tests de integración: unitarios y arch tests con FluentAssertions 7.x.
- [ ] Architecture tests en verde.
- [ ] `dotnet format --verify-no-changes` sin cambios.
- [ ] Si toca prompts/modelos: eval ejecutado, puntuación no baja.
- [ ] Si toca dominio: invariantes cubiertas.
- [ ] Sin secretos en el repo.
- [ ] Si es decisión: ADR.
- [ ] Descripción del PR explica el **por qué**, no solo el qué.
- [ ] Revisable en < 20 minutos.

---

## 15. Riesgos

| Riesgo | Mitigación |
|---|---|
| Acabar escribiendo cartas en vez de código | Las escribe el agente. Límite duro: 20 |
| Scope creep | Todo a `docs/backlog.md`. No se abre antes de F5 |
| El modelo devuelve JSON roto o se va de tono | Structured outputs + schema estricto, temp 0.2, reintento único. Los evals detectan la deriva |
| **Límites del free tier** (peticiones/día, errores 429) | Caché de respuestas en evals, backoff con reintento y proveedor de reserva por configuración |
| Coste descontrolado | Todo en free tier con scale-to-zero. Alertas de presupuesto en el portal. Si algo deja de ser gratis, se sustituye: el código no depende del proveedor |
| Imagen pública en GHCR | No contiene secretos: toda la configuración entra por variables de entorno del contenedor |
| Docker no arranca en local (WSL2 sin distribuciones) | Comprobar `wsl -l -v`; instalar WSL2 o usar un Postgres local y ajustar `ConnectionStrings:Default` |
| Perder una sesión por configuración | Si algo no va en 20 min, se para y se pregunta. Nada de tardes de yak-shaving |
| PRs gigantes imposibles de revisar | < 250 líneas, un asunto, revisable en 20 min |
| Evals inestables | Máximo de aserciones deterministas; judge solo donde no hay otra |
| **Desmotivación por ritmo lento** | Sub-hitos jugables cada 1-2 semanas. El calendario se mide en hitos, no en semanas |
| Abandono silencioso | Si pasan 3 semanas sin PR, se recorta el alcance de la fase, no se abandona |

---

## 16. Decisiones tomadas y preguntas abiertas

### Tomadas

| Tema | Decisión |
|---|---|
| Nombre | **Apócrifo** (repo `apocrifo`) |
| Prefijo de proyectos | `Apocrifo.*` |
| Estructura | Capas numeradas + Contracts/Impl en Presentation/Application |
| Tests | Unitarios + arch tests; sin integración ni Testcontainers |
| Asserts | FluentAssertions 7.x |
| Errores | `OperationResult` en `Apocrifo.XCutting` |
| Orquestación local | Docker Compose; sin Aspire |
| Herramientas | `Apocrifo.Tools.Cli` y `Apocrifo.Tools.Evals` |
| Presentación | Controllers MVC + Razor views; composición en `Extensions/` |
| Protección de main | PR obligatoria, 0 approvals, admins sin bypass, `ci` y `pr-security` required, signed commits, sin force push ni borrado |
| Región dev | North Europe; West Europe rechazó Log Analytics para cuentas nuevas |
| OIDC | App registration `apocrifo-cd` + federated credential `main`; Contributor en `rg-apocrifo-dev` |
| Logs dev | Log Analytics free (5 GB/mes) |
| CD | `workflow_run` de `ci` en `main` + GHCR (API y WebApp) + OIDC a Container Apps |
| ADRs | 0001 Clean Architecture, 0002 LLM propone, 0003 free tier, 0004 sesión, 0005 sesión WebApp, 0006 action_log, 0007 canon ingest, 0008 búsqueda híbrida, 0009 RAG y citas en el Máster, 0010 evals deterministas y caché, 0011 juez y baseline, 0012 gate de evals en CI, 0013 retomar partida en WebApp, 0014 modelo de embeddings en la imagen, 0015 modelo de reserva gratuito ante un 429, 0016 caché en memoria de búsquedas del canon, 0017 cabeceras de seguridad y CSP con nonce en la WebApp, 0018 rate limiting por IP de cliente en la WebApp, 0019 rate limiting de acciones por sesión |
| Choice effects | Effects opcionales por elección; se aplican tras los de la carta |
| Requires F1a | `flag:` e `item:`; `stat:` y expresiones después |
| move | Reservado para inventario real; F1a no lo usa |
| CLI | `Apocrifo.Tools.Cli play` con 28 cartas; motor determinista, sin LLM |
| Persistencia | EF Core 10 + Npgsql; `sessions.state` jsonb; migraciones `InitialSessions`, `AddSessionExpiry` y `AddActionLog`; `canon_chunks` con pgvector vía VectorData (sin migración EF) |
| Sesión | Token aleatorio de 256 bits en cookie HttpOnly/Secure/SameSite=Strict; SHA-256 en `sessions.id`; expiración de 7 días; CSRF y rate limiting; la WebApp usa su propia cookie HttpOnly y retoma la partida con `GET /api/sessions/current` |
| Seguridad | Postgres loopback, Dependabot, actions por SHA, cabeceras y HSTS |
| Repo | GitHub `nuriia99/apocrifos-project`, público |
| CI/CD | GitHub Actions |
| Hosting | Azure Container Apps (suscripción confirmada) |
| UI | Blazor Web App (interactive server) |
| Runtime | ASP.NET Core sobre .NET 10 LTS |
| Arquitectura | Clean Architecture + SOLID pragmático, verificado con arch tests |
| Proceso | Todo cambio vía PR con descripción y justificación; la autora aprueba |
| Contenido | Las 28 cartas las escribe el agente |
| Postgres | pgvector desde el inicio |
| Modelo | **Google AI Studio** (Gemini 3.5 Flash Lite, gratis), proveedor intercambiable; Azure OpenAI queda como opción de pago |
| Coste | **0 €/mes**: Container Apps free, GHCR público, Neon free, Google AI Studio y Actions gratis |
| Política de proveedores | **Google AI Studio en dev**; proveedor intercambiable por configuración; embeddings en local (ONNX). OpenCode Go descartado por su ToS |
| Cuota gratuita | 429 del principal → pausa 60 s y reintento con reserva gratuita opcional (`Ai:Fallback:*`); si no hay reserva o también falla, `master_quota_exhausted` (HTTP 429); sin fallback de pago |
| Búsqueda F3b | Híbrida: vector top 20 + full-text español top 20, RRF k=60 y rerank por solape de términos/encabezado; `search` en CLI; caché en memoria 5 min / 256 entradas de búsquedas exitosas (ADR 0016) |
| RAG F3c | El Máster recibe top 5 fragmentos con su cita; `citations` se filtra a las citas proporcionadas; si la búsqueda falla, se juega sin canon; `FreeActionResponse` y la UI muestran las fuentes |
| Evals F4a | `Apocrifo.Tools.Evals` con 12 casos JSONL (6 formato, 6 invariancia); caché SHA-256 de prompt+modelo en `content/evals/cache`; `MasterRequest` con modo de prueba, sin juez ni gate aún |
| Evals F4b | 8 casos `judge` (canon y tono) con juez LLM estructurado (`canonPass`, `toneLevel` 1-3), caché compartida y `content/evals/baseline.json` con umbrales (formato 99%, invariancia 100%, canon 90%, tono 80%) y scores; baseline solo se escribe con `--write-baseline` |
| Evals F4c | Gate en CI dentro del check obligatorio `ci`: `Apocrifo.Tools.Evals` en modo caché y sin secretos; una caché incompleta o un umbral incumplido bloquea la PR; prueba con PR temporal fallida |
| Embeddings en Azure | El modelo EmbeddingGemma va incluido en la imagen de la API (`/app/models/embeddinggemma-2`); `Embeddings__ModelPath` desactiva la descarga en runtime y `Apocrifo.Tools.Cli download-model` lo precarga en local |
| Ritmo | **2-3 h/semana**, una sesión = un PR |

### Abiertas

| # | Pregunta | Defecto si no se responde |
|---|---|---|
| Q2 | ¿Veta la premisa de §1 o propone otra? | Se queda la premisa |
| Q3 | ¿Tono: serio con humor seco, o más negro/irónico? | Serio con humor seco |
| Q4 | ¿Duración objetivo de partida? | 15-25 min |

---

## 17. Cómo debe trabajar un agente en este repo

1. Leer este documento y `docs/adr/` antes de tocar nada.
2. Comprobar la fase en §0 y **no adelantar fases**.
3. **Nunca** push a `main`. Siempre rama + PR + esperar aprobación humana.
4. Ante una decisión no cubierta: 2 opciones con trade-offs y preguntar.
5. No añadir dependencias de §5 (prohibidas).
6. No tocar datos, código ni IP de la empresa de la autora.
7. Si el alcance crece: `docs/backlog.md` y seguir.
8. Recortar alcance antes que ilusión.
9. Descripción de PR siempre con el **por qué** y las alternativas descartadas.
10. **Una sesión = un PR.** No dejar trabajo a medias en una rama durante semanas.
11. No crear tests de integración; solo unitarios y arch tests.
12. No añadir proyectos nuevos sin preguntar; la estructura base está cerrada.
13. No ejecutar `git commit`, `git push` ni `git tag` sin petición explícita; commits firmados.
