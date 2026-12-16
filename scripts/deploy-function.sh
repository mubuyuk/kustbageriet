#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$SCRIPT_DIR/variables.sh"

cd "$SCRIPT_DIR/../src/Kustbageriet.Functions"

# Verify Function App exists
echo "Checking Function App: $FUNCTION_APP_NAME"

az functionapp show \
    --resource-group "$RESOURCE_GROUP" \
    --name "$FUNCTION_APP_NAME" \
    --output none

echo "OK: Function App found."

# Deploy Function App
echo "Deploying Function App: $FUNCTION_APP_NAME"

func azure functionapp publish "$FUNCTION_APP_NAME"

echo "OK: Function App deployed."