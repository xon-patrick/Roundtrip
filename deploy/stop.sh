#!/usr/bin/env bash
# Opreste si sterge containerele. Datele raman in volumul bazei de date.
set -euo pipefail
compose_file="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/docker-compose.yml"

docker compose -p roundtrip -f "$compose_file" down

echo "Aplicatia a fost oprita. Datele au fost pastrate."
