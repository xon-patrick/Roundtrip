# Construieste imaginea aplicatiei si porneste containerele in fundal.
$ErrorActionPreference = 'Stop'
$composeFile = Join-Path $PSScriptRoot 'docker-compose.yml'

docker compose -p roundtrip -f $composeFile up --build -d
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host 'Aplicatia a pornit: http://localhost:8080'
