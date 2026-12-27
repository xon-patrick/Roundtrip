#!/usr/bin/env bash
# Construieste imaginea aplicatiei si porneste containerele in fundal.
set -euo pipefail
compose_file="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/docker-compose.yml"

docker compose -p roundtrip -f "$compose_file" up --build -d

echo "Aplicatia a pornit: http://localhost:8080"
