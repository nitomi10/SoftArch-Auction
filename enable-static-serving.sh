#!/bin/sh
set -e

BUCKET_NAME=$1

if [ -n "$BUCKET_NAME" ]; then
    docker compose -f compose.prod.yaml exec -it objectstorage /garage bucket website --allow $BUCKET_NAME
else
    echo "Usage: $0 <BUCKET_NAME>"
    exit 1
fi
