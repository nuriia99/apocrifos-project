# ADR 0001 — Clean Architecture pragmática con regla de dependencias verificable

- Estado: Aceptada
- Fecha: 2026-12-03

## Contexto

Apócrifo mezcla reglas de juego deterministas con un LLM que improvisa. El proyecto es
personal, avanza a 2-3 h/semana y necesita una estructura que permita cambiar la
presentación, la persistencia o el proveedor de IA sin tocar el dominio.

La alternativa de una sola capa o de carpetas por tecnología haría fácil empezar, pero
difícil demostrar que el LLM no está decidiendo las reglas del juego.

## Decisión

- Capas: `Domain` ← `Application.Contracts` ← `Application.Impl`; `Infrastructure.Impl`
  implementa los puertos; `Presentation.WebApi` compone; `XCutting` es transversal.
- `Domain` no conoce EF Core, HTTP ni IA. Las interfaces de repositorio viven en
  `Domain/RepositoryContracts`.
- `Application.Contracts` declara puertos y DTOs de aplicación; `Application.Impl` contiene
  los casos de uso y devuelve `OperationResult`.
- `Infrastructure.Impl` contiene EF Core, pgvector, `IChatClient` y repositorios. No
  referencia Presentation.
- `Presentation.WebApi` usa controllers MVC y Razor views, no minimal APIs. El HTML vive en
  vistas, no en C#. La composición del host vive en `Extensions/` y `Program.cs` solo
  compone.
- Los errores esperables se transportan en `OperationResult` y se traducen a
  `ProblemDetails` en un filtro global de Presentation.
- La regla de dependencias se verifica con `NetArchTest` en
  `Apocrifo.Architecture.Tests`. Si `Domain` referencia infraestructura, el build falla.
- Tests: un proyecto por capa más Architecture.Tests; xUnit v3 + FluentAssertions 7.x; sin
  tests de integración.

## Consecuencias

- Más proyectos y ficheros que una solución de una sola capa.
- El dominio queda aislado y testeable sin red, BD ni LLM.
- Cambiar de proveedor de IA o de presentación no obliga a reescribir reglas.
- La regla de dependencias deja de depender de la disciplina: CI la comprueba.

## Alternativas descartadas

- **Una sola capa con carpetas por tecnología**: rápida al principio, imposible de verificar.
- **Minimal APIs**: menos ceremonia, pero mezcla composición, endpoints y contenido en
  `Program.cs`.
- **CQRS/MediatR**: no hay dos modelos de lectura que lo justifiquen; añade ceremonia y una
  dependencia prohibida.
- **Tests de integración con Testcontainers**: el proyecto prioriza unitarios y arch tests;
  la integración real se valida en Docker/Azure.
