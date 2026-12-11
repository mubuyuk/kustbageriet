#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$SCRIPT_DIR/variables.sh"

cd "$SCRIPT_DIR/.."

echo "Applying database migrations: $SQL_DATABASE_NAME"

export ConnectionStrings__Kustbageriet="Server=tcp:${SQL_SERVER_NAME}.database.windows.net,1433;Database=${SQL_DATABASE_NAME};Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;"

dotnet ef database update \
    --project src/Kustbageriet.Infrastructure \
    --startup-project src/Kustbageriet.Web

echo "OK: Database migrations applied."