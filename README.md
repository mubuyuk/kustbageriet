# Kustbageriet

.NET 10-lösning med Azure SQL Database (EF Core).

| Projekt | Innehåll |
|---|---|
| `src/Kustbageriet.Core` | Domänmodeller (`Product`, `Order`, `OrderItem`) |
| `src/Kustbageriet.Infrastructure` | `KustbagerietDbContext`, entitetskonfiguration, migrationer |
| `src/Kustbageriet.Web` | Minimal API: `GET /api/products`, `POST /api/orders` |
| `src/Kustbageriet.Functions` | Isolated worker: `POST /api/production-report` |
| `tests/Kustbageriet.Tests` | API-tester mot in-memory-repositories (ingen databas) |

## Förutsättningar

- .NET 10 SDK
- Docker
- Azure Functions Core Tools v4 (`func`)
- `dotnet tool restore` (installerar `dotnet-ef` 10.x från `dotnet-tools.json`)

## Lokal miljö

1. Skapa `.env` från mallen och sätt ett starkt SA-lösenord (`.env` är gitignorerad):

   ```bash
   cp .env.example .env
   ```

2. Starta SQL Server och Azurite (båda lyssnar endast på 127.0.0.1):

   ```bash
   docker compose up -d
   ```

3. Lägg anslutningssträngen i User Secrets för Web – aldrig i appsettings:

   ```bash
   dotnet user-secrets set "ConnectionStrings:Kustbageriet" "<lokal anslutningssträng>" \
     --project src/Kustbageriet.Web
   ```

   Lokalt: `Server=127.0.0.1,1433;Database=Kustbageriet;User Id=sa;Password=<lösenord>;Encrypt=True;`
   plus SqlClient-inställningen som litar på serverns certifikat, eftersom containern använder ett
   självsignerat certifikat. Den inställningen hör enbart hemma i User Secrets / `local.settings.json`,
   aldrig i kod, incheckade filer eller mot Azure.

4. Kopiera `src/Kustbageriet.Functions/local.settings.example.json` till `local.settings.json`
   och fyll i `ConnectionStrings__Kustbageriet` med samma sträng. Filen är gitignorerad.

## Migreringar

Migreringar körs aldrig automatiskt vid appstart.

Uppdatera den lokala databasen (läser anslutningssträngen från Webs User Secrets):

```bash
dotnet ef database update \
  --project src/Kustbageriet.Infrastructure \
  --startup-project src/Kustbageriet.Web
```

Ny migrering:

```bash
dotnet ef migrations add <Namn> \
  --project src/Kustbageriet.Infrastructure \
  --startup-project src/Kustbageriet.Web \
  --output-dir Data/Migrations
```

Idempotent skript för Azure SQL (kan köras flera gånger; tillämpar bara migreringar som saknas
i `__EFMigrationsHistory`):

```bash
dotnet ef migrations script --idempotent \
  --project src/Kustbageriet.Infrastructure \
  --startup-project src/Kustbageriet.Web \
  -o artifacts/migrations.sql
```

`artifacts/` är gitignorerad. Skriptet innehåller ingen anslutningssträng.

## Köra

```bash
dotnet build
dotnet test
dotnet run --project src/Kustbageriet.Web --launch-profile http   # http://localhost:5062
cd src/Kustbageriet.Functions && func start                       # http://localhost:7071
```

```bash
curl -X POST http://localhost:7071/api/production-report \
  -H "Content-Type: application/json" -d '{"pickupDate":"2026-12-09"}'
```

Funktionen använder `AuthorizationLevel.Function`. Lokalt kräver `func start` ingen nyckel;
i Azure krävs `?code=<function key>` eller headern `x-functions-key`.
