#!/usr/bin/env bash

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

source "$SCRIPT_DIR/variables.sh"

BICEP_FILE="$PROJECT_ROOT/infra/vm.bicep"

# Select Azure subscription
az account set --subscription "$SUBSCRIPTION_NAME"

# Check SSH keys
if [[ ! -r "$VM_SSH_PRIVATE_KEY" || ! -r "$VM_SSH_PUBLIC_KEY" ]]; then
    echo "ERROR: SSH keys missing or unreadable." >&2
    exit 1
fi

# Check existing VM
VM_EXISTS=$(az vm list \
    --resource-group "$RESOURCE_GROUP" \
    --query "[?name=='$VM_NAME'].name" \
    --output tsv)

if [[ -n "$VM_EXISTS" ]]; then
    echo "ERROR: VM already exists: $VM_NAME" >&2
    exit 1
fi

# Retrieve Function App hostname
FUNCTION_HOSTNAME=$(az functionapp show \
    --resource-group "$RESOURCE_GROUP" \
    --name "$FUNCTION_APP_NAME" \
    --query "properties.defaultHostName" \
    --output tsv)

if [[ -z "$FUNCTION_HOSTNAME" ]]; then
    echo "ERROR: Function App hostname not found." >&2
    exit 1
fi

# Prepare deployment parameters
ADMIN_IP=$(curl -4fsS --max-time 10 https://api.ipify.org)

if [[ -z "$ADMIN_IP" ]]; then
    echo "ERROR: Could not determine public IPv4 address." >&2
    exit 1
fi
SSH_PUBLIC_KEY=$(cat "$VM_SSH_PUBLIC_KEY")

DEPLOYMENT_NAME="deploy-${VM_NAME}"

PARAMETERS=(
    "location=$LOCATION"
    "projectName=$PROJECT_NAME"
    "environment=$ENVIRONMENT"
    "vmSize=$VM_SIZE"
    "adminUsername=$VM_ADMIN_USERNAME"
    "sshPublicKey=$SSH_PUBLIC_KEY"
    "adminIpCidr=${ADMIN_IP}/32"
)

# Validate Bicep template
echo "Validating Bicep deployment..."

az deployment group validate \
    --resource-group "$RESOURCE_GROUP" \
    --template-file "$BICEP_FILE" \
    --parameters "${PARAMETERS[@]}" \
    --output none

# Preview deployment changes
echo "Previewing deployment changes..."

az deployment group what-if \
    --resource-group "$RESOURCE_GROUP" \
    --template-file "$BICEP_FILE" \
    --parameters "${PARAMETERS[@]}" \
    --mode Incremental

# Confirm deployment
read -r -p "Deploy VM infrastructure? (y/N): " CONFIRM

if [[ "$CONFIRM" != "y" && "$CONFIRM" != "Y" ]]; then
    echo "Deployment cancelled."
    exit 0
fi

# Deploy VM infrastructure
echo "Deploying VM infrastructure..."

az deployment group create \
    --name "$DEPLOYMENT_NAME" \
    --resource-group "$RESOURCE_GROUP" \
    --template-file "$BICEP_FILE" \
    --parameters "${PARAMETERS[@]}" \
    --mode Incremental \
    --output none

# Retrieve deployment outputs
VM_PUBLIC_IP=$(az deployment group show \
    --resource-group "$RESOURCE_GROUP" \
    --name "$DEPLOYMENT_NAME" \
    --query properties.outputs.publicIpAddress.value \
    --output tsv)

if [[ -z "$VM_PUBLIC_IP" ]]; then
    echo "ERROR: VM public IP not found." >&2
    exit 1
fi

echo "OK: VM infrastructure deployed."
echo "VM name: $VM_NAME"
echo "Public IP: $VM_PUBLIC_IP"

# Prepare SSH connection
SSH_TARGET="${VM_ADMIN_USERNAME}@${VM_PUBLIC_IP}"

SSH_OPTIONS=(
    -i "$VM_SSH_PRIVATE_KEY"
    -o ConnectTimeout=5
    -o StrictHostKeyChecking=accept-new
)

# Wait for SSH availability
echo "Waiting for SSH..."

SSH_READY=false

for attempt in {1..30}; do
    if ssh "${SSH_OPTIONS[@]}" \
        -o BatchMode=yes \
        "$SSH_TARGET" "true"; then
        SSH_READY=true
        break
    fi

    sleep 5
done

if [[ "$SSH_READY" != "true" ]]; then
    echo "ERROR: SSH connection could not be established." >&2
    exit 1
fi

echo "OK: SSH connection established."

# Transfer configuration files
echo "Transferring VM configuration files..."

ssh "${SSH_OPTIONS[@]}" "$SSH_TARGET" \
    "mkdir -p ~/vm/nginx ~/vm/ssh"

scp "${SSH_OPTIONS[@]}" \
    "$PROJECT_ROOT/vm/configure.sh" \
    "$PROJECT_ROOT/vm/index.html" \
    "${SSH_TARGET}:~/vm/"

scp "${SSH_OPTIONS[@]}" \
    "$PROJECT_ROOT/vm/nginx/kustbageriet.conf" \
    "${SSH_TARGET}:~/vm/nginx/"

scp "${SSH_OPTIONS[@]}" \
    "$PROJECT_ROOT/vm/ssh/00-kustbageriet.conf" \
    "${SSH_TARGET}:~/vm/ssh/"

echo "OK: Configuration files transferred."

# Configure Linux VM
echo "Configuring Linux VM..."

ssh "${SSH_OPTIONS[@]}" -t "$SSH_TARGET" \
    "bash ~/vm/configure.sh '$FUNCTION_HOSTNAME'"

echo "OK: VM deployment and configuration completed."

echo
echo "Connect to the production portal using:"
echo "ssh -i \"$VM_SSH_PRIVATE_KEY\" -N -L 127.0.0.1:8080:127.0.0.1:80 $SSH_TARGET"
echo
echo "Open http://localhost:8080 in your browser."
