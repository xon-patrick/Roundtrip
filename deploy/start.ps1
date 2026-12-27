# Construieste imaginea aplicatiei si porneste containerele in fundal.
$ErrorActionPreference = 'Stop'
$composeFile = Join-Path $PSScriptRoot 'docker-compose.yml'

docker compose -p roundtrip -f $composeFile up --build -d
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host 'Containerele au pornit: http://localhost:8080 (aplicatia poate avea nevoie de cateva secunde).'
Write-Host "Loguri: docker compose -p roundtrip -f `"$composeFile`" logs webapp-service"
