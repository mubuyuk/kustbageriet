# Kustbageriet

En molnbaserad lösning för Kustbageriet där kunder kan förbeställa produkter och bageripersonalen kan hämta produktionsrapporter.

Lösningen är byggd med .NET 10, Azure App Service, Azure SQL Database, Azure Functions och en Linux-VM med Nginx.

| Projekt | Innehåll |
|---|---|
| `src/Kustbageriet.Core` | Domänmodeller (`Product`, `Order`, `OrderItem`) |
| `src/Kustbageriet.Infrastructure` | `KustbagerietDbContext`, entitetskonfiguration, migrationer |
| `src/Kustbageriet.Web` | Webbgränssnitt för förbeställningar och Minimal API (`GET /api/products`, `POST /api/orders`) |
| `src/Kustbageriet.Functions` | Isolated worker: `POST /api/production-report` |
| `tests/Kustbageriet.Tests` | Automatiserade tester |
| `database/` | SQL-behörigheter för Managed Identity |
| `infra/` | Bicep-mall för VM-infrastruktur |
| `scripts/` | Provisionering, konfigurering och deployment till Azure |
| `vm/` | Produktionsportal, Nginx och SSH-konfiguration |
| `.github/workflows/` | CI/CD med GitHub Actions |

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

   Exempel på lokal anslutningssträng:

   ```text
   Server=127.0.0.1,1433;Database=Kustbageriet;User Id=sa;Password=<lösenord>;Encrypt=True;TrustServerCertificate=True;
   ```

   `TrustServerCertificate=True` används lokalt eftersom SQL Server-containern använder ett självsignerat certifikat. Inställningen ska inte användas mot Azure SQL.

4. Kopiera `src/Kustbageriet.Functions/local.settings.example.json` till `local.settings.json` och fyll i `ConnectionStrings__Kustbageriet` med samma anslutningssträng. Filen är gitignorerad.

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

Skapa ett idempotent migreringsskript för Azure SQL:

```bash
dotnet ef migrations script --idempotent \
  --project src/Kustbageriet.Infrastructure \
  --startup-project src/Kustbageriet.Web \
  -o artifacts/migrations.sql
```

Skriptet kan köras flera gånger och tillämpar endast migreringar som saknas i `__EFMigrationsHistory`.

`artifacts/` är gitignorerad. Skriptet innehåller ingen anslutningssträng.

## Köra

Bygg, testa och starta webbapplikationen:

```bash
dotnet build
dotnet test
dotnet run --project src/Kustbageriet.Web --launch-profile http
```

Webbapplikationen är tillgänglig på [http://localhost:5062](http://localhost:5062).

Starta Azure Functions i en separat terminal:

```bash
cd src/Kustbageriet.Functions
func start
```

Testa produktionsrapporten:

```bash
curl -X POST http://localhost:7071/api/production-report \
  -H "Content-Type: application/json" \
  -d '{"pickupDate":"2026-12-09"}'
```

Funktionen använder `AuthorizationLevel.Function`. Lokalt kräver `func start` ingen nyckel; i Azure krävs `?code=<function key>` eller headern `x-functions-key`.

## Deployment till Azure

För att driftsätta lösningen i Azure behövs:

- Azure CLI med Bicep.
- Ett Azure-konto med behörighet att skapa och konfigurera resurser i en befintlig resursgrupp.

Kör samtliga kommandon i **Git Bash på Windows** från projektets rot.

Logga in i Azure:

```bash
az login
```

Kontrollera inställningarna för subscription, resursgrupp, region och resursnamn i `scripts/variables.sh`.

Kör sedan följande steg i ordning. Kontrollera att varje steg har slutförts innan du fortsätter.

### 1. Skapa Azure-resurser

Skapar Azure SQL Database, App Service Plan, Web App, Storage Account och Function App.

```bash
bash scripts/01-provision.sh
```

### 2. Konfigurera databasen

Tillämpar databasmigreringar och konfigurerar databasbehörigheter för applikationerna.

```bash
bash scripts/02-configure-database.sh
```

### 3. Publicera webbapplikationen

Bygger och publicerar webbapplikationen till Azure App Service.

```bash
bash scripts/03-deploy-web.sh
```

### 4. Publicera Azure Functions

Bygger och publicerar funktionen som genererar produktionsrapporter.

```bash
bash scripts/04-deploy-function.sh
```

### 5. Skapa produktionsportalen

Skapar en Linux-VM med tillhörande nätverksresurser med Bicep. Nginx, produktionsportalen och SSH-konfigurationen installeras automatiskt med Bash.

Innan skriptet körs behöver SSH-nycklar och SSH Agent förberedas enligt instruktionerna i [Produktionsportal – installation och åtkomst](vm/README.md).

```bash
bash scripts/05-deploy-vm.sh
```

Samma instruktioner beskriver även hur produktionsportalen nås via en SSH-tunnel.

## CI/CD

GitHub Actions används för att automatiskt återställa beroenden, bygga, testa och paketera webbapplikationen.

Pipeline-konfigurationen är även förberedd för manuell deployment till Azure App Service från `main`.

Pipeline-konfigurationen finns i `.github/workflows/ci-cd.yml`.
