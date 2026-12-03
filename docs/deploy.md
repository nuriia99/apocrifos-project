# Despliegue en Azure

Infraestructura de desarrollo de Apócrifo en Azure Container Apps, con autenticación
OIDC desde GitHub Actions (sin secretos estáticos).

## Recursos

| Recurso | Nombre | Región |
|---|---|---|
| Resource group | `rg-apocrifo-dev` | West Europe |
| Log Analytics | `log-apocrifo-dev` | North Europe |
| Container Apps environment | `cae-apocrifo-dev` | North Europe |
| Container app | `ca-apocrifo-dev` | North Europe (se crea en F0c-2b) |

West Europe rechazó la creación de Log Analytics para esta suscripción por ser cuenta
nueva. Por eso el workspace y el entorno están en North Europe; el resource group sigue
en West Europe.

## Requisitos

- Azure CLI con sesión iniciada: `az login`.
- Permisos de **Owner** en la suscripción.
- GitHub CLI autenticado: `gh auth status`.
- La extensión `containerapp` de Azure CLI.

## 1. Resource group y Log Analytics

```bash
az group create \
  --name rg-apocrifo-dev \
  --location westeurope \
  --tags project=apocrifo environment=dev

az monitor log-analytics workspace create \
  --resource-group rg-apocrifo-dev \
  --workspace-name log-apocrifo-dev \
  --location northeurope \
  --tags project=apocrifo environment=dev
```

## 2. Entorno de Container Apps

```bash
WORKSPACE_ID=$(az monitor log-analytics workspace show \
  -g rg-apocrifo-dev -n log-apocrifo-dev --query customerId -o tsv)

WORKSPACE_KEY=$(az monitor log-analytics workspace get-shared-keys \
  -g rg-apocrifo-dev -n log-apocrifo-dev --query primarySharedKey -o tsv)

az containerapp env create \
  --name cae-apocrifo-dev \
  --resource-group rg-apocrifo-dev \
  --location northeurope \
  --logs-destination log-analytics \
  --logs-workspace-id "$WORKSPACE_ID" \
  --logs-workspace-key "$WORKSPACE_KEY" \
  --tags project=apocrifo environment=dev
```

Comprobación:

```bash
az containerapp env show \
  -g rg-apocrifo-dev -n cae-apocrifo-dev \
  --query "properties.provisioningState" -o tsv
```

Debe devolver `Succeeded`.

## 3. OIDC para GitHub Actions

```bash
APP_ID=$(az ad app create \
  --display-name apocrifo-cd \
  --query appId -o tsv)

az ad sp create --id "$APP_ID"

az ad app federated-credential create \
  --id "$APP_ID" \
  --parameters '{
    "name": "github-main",
    "issuer": "https://token.actions.githubusercontent.com",
    "subject": "repo:nuriia99/apocrifos-project:ref:refs/heads/main",
    "audiences": ["api://AzureADTokenExchange"]
  }'
```

> GitHub puede presentar un subject **inmutable** con IDs:
> `repo:<owner>@<owner-id>/<repo>@<repo-id>:ref:refs/heads/main`.
> Si Azure devuelve `AADSTS700213`, añade una federated credential con el subject exacto
> que aparezca en el error. El subject sin IDs sigue funcionando en repos sin IDs
> inmutables.

El subject está limitado a la rama `main`: un PR no puede desplegar.

## 4. Permiso del service principal

El service principal solo necesita `Contributor` sobre el resource group:

```bash
SP_ID=$(az ad sp list --display-name apocrifo-cd --query "[0].id" -o tsv)
RG_ID=$(az group show -n rg-apocrifo-dev --query id -o tsv)

az role assignment create \
  --assignee-object-id "$SP_ID" \
  --assignee-principal-type ServicePrincipal \
  --role Contributor \
  --scope "$RG_ID"
```

Si `az role assignment` devuelve `MissingSubscription` (ocurre con algunas versiones del
CLI), usa la API REST directamente:

```bash
SUBSCRIPTION_ID=$(az account show --query id -o tsv)
ASSIGNMENT_ID=$(powershell.exe -NoProfile -Command "[guid]::NewGuid().ToString()" | tr -d '\r')

BODY="{\"properties\":{\"roleDefinitionId\":\"/subscriptions/$SUBSCRIPTION_ID/providers/Microsoft.Authorization/roleDefinitions/b24988ac-6180-42a0-ab88-20f7382dd24c\",\"principalId\":\"$SP_ID\",\"principalType\":\"ServicePrincipal\"}}"

az rest --method put \
  --url "https://management.azure.com/subscriptions/$SUBSCRIPTION_ID/resourceGroups/rg-apocrifo-dev/providers/Microsoft.Authorization/roleAssignments/$ASSIGNMENT_ID?api-version=2022-04-01" \
  --body "$BODY"
```

