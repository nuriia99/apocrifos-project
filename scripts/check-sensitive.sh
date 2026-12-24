#!/usr/bin/env bash
set -euo pipefail

blocked_ext='\.(pdf|db|sqlite|sqlite3|pfx|p12|pem|key|crt|cer|der|env|bak|backup|log|csv|xls|xlsx|zip|7z|rar|dll|exe|so|dylib|bin|nupkg|png|jpg|jpeg|gif|webp|bmp|tiff)$'
blocked_path='^(data|Data|pdfs|PDFs|backups|Backups|exports|Exports|logs|Logs|secrets|\.ssh)/'
blocked_name='(^|/)(\.env(\..*)?|secrets\.json|appsettings\..*\.local\.json)$'

fail=0
mapfile -d '' files < <(git ls-files -z)

for file in "${files[@]}"; do
    if [[ "$file" =~ $blocked_ext ]]; then
        echo "::error file=$file::Extension sensible bloqueada: no se permite versionar este tipo de archivo."
        fail=1
        continue
    fi

    if [[ "$file" =~ $blocked_path ]]; then
        echo "::error file=$file::Ruta sensible bloqueada: los datos de usuario no se versionan."
        fail=1
        continue
    fi

    if [[ "$file" =~ $blocked_name && "$file" != *".env.example" ]]; then
        echo "::error file=$file::Archivo de secretos/configuracion local bloqueado."
        fail=1
        continue
    fi

    if [[ ! -f "$file" ]]; then
        continue
    fi

    check_pattern() {
        local label="$1"
        local pattern="$2"
        local insensitive="$3"
        local lines

        if [[ "$insensitive" == "1" ]]; then
            lines=$(grep -I -n -i -E -- "$pattern" "$file" 2>/dev/null | cut -d: -f1 || true)
        else
            lines=$(grep -I -n -E -- "$pattern" "$file" 2>/dev/null | cut -d: -f1 || true)
        fi

        if [[ -n "$lines" ]]; then
            echo "::error file=$file::Contenido potencialmente sensible ($label) en lineas: $(echo "$lines" | tr '\n' ' ')"
            fail=1
        fi
    }

    check_pattern "clave privada" '-----BEGIN ([A-Z0-9 ]+ )?PRIVATE KEY-----' 0
    check_pattern "token GitHub" 'gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}' 0
    check_pattern "token API" 'AIza[0-9A-Za-z_-]{30,}|xox[baprs]-[A-Za-z0-9-]{10,}|sk-[A-Za-z0-9]{20,}|AKIA[0-9A-Z]{16}' 0
    check_pattern "contrasena embebida" '(password|passwd|pwd)[[:space:]]*[=:][[:space:]]*["'"'"'][^"'"'"']{4,}["'"'"']' 1
    check_pattern "cadena de conexion" '(Data Source|Server)=[^;]+;.*(Password|Pwd)=' 1
    check_pattern "ruta absoluta Windows" '[A-Za-z]:\\' 0
    check_pattern "ruta absoluta Unix" '[/]c[/]Users[/]|[/]home[/][^/ ]+/' 0
    check_pattern "IBAN" 'ES[0-9]{2}[[:space:]]?([0-9]{4}[[:space:]]?){5}' 0
done

if [[ "$fail" -ne 0 ]]; then
    echo "Mini auditoria de datos sensibles: revisar los archivos marcados."
    exit 1
fi

echo "Mini auditoria de datos sensibles correcta: ${#files[@]} archivos revisados."
