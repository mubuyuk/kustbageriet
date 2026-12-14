#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

source "$SCRIPT_DIR/variables.sh"

echo "Starting Azure preflight checks..."

# Check Azure CLI
if ! command -v az >/dev/null 2>&1; then
    echo "ERROR: Azure CLI is not installed." >&2
    exit 1
fi

echo "OK: Azure CLI is installed."

# Check Azure authentication
if ! az account show >/dev/null 2>&1; then
    echo "ERROR: Not logged in to Azure. Run az login." >&2
    exit 1
fi

echo "OK: Azure authentication."


# Validate active subscription
ACTIVE_SUBSCRIPTION="$(az account show --query name --output tsv)"
SUBSCRIPTION_STATE="$(az account show --query state --output tsv)"

if [[ "$ACTIVE_SUBSCRIPTION" != "$SUBSCRIPTION_NAME" ]]; then
    echo "ERROR: Wrong Azure subscription." >&2
    exit 1
fi

if [[ "$SUBSCRIPTION_STATE" != "Enabled" ]]; then
    echo "ERROR: Azure subscription is not enabled." >&2
    exit 1
fi

echo "OK: Subscription: $ACTIVE_SUBSCRIPTION"

# Check resource group
RG_EXISTS="$(az group exists --name "$RESOURCE_GROUP")"

if [[ "$RG_EXISTS" != "true" ]]; then
    echo "ERROR: Resource group does not exist." >&2
    exit 1
fi

echo "OK: Resource group: $RESOURCE_GROUP"

# Check existing resources
RESOURCE_COUNT="$(az resource list \
    --resource-group "$RESOURCE_GROUP" \
    --query 'length(@)' \
    --output tsv)"

if [[ "$RESOURCE_COUNT" != "0" ]]; then
    echo "ERROR: Resource group is not empty." >&2
    exit 1
fi

echo "OK: Resource group is empty."

# Check Storage Account name availability
STORAGE_AVAILABLE="$(az storage account check-name \
    --name "$FUNCTION_STORAGE_NAME" \
    --query nameAvailable \
    --output tsv | tr -d '\r')"

if [[ "${STORAGE_AVAILABLE,,}" != "true" ]]; then
    echo "ERROR: Storage account name unavailable: $FUNCTION_STORAGE_NAME" >&2
    exit 1
fi

echo "OK: Storage account name available."

# Check Flex Consumption runtime availability
FUNCTION_VERSIONS="$(az functionapp list-flexconsumption-runtimes \
    --location "$LOCATION" \
    --runtime "$FUNCTION_RUNTIME" \
    --query '[].version' \
    --output tsv | tr -d '\r')"

if ! grep -Fxq "$FUNCTION_VERSION" <<< "$FUNCTION_VERSIONS"; then
    echo "ERROR: $FUNCTION_RUNTIME $FUNCTION_VERSION unavailable in $LOCATION." >&2
    exit 1
fi

echo "OK: Flex Consumption runtime available."
