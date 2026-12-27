# Opreste containerele si sterge volumul bazei de date, dupa confirmare.
$ErrorActionPreference = 'Stop'
$composeFile = Join-Path $PSScriptRoot 'docker-compose.yml'

Write-Host 'ATENTIE: toate datele aplicatiei vor fi sterse definitiv.'
$answer = Read-Host 'Scrie DA pentru a continua'
if ($answer -cne 'DA') {
    Write-Host 'Anulat. Nu s-a modificat nimic.'
    exit 0
}

docker compose -p roundtrip -f $composeFile down -v
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host 'Aplicatia a fost oprita si datele au fost sterse.'
