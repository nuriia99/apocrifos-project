#!/usr/bin/env bash
set -euo pipefail

# Revisa codigo, scripts y configuracion en busca de patrones tipicos de puerta trasera.
# No imprime el contenido que coincide: solo archivo, etiqueta y lineas.

fail=0
mapfile -d '' files < <(git ls-files -z)

matches_line() {
    local line="$1"
    local pattern="$2"
    printf '%s\n' "$line" | grep -Eq -- "$pattern"
}

# Excepciones estrechas y revisadas para APIs legítimas del proyecto.
# Cada regla solo perdona lineas concretas del archivo indicado; cualquier otro
# uso del mismo patrón sigue haciendo fallar la auditoría.
is_allowed_exception() {
    local label="$1"
    local file="$2"
    local line_number="$3"
    local line

    line="$(sed -n "${line_number}p" -- "$file")"
    line="${line%$'\r'}"

    case "$label|$file" in
        # Instrumentacion de OpenTelemetry, no un cliente HTTP saliente.
        "cliente/servidor de red|src/1.Presentation/Apocrifo.Presentation.WebApi/Extensions/OpenTelemetryExtensions.cs")
            matches_line "$line" '^[[:space:]]*\.AddHttp[C]lientInstrumentation\(\);$' && return 0
            ;;
        # Composition root y cliente del puerto HTTP de la WebApp hacia la API propia.
        "cliente/servidor de red|src/1.Presentation/Apocrifo.Presentation.WebApp/Program.cs")
            matches_line "$line" '^[[:space:]]*var handler = new Http[C]lientHandler$' && return 0
            matches_line "$line" '^[[:space:]]*return new Http[C]lient\(handler\)$' && return 0
            ;;
        "cliente/servidor de red|src/1.Presentation/Apocrifo.Presentation.WebApp/Services/GameApiClient.cs")
            matches_line "$line" '^[[:space:]]*public sealed class GameApiClient\(Http[C]lient httpClient\)$' && return 0
            ;;
        # Token de sesión: bytes aleatorios codificados en base64 URL-safe, no ofuscación.
        "base64/encoded|src/2.Application/Apocrifo.Application.Impl/SessionTokenService.cs")
            matches_line "$line" '^[[:space:]]*return Convert\.To[B]ase64String\(bytes\)$' && return 0
            ;;
        # Tests de humo: cargan ensamblados del propio proyecto por nombre fijo.
        "carga dinamica .NET|tests/Apocrifo.Application.Tests/AssemblySmokeTests.cs"|\
        "carga dinamica .NET|tests/Apocrifo.Domain.Tests/AssemblySmokeTests.cs"|\
        "carga dinamica .NET|tests/Apocrifo.Infrastructure.Tests/AssemblySmokeTests.cs"|\
        "carga dinamica .NET|tests/Apocrifo.XCutting.Tests/AssemblySmokeTests.cs")
            matches_line "$line" '^[[:space:]]*Assembly assembly = Assembly\.Load\("Apocrifo\.(Application\.Impl|Domain|Infrastructure\.Impl|XCutting)"\);$' && return 0
            ;;
        # Test de arquitectura: carga los ensamblados de cada capa por nombre fijo.
        "carga dinamica .NET|tests/Apocrifo.Architecture.Tests/LayerDependencyTests.cs")
            matches_line "$line" '^[[:space:]]*return Assembly\.Load\(new AssemblyName\(name\)\);$' && return 0
            ;;
        # Tests con handlers falsos y transporte del SDK de IA; no abren red real.
        "cliente/servidor de red|tests/Apocrifo.Infrastructure.Tests/ChatClientGameMasterTests.cs")
            matches_line "$line" '^[[:space:]]*using var httpClient = new Http[C]lient\(handler\);$' && return 0
            matches_line "$line" '^[[:space:]]*using var (primaryHttp|fallbackHttp) = new Http[C]lient\((primaryHandler|fallbackHandler)\);$' && return 0
            matches_line "$line" '^[[:space:]]*private static IChatClient CreateOpenAiChatClient\(Http[C]lient httpClient, string model\)$' && return 0
            matches_line "$line" '^[[:space:]]*Transport = new Http[C]lientPipelineTransport\(httpClient\),$' && return 0
            ;;
        "cliente/servidor de red|tests/Apocrifo.Presentation.Tests/ApiTestHarness.cs")
            matches_line "$line" '^[[:space:]]*var httpClient = new Http[C]lient\(new StubHttpMessageHandler\(handler\)\)$' && return 0
            ;;
    esac

    return 1
}

