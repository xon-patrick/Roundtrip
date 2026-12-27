# Opreste si sterge containerele. Datele raman in volumul bazei de date.
$ErrorActionPreference = 'Stop'
$composeFile = Join-Path $PSScriptRoot 'docker-compose.yml'

docker compose -p roundtrip -f $composeFile down
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host 'Aplicatia a fost oprita. Datele au fost pastrate.'
