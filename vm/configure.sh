#!/usr/bin/env bash

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

FUNCTION_HOSTNAME="${1:?Function App hostname is required}"

# Install Nginx
echo "Installing Nginx..."

sudo apt-get update
sudo apt-get install -y nginx

# Install production portal
echo "Installing production portal..."

sudo mkdir -p /var/www/kustbageriet

sudo install -m 644 \
    "$SCRIPT_DIR/index.html" \
    /var/www/kustbageriet/index.html

# Configure Nginx reverse proxy
echo "Configuring Nginx..."

sed "s/__FUNCTION_HOSTNAME__/${FUNCTION_HOSTNAME}/g" \
    "$SCRIPT_DIR/nginx/kustbageriet.conf" \
    | sudo tee /etc/nginx/sites-available/kustbageriet > /dev/null

# Configure Function Key
read -r -s -p "Enter Function Key: " FUNCTION_KEY
echo

if [[ -z "$FUNCTION_KEY" || ! "$FUNCTION_KEY" =~ ^[A-Za-z0-9_=-]+$ ]]; then
    echo "ERROR: Invalid Function Key." >&2
    exit 1
fi

sudo install -m 600 /dev/null \
    /etc/nginx/snippets/kustbageriet-key.conf

printf 'proxy_set_header x-functions-key "%s";\n' "$FUNCTION_KEY" \
    | sudo tee /etc/nginx/snippets/kustbageriet-key.conf > /dev/null

unset FUNCTION_KEY

# Enable Nginx site
sudo ln -sfn \
    /etc/nginx/sites-available/kustbageriet \
    /etc/nginx/sites-enabled/kustbageriet

sudo rm -f /etc/nginx/sites-enabled/default

sudo nginx -t
sudo systemctl enable nginx
sudo systemctl restart nginx

# Apply SSH hardening
echo "Applying SSH hardening..."

sudo install -m 644 \
    "$SCRIPT_DIR/ssh/00-kustbageriet.conf" \
    /etc/ssh/sshd_config.d/00-kustbageriet.conf

sudo sshd -t
sudo systemctl reload ssh

# Verify configuration
echo "Verifying Linux configuration..."

sudo systemctl is-active nginx

curl --fail --silent --show-error \
    http://127.0.0.1/ > /dev/null

echo "OK: Production portal is responding."

echo "Effective SSH configuration:"
sudo sshd -T | grep -E \
    '^(permitrootlogin|passwordauthentication|pubkeyauthentication) '

echo "Listening TCP ports:"
sudo ss -ltnp

echo "OK: Linux configuration completed."
