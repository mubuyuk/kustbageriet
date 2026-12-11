#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$SCRIPT_DIR/variables.sh"

cd "$SCRIPT_DIR/.."

echo "Publishing Web App..."

rm -rf artifacts/web
rm -f artifacts/web.zip

dotnet publish src/Kustbageriet.Web/Kustbageriet.Web.csproj \
    --configuration Release \
    --output ./artifacts/web

echo "Creating deployment package..."

(
    cd artifacts/web
    zip -r ../web.zip .
)

echo "Deploying Web App: $APP_NAME"

az webapp deploy \
    --resource-group "$RESOURCE_GROUP" \
    --name "$APP_NAME" \
    --src-path artifacts/web.zip \
    --type zip \
    --clean true

echo "OK: Web App deployed."