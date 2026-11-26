#!/bin/sh
set -eu

# Interactive setup for the backend secrets file (.env).
#
# Generates strong random secrets with OpenSSL and prompts for the optional
# OpenRouter API key, then writes a .env next to .env.example. The secret
# formats match what PostgreSQL and Garage (S3-compatible storage) expect.

cd "$(dirname "$0")"

EXAMPLE=.env.example
ENV=.env

command -v openssl >/dev/null 2>&1 || {
    echo "Error: openssl is required but was not found on PATH." >&2
    exit 1
}
[ -f "$EXAMPLE" ] || {
    echo "Error: $EXAMPLE not found; run this from the repository root." >&2
    exit 1
}

if [ -f "$ENV" ]; then
    printf '%s already exists. Overwrite it? [y/N] ' "$ENV"
    read -r reply
    case "$reply" in
        y | Y | yes | YES) ;;
        *)
            echo "Keeping the existing $ENV; nothing changed."
            exit 0
            ;;
    esac
fi

# PostgreSQL password: 16 random bytes as hex (32 chars).
# Garage RPC and secret key: 32 random bytes as hex (64 chars).
# Garage access key: the literal "GK" followed by 12 random bytes as hex.
postgres_password=$(openssl rand -hex 16)
garage_rpc_secret=$(openssl rand -hex 32)
garage_access_key="GK$(openssl rand -hex 12)"
garage_secret_key=$(openssl rand -hex 32)

echo "Generated PostgreSQL and Garage secrets with OpenSSL."
echo
echo "AI listing suggestions use OpenRouter (https://openrouter.ai)."
echo "Leave this blank to disable them (or to use mock suggestions in mock mode)."
printf 'OpenRouter API key (optional): '
read -r ai_api_key

cat > "$ENV" <<EOF
POSTGRES_PASSWORD=$postgres_password
GARAGE_RPC_SECRET=$garage_rpc_secret
GARAGE_DEFAULT_ACCESS_KEY=$garage_access_key
GARAGE_DEFAULT_SECRET_KEY=$garage_secret_key
AI_API_KEY=$ai_api_key
EOF

echo
echo "Wrote $ENV."
