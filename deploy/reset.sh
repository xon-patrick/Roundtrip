#!/usr/bin/env bash
# Opreste containerele si sterge volumul bazei de date, dupa confirmare.
set -euo pipefail
compose_file="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/docker-compose.yml"

echo "ATENTIE: toate datele aplicatiei vor fi sterse definitiv."
answer=""
IFS= read -r -p "Scrie DA pentru a continua: " answer || true
if [[ "$answer" != "DA" ]]; then
    echo "Anulat. Nu s-a modificat nimic."
    exit 0
fi

docker compose -p roundtrip -f "$compose_file" down -v

echo "Aplicatia a fost oprita si datele au fost sterse."
