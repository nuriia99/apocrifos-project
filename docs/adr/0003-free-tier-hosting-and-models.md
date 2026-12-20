# ADR 0003 — Free tier: proveedor de IA intercambiable, embeddings locales y Azure Container Apps

- Estado: Aceptada
- Fecha: 2026-12-03

> **Revisión 2026-12-12:** el proveedor por defecto pasa de GitHub Models a Google AI
> Studio (Gemini 3.5 Flash Lite) por disponibilidad del free tier. La decisión de fondo
> —proveedor intercambiable vía `IChatClient` y configuración— no cambia.

## Contexto

El presupuesto objetivo es **0 €/mes**. El proyecto es personal, sin usuarios que atender,
pero debe pasar por un despliegue real: CI, CD, observabilidad y un modelo de IA.

Los proveedores de IA y los planes gratuitos cambian; el código no debe quedar atado a uno.

## Decisión

- **Modelo principal: Google AI Studio** (Gemini 3.5 Flash Lite) a través de
  `Microsoft.Extensions.AI` (`IChatClient`). El proveedor se cambia por configuración;
  GitHub Models/Groq quedan como reserva ante un 429. Azure OpenAI es una opción de pago,
  fuera del camino crítico.
- **Embeddings locales** con ElBruno.LocalEmbeddings + EmbeddingGemma (ONNX en proceso,
  multilingüe). El canon no sale de la máquina y no hay coste por API.
- **Postgres 17 + pgvector**: contenedor local con Docker Compose; Neon free en dev/prod.
  El contenedor local usa el puerto 5433 para no chocar con un Postgres de 5432.
- **Hosting: Azure Container Apps** con scale-to-zero, GHCR público y Log Analytics free
  (5 GB/mes). Sin ACR, sin Kubernetes, sin microservicios.
- **CI/CD: GitHub Actions** con OIDC a Azure; sin secretos estáticos. La imagen se publica
  en GHCR y se despliega tras un CI verde en `main`.
- Local sin Aspire: Docker Compose para Postgres y OpenTelemetry configurado en la API.

## Consecuencias

- Límite de peticiones en Google AI Studio; los evals cachean respuestas y el proveedor
  es intercambiable.
- Cold start al salir de scale-to-zero; aceptable para un juego de un jugador.
- Regiones y cuotas del free tier pueden cambiar; la infraestructura es reemplazable.
- El coste se mantiene en 0 € mientras se respeten los free tiers; hay que vigilar la
  factura y las alertas de presupuesto.

## Alternativas descartadas

- **Azure OpenAI desde el día 1**: coste por partida y dependencia de un proveedor.
- **Embeddings por API**: coste y salida del canon de la máquina.
- **ACR + AKS**: más piezas y coste; no aportan al objetivo.
- **.NET Aspire**: buena herramienta, pero añade dos proyectos y magia que no necesitamos
  para un solo servicio y un Postgres.
- **GHCR privado con PAT**: obliga a gestionar credenciales de pull; el paquete público es
  suficiente y no contiene secretos.
