#!/bin/sh
set -e

DOMAIN=$1

if [ -n "$DOMAIN" ]; then
    # Generate a self-signed certificate from a fresh, 4096-bit RSA key pair for the specified domain
    openssl req -x509 -nodes -sha256 -days 365 -newkey rsa:4096 \
    -keyout "$DOMAIN.key" \
    -out "$DOMAIN.crt" \
    -subj "/CN=$DOMAIN" \
    -addext "subjectAltName=DNS:$DOMAIN"

    # Only available to the nginx user inside its container
    chown 101:101 "$DOMAIN.key" "$DOMAIN.crt"
else
    echo "Usage: $0 <FQDN>"
    exit 1
fi
