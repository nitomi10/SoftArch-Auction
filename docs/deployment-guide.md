# Deployment Guide
*Building an Online Auction System - Software Architectures course homework*

This is the deployment source of truth for the application. The deployment section of
`documentation.md` mirrors these requirements and commands.

## Requirements

The application can run on any containerization platform. Building the frontend from source
requires Node.js 26.13.1, pnpm 12.18.0 (or a compatible package manager), and Vite+ 1.5.0.

- Docker Engine 29.10.0 with Docker Compose
- OpenSSL 3.0 or newer (optional; used by the setup and self-signed-certificate scripts)
- At least 2 CPU cores, 256 MB RAM, and 1200 MB disk space

## Production deployment

1. Obtain a TLS certificate for the deployment domain. For staging only, create a self-signed
   certificate with:

   ```sh
   ./generate-self-signed-certs.sh auctionhouse.local
   ```

   Do not use a self-signed certificate in production. Use a certificate issued by a trusted
   certificate authority, such as Let's Encrypt or ZeroSSL.

2. Create `.env` next to the Compose files from `.env.example`. The interactive setup helper
   generates the required secrets and writes the file:

   ```sh
   ./setup-env.sh
   ```

   The file must define `POSTGRES_PASSWORD` (16 random bytes as hexadecimal),
   `GARAGE_RPC_SECRET` (32 random bytes as hexadecimal), `GARAGE_DEFAULT_ACCESS_KEY` (`GK`
   followed by 12 random bytes as hexadecimal), and `GARAGE_DEFAULT_SECRET_KEY` (32 random bytes
   as hexadecimal). `AI_API_KEY` is optional and enables AI-assisted listing suggestions. Keep
   `.env` out of version control and restrict its permissions. To configure it manually, generate
   suitable values with OpenSSL; Garage keys use lowercase hexadecimal, and the access key begins
   with `GK`.

3. Build the frontend for the production domain:

   ```sh
   VITE_API_MODE=live VITE_API_BASE_URL=https://auctionhouse.local/api vp build
   ```

4. Start the production stack:

   ```sh
   docker compose -f compose.prod.yaml up -d --build
   ```

   Omit `--build` when the required images have already been built or supplied.

The stack persists database and object-storage data in Docker-managed volumes. A one-shot
migration service updates the schema before application services run, and a separate one-shot
service configures the object-storage bucket. The production network exposes only the reverse
proxy; the backend, database, and object-storage APIs remain on internal networks.