for file in "${files[@]}"; do
    case "$file" in
        *.cs|*.csproj|*.props|*.targets|*.json|*.jsonc|*.yml|*.yaml|*.ps1|*.psm1|*.sh|*.cmd|*.bat|*.js|*.ts|*.py|*.sql|*.xml|*.config|*.razor|*.cshtml|*.html)
            ;;
        *)
            continue
            ;;
    esac

    if [[ ! -f "$file" ]]; then
        continue
    fi

    check_pattern() {
        local label="$1"
        local pattern="$2"
        local insensitive="$3"
        local raw
        local match
        local line_number
        local lines=""

        if [[ "$insensitive" == "1" ]]; then
            raw=$(grep -I -n -i -E -- "$pattern" "$file" 2>/dev/null || true)
        else
            raw=$(grep -I -n -E -- "$pattern" "$file" 2>/dev/null || true)
        fi

        if [[ -z "$raw" ]]; then
            return 0
        fi

        while IFS= read -r match; do
            line_number="${match%%:*}"
            if is_allowed_exception "$label" "$file" "$line_number"; then
                continue
            fi
            lines+="${line_number} "
        done <<< "$raw"

        if [[ -n "$lines" ]]; then
            echo "::error file=$file::Patron de riesgo ($label) en lineas: ${lines% }"
            fail=1
        fi
    }

    # Ejecucion de shell y descargas
    check_pattern "shell cmd" 'cm[d](\.exe)?[[:space:]]+/[cC]' 0
    check_pattern "shell PS" 'power[s]hell(\.exe)?|pw[s]h(\.exe)?' 0
    check_pattern "shell Unix" 'ba[s]h[[:space:]]+-[cC]|s[h][[:space:]]+-[cC]' 0
    check_pattern "ejecucion dinamica" 'Invoke-[E]xpression|I[E]X[[:space:]]*\(' 0
    check_pattern "descarga" 'Invoke-[W]ebRequest|Download[S]tring|Download[F]ile|Start-[B]itsTransfer' 0
    check_pattern "binario de descarga/ejecucion" 'cert[u]til|bits[a]dmin|ms[h]ta|w[s]cript|c[s]cript|reg[s]vr32|rund[l]l32' 0
    check_pattern "shell Python/JS" 'subproce[s]s|os\.s[y]stem|os\.p[o]pen|child_proce[s]s' 0

    # Carga dinamica, nativos y procesos
    check_pattern "carga dinamica .NET" 'Assembly\.L[o]ad|AssemblyLoad[C]ontext|C[S]harpScript|Reflection\.E[m]it|Dynamic[M]ethod' 0
    check_pattern "codigo nativo" 'Marshal\.GetDelegateFor[F]unctionPointer|Native[L]ibrary\.Load|D[l]lImport|Library[I]mport' 0
    check_pattern "proceso externo" 'Pro[c]ess\.Start|ProcessStart[I]nfo' 0
    check_pattern "codigo unsafe" 'unsafe[[:space:]]*\{|Allow[U]nsafeBlocks' 0

    # Red no justificada
    check_pattern "cliente/servidor de red" 'Http[C]lient|Web[C]lient|HttpWeb[R]equest|Web[R]equest|Tcp[C]lient|Tcp[L]istener|Udp[C]lient|Http[L]istener|Web[S]ocket|Smtp[C]lient' 0
    check_pattern "socket directo" 'Sock[e]t[[:space:]]*\(' 0
    check_pattern "named pipe" 'NamedPipe[S]erverStream|NamedPipe[C]lientStream' 0

    # Persistencia y autoarranque
    check_pattern "persistencia/autostart" 'sch[t]asks|Register-[S]cheduledTask|New-[S]ervice|Current[V]ersion\\\\Run|sc(\.exe)?[[:space:]]+create' 0

    # Ofuscacion
    check_pattern "base64/encoded" 'From[B]ase64String|Encoded[C]ommand|To[B]ase64String' 0
    check_pattern "eval/exec" 'e[v]al[[:space:]]*\(|e[x]ec[[:space:]]*\(' 0
done

if [[ "$fail" -ne 0 ]]; then
    echo "Mini auditoria de puertas traseras: revisar los archivos marcados y justificar cualquier excepcion en un PR revisado."
    exit 1
fi

echo "Mini auditoria de puertas traseras: no se detectan patrones de riesgo conocidos."
