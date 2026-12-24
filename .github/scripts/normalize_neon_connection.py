#!/usr/bin/env python3
"""Convierte una URL de conexión de Neon al formato key=value que entiende Npgsql."""

from __future__ import annotations

import os
import re
import sys
from urllib.parse import parse_qs, unquote, urlparse


def normalize_neon_connection_string(value: str) -> str:
    raw = value.strip()
    if len(raw) >= 2 and raw[0] == raw[-1] and raw[0] in ("'", '"', "`"):
        raw = raw[1:-1].strip()

    if not raw:
        raise ValueError("La cadena de conexión de Neon está vacía.")

    if not raw.lower().startswith(("postgres://", "postgresql://")):
        if "://" not in raw and "=" in raw:
            return raw

        match = re.search(r"postgres(?:ql)?://\S+", raw, re.IGNORECASE)
        if not match:
            raise ValueError(
                "NEON_CONNECTION_STRING debe ser una URL postgresql:// o una cadena key=value."
            )

        raw = match.group(0).rstrip("'\"`")

    parsed = urlparse(raw)
    if not parsed.hostname or not parsed.username:
        raise ValueError("La URL de Neon debe incluir host y usuario.")

    query = parse_qs(parsed.query)
    sslmode = query.get("sslmode", ["require"])[0]
    parts = [
        f"Host={parsed.hostname}",
        f"Port={parsed.port or 5432}",
        f"Database={unquote(parsed.path.lstrip('/'))}",
        f"Username={unquote(parsed.username)}",
        f"Password={unquote(parsed.password or '')}",
        f"SSL Mode={sslmode}",
    ]

    channel_binding = query.get("channel_binding", [None])[0]
    if channel_binding:
        parts.append(f"Channel Binding={channel_binding}")

    options = query.get("options", [None])[0]
    if options:
        parts.append(f"Options={unquote(options)}")

    return ";".join(parts)


def main() -> int:
    value = os.environ.get("NEON_CONNECTION_STRING", "")
    if not value.strip():
        print("Falta NEON_CONNECTION_STRING.", file=sys.stderr)
        return 1

    try:
        normalized = normalize_neon_connection_string(value)
    except ValueError as exception:
        print(str(exception), file=sys.stderr)
        return 1

    print(
        "Neon connection string format: "
        + ("key-value" if normalized is value.strip() else "postgres-url"),
        file=sys.stderr,
    )
    print(normalized)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
