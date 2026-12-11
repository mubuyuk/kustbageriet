#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

source "$SCRIPT_DIR/variables.sh"

# Run preflight checks
bash "$SCRIPT_DIR/preflight.sh"

echo "Starting Azure provisioning..."


# Get current Microsoft Entra user
ENTRA_ADMIN_NAME="$(az ad signed-in-user show --query userPrincipalName --output tsv)"
ENTRA_ADMIN_ID="$(az ad signed-in-user show --query id --output tsv)"

# Create Azure SQL Server
echo "Creating Azure SQL Server: $SQL_SERVER_NAME"

az sql server create \
    --resource-group "$RESOURCE_GROUP" \
    --name "$SQL_SERVER_NAME" \
    --location "$LOCATION" \
    --enable-ad-only-auth \
    --external-admin-principal-type User \
    --external-admin-name "$ENTRA_ADMIN_NAME" \
    --external-admin-sid "$ENTRA_ADMIN_ID" \
    --minimal-tls-version "$SQL_MIN_TLS_VERSION" \
    --enable-public-network false \
    --output none

echo "OK: SQL Server created."

# Create Azure SQL Database
echo "Creating Azure SQL Database: $SQL_DATABASE_NAME"

az sql db create \
    --resource-group "$RESOURCE_GROUP" \
    --server "$SQL_SERVER_NAME" \
    --name "$SQL_DATABASE_NAME" \
    --edition "$SQL_EDITION" \
    --compute-model "$SQL_COMPUTE_MODEL" \
    --family "$SQL_FAMILY" \
    --capacity "$SQL_CAPACITY" \
    --min-capacity "$SQL_MIN_CAPACITY" \
    --max-size "$SQL_MAX_SIZE" \
    --auto-pause-delay "$SQL_AUTO_PAUSE_DELAY" \
    --backup-storage-redundancy "$SQL_BACKUP_REDUNDANCY" \
    --zone-redundant "$SQL_ZONE_REDUNDANT" \
    --use-free-limit \
    --free-limit-exhaustion-behavior "$SQL_FREE_LIMIT_EXHAUSTION_BEHAVIOR" \
    --output none

echo "OK: SQL Database created."

# Enable SQL public network access
az sql server update \
    --resource-group "$RESOURCE_GROUP" \
    --name "$SQL_SERVER_NAME" \
    --enable-public-network true \
    --output none

# Allow Azure services to access SQL Server
az sql server firewall-rule create \
    --resource-group "$RESOURCE_GROUP" \
    --server "$SQL_SERVER_NAME" \
    --name AllowAzureServices \
    --start-ip-address 0.0.0.0 \
    --end-ip-address 0.0.0.0 \
    --output none

echo "OK: SQL network access configured."

# Create App Service Plan
echo "Creating App Service Plan: $PLAN_NAME"

az appservice plan create \
    --resource-group "$RESOURCE_GROUP" \
    --name "$PLAN_NAME" \
    --location "$LOCATION" \
    --sku "$PLAN_SKU" \
    --is-linux \
    --output none

echo "OK: App Service Plan created."

# Create Web App
echo "Creating Web App: $APP_NAME"

az webapp create \
    --resource-group "$RESOURCE_GROUP" \
    --plan "$PLAN_NAME" \
    --name "$APP_NAME" \
    --runtime "$APP_RUNTIME" \
    --output none

echo "OK: Web App created."

# Configure Web App security
echo "Configuring Web App security..."

az webapp update \
    --resource-group "$RESOURCE_GROUP" \
    --name "$APP_NAME" \
    --https-only true \
    --output none

az webapp config set \
    --resource-group "$RESOURCE_GROUP" \
    --name "$APP_NAME" \
    --min-tls-version 1.2 \
    --ftps-state Disabled \
    --output none

echo "OK: Web App security configured."

# Enable system-assigned Managed Identity
echo "Enabling Web App Managed Identity..."

az webapp identity assign \
    --resource-group "$RESOURCE_GROUP" \
    --name "$APP_NAME" \
    --output none

echo "OK: Web App Managed Identity enabled."

# Configure Web App database connection
echo "Configuring Web App database connection..."

az webapp config appsettings set \
    --resource-group "$RESOURCE_GROUP" \
    --name "$APP_NAME" \
    --settings "ConnectionStrings__Kustbageriet=Server=tcp:${SQL_SERVER_NAME}.database.windows.net,1433;Database=${SQL_DATABASE_NAME};Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;" \
    --output none

echo "OK: Web App database connection configured."

# Disable SCM and FTP Basic Authentication
az resource update \
    --resource-group "$RESOURCE_GROUP" \
    --namespace Microsoft.Web \
    --resource-type basicPublishingCredentialsPolicies \
    --parent "sites/$APP_NAME" \
    --name scm \
    --set properties.allow=false \
    --output none

az resource update \
    --resource-group "$RESOURCE_GROUP" \
    --namespace Microsoft.Web \
    --resource-type basicPublishingCredentialsPolicies \
    --parent "sites/$APP_NAME" \
    --name ftp \
    --set properties.allow=false \
    --output none