## 5. Secrets y variables de GitHub

```bash
TENANT_ID=$(az account show --query tenantId -o tsv)
SUBSCRIPTION_ID=$(az account show --query id -o tsv)

gh secret set AZURE_CLIENT_ID --body "$APP_ID"
gh secret set AZURE_TENANT_ID --body "$TENANT_ID"
gh secret set AZURE_SUBSCRIPTION_ID --body "$SUBSCRIPTION_ID"

gh variable set AZURE_RESOURCE_GROUP --body "rg-apocrifo-dev"
gh variable set AZURE_CONTAINER_APP --body "ca-apocrifo-dev"
gh variable set AZURE_CONTAINER_APPS_ENV --body "cae-apocrifo-dev"
```

Verificación (no muestra valores):

```bash
gh secret list
gh variable list
```

## 6. GHCR público

El workflow de CD publica la imagen en `ghcr.io/nuriia99/apocrifos-project`. El paquete
debe ser **público** para que Container Apps lo descargue sin credenciales:

1. GitHub → Packages → `apocrifos-project` → Package settings.
2. Change visibility → Public.

Si se prefiere mantenerlo privado, habría que configurar registry credentials en
Container Apps; el plan es público.

## 7. Primer despliegue (F0c-2b)

El workflow [`.github/workflows/cd.yml`](../.github/workflows/cd.yml) se dispara cuando `ci`
termina en verde en `main`. Construye y sube la imagen, intenta poner el paquete GHCR
público y actualiza/crea la container app. También se puede relanzar a mano desde
Actions → `cd` → Run workflow.

Comandos equivalentes para hacerlo a mano:

```bash
az containerapp up \
  --name ca-apocrifo-dev \
  --resource-group rg-apocrifo-dev \
  --environment cae-apocrifo-dev \
  --image "ghcr.io/nuriia99/apocrifos-project:<sha>" \
  --target-port 8080 \
  --ingress external
```

Después se fija el escalado:

```bash
az containerapp update \
  --name ca-apocrifo-dev \
  --resource-group rg-apocrifo-dev \
  --min-replicas 0 \
  --max-replicas 1
```

FQDN:

```bash
az containerapp show \
  -g rg-apocrifo-dev -n ca-apocrifo-dev \
  --query "properties.configuration.ingress.fqdn" -o tsv
```

Sin Neon configurado, `/health` responde `200 Degraded`; es el comportamiento esperado.
Cuando haya cadena de Postgres:

```bash
az containerapp secret set \
  --name ca-apocrifo-dev \
  --resource-group rg-apocrifo-dev \
  --secrets connectionstrings-default="Host=...;Port=5432;Database=...;Username=...;Password=...;SSL Mode=Require"

az containerapp update \
  --name ca-apocrifo-dev \
  --resource-group rg-apocrifo-dev \
  --set-env-vars ConnectionStrings__Default=secretref:connectionstrings-default
```

## Estado actual

- App: https://ca-apocrifo-dev.ambitiousgrass-2dffc4b2.northeurope.azurecontainerapps.io
- `/health`: `200 Degraded` hasta configurar Neon.
- `min-replicas: 0`, `max-replicas: 1`.

## Troubleshooting

- **`AADSTS700213`**: el subject OIDC no coincide. Copia el subject exacto del error y
  crea una federated credential con él.
- **`MissingSubscription` en `az role assignment`**: usa el bloque `az rest` de la
  sección 4.
- **Container App no arranca la imagen**: comprueba que el paquete GHCR es público o
  configura registry credentials y relanza `cd`.

## Coste

- Container Apps: free grant de 180k vCPU-s/mes y 2M peticiones, con scale-to-zero.
- Log Analytics: 5 GB/mes gratis; por encima, se factura.
- GHCR público: gratis.
- Neon free: pendiente para F1b.

Crear una alerta de presupuesto en Azure Portal (Cost Management + Billing) para avisar
si se sale del free tier.

## Limpieza

Para borrar todo el entorno de desarrollo:

```bash
az group delete --name rg-apocrifo-dev --yes --no-wait
```
