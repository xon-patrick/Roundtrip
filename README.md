# Roundtrip

Aplicație web pentru cheltuieli comune de vacanță, inspirată de Splitwise. Proiect pentru IS2.

## Ce face aplicația

- Gestionează utilizatori, excursii și participanți.
- Împarte o cheltuială egal, pe sume exacte sau pe procente.
- Planifică evenimente de grup cu dată, loc și cost estimat.
- Calculează soldurile, propune plăți care sting datoriile și păstrează istoricul lor.

Nu are login și folosește o singură monedă per excursie. Este făcută cu ASP.NET Core MVC (.NET 10), EF Core și PostgreSQL.

Comenzile de mai jos se rulează din rădăcina repo-ului.

## Pornire cu Docker

Trebuie Docker Desktop (sau Docker Engine cu Compose) pornit.

PowerShell:

```powershell
./deploy/start.ps1
```

Bash:

```bash
bash deploy/start.sh
```

Aplicația se deschide la <http://localhost:8080>.

Pe Windows, politica implicită blochează scripturile PowerShell. Se rulează așa:

```powershell
powershell -ExecutionPolicy Bypass -File deploy/start.ps1
```

La fel pentru `stop.ps1` și `reset.ps1`.

Oprire (datele se păstrează): `./deploy/stop.ps1` sau `bash deploy/stop.sh`.

## Pornire locală

Trebuie .NET SDK 10. În Docker rulează doar baza de date.

```bash
docker compose -p roundtrip -f deploy/docker-compose.yml up -d --wait webapp-db
dotnet run --project WebApp
```

Aplicația se deschide la <http://localhost:5296>. Migrațiile se aplică automat la pornire.

## Teste

```bash
dotnet test
```

Testele folosesc SQLite în memorie, deci nu au nevoie de Docker sau PostgreSQL.

## Resetarea datelor

Scriptul oprește containerele și șterge definitiv baza de date. Cere confirmare: trebuie scris `DA`.

```powershell
./deploy/reset.ps1
```

```bash
bash deploy/reset.sh
```

## Documentație

- [Povești de utilizator](docs/user-stories.md)
- [Backlog](docs/backlog.md)
- [Arhitectură și SOLID](docs/architecture.md)
- [Baza de date](docs/database.md)
