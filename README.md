# Auction House

Auction House is a web auction platform. The React + TypeScript frontend lives
in [`frontend/`](frontend/) and the ASP.NET Core backend in
[`backend/`](backend/). Both run through Docker Compose; the frontend dev server
and production bundle are driven by Vite+.

## Environment setup

Create the backend secrets file once. The `setup-env.sh` script generates the
passwords and keys with [OpenSSL](https://openssl.org) and prompts for the
optional OpenRouter key:

```sh
./setup-env.sh
```

It writes a `.env` holding these variables (or copy `.env.example` to `.env` and
fill them in by hand):

| Variable | Purpose |
|---|---|
| `POSTGRES_PASSWORD` | PostgreSQL password |
| `GARAGE_RPC_SECRET` | Garage (S3-compatible storage) RPC secret |
| `GARAGE_DEFAULT_ACCESS_KEY` | Garage access key (starts with `GK`) |
| `GARAGE_DEFAULT_SECRET_KEY` | Garage secret key |
| `AI_API_KEY` | Optional [OpenRouter](https://openrouter.ai) key for AI listing suggestions. Empty: mock suggestions with `UseMockServices=true`, otherwise the feature is off |

The frontend reads two variables, which must be set **before** starting the dev
server or running the build. Create `frontend/.env.local` from the template:

```sh
cp frontend/.env.example frontend/.env.local
```

| Variable | Purpose | Value |
|---|---|---|
| `VITE_API_MODE` | `demo` uses in-browser mock data; `live` calls the backend | `live` to use the stack below |
| `VITE_API_BASE_URL` | API prefix the browser calls | `/api` (same-origin; Vite proxies it in dev, nginx in prod) |

## Development

Start the backend stack (API, PostgreSQL, Garage) in the background:

```sh
docker compose -f compose.dev.yaml up -d
```

The backend runs with `dotnet watch` against a bind mount of
[`backend/`](backend/), so editing a source file hot-reloads the running API. It
listens on http://localhost:8080 in development mode with trace-level logging,
mock services (`UseMockServices=true`), CORS allowed from the Vite dev server,
and cross-site auth cookies. There is no TLS, reverse proxy, or network
separation between the containers.

Start the frontend dev server (from `frontend/`):

```sh
vpr dev
```

Open the address Vite prints (normally http://localhost:5173). The dev server
proxies `/api` to the backend, so the browser only talks to its own origin.

With mock services, three sample auctions are preloaded and two accounts exist,
both with the password `Mock-Password-1`:

| Email | Role |
|---|---|
| `buyer@example.com` | Bidder with a balance of 200,000 HUF |
| `seller@example.com` | Seller of the sample auctions (can close or cancel them) |

To run against the real PostgreSQL and Garage instead of mocks, set
`UseMockServices=false` in `compose.dev.yaml` and apply the migrations:

```sh
dotnet ef database update --project backend/src/AuctionHouse.Data --startup-project backend/src/AuctionHouse.Api
```

The repositories are implemented, but the database-backed auction, bid and user
services are still stubs that throw `NotImplementedException`; sign-up and
sign-in work.

## Production

Build and bundle the frontend (from `frontend/`), with `VITE_API_MODE=live` and
`VITE_API_BASE_URL=/api` set so the bundle calls the same-origin API:

```sh
vpr build
```

Generate a self-signed TLS certificate for the nginx reverse proxy. The domain
must match `server_name` in `nginx.conf` (`auctionhouse.local`), and the script
writes the `.crt`/`.key` pair the production stack mounts:

```sh
./generate-self-signed-certs.sh auctionhouse.local
```

Start the production stack in the background:

```sh
docker compose -f compose.prod.yaml up -d
```

This runs nginx (TLS termination, static frontend from `frontend/dist`,
same-origin `/api`), the backend as a slim non-root image, and a hardened
read-only PostgreSQL, with the web, api, and storage tiers on separate networks.
Production mode enforces `Cookie__SameSite=Lax`, adds no CORS policy, and logs at
information level and above.

## Backend configuration

The ASP.NET Core API has three layers (`AuctionHouse.Api`,
`AuctionHouse.Business`, `AuctionHouse.Data`); see
[architecture](docs/architecture.md) for the layers and the API contract. It is
configured entirely through environment variables (the ASP.NET Core convention
nests keys with `__`). Per-environment values live in the compose files, secrets
in `.env`, and the only committed file,
`backend/src/AuctionHouse.Api/appsettings.json`, holds the static, non-secret
defaults shared by all environments (the Garage AWS SDK flags, the bucket
name and the AI provider settings). There is no `appsettings.Development.json` or `launchSettings.json`.

| Variable | Purpose | Default |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Development` or `Production` | `Production` |
| `UseMockServices` | Replace the data and business layers with in-memory mocks | `false` |
| `ConnectionStrings__AuctionHouse` | PostgreSQL connection string | — |
| `AWS__ServiceURL` | Object storage endpoint (e.g. `http://objectstorage:3900`) | AWS default |
| `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY` | Object storage credentials (read by the AWS SDK) | — |
| `Storage__BucketName` | Object storage bucket | `auctionhouse` |
| `Cors__AllowedOrigins__0` | Allowed browser origins; unset disables CORS | unset |
| `Cookie__SameSite` | Auth cookie SameSite mode (`Lax`, `None`, `Strict`) | `Lax` |
| `Logging__LogLevel__Default` | Minimum log level | `Information` |
| `Ai__ApiKey` | AI provider key, set from `AI_API_KEY`; when set, the real generator is used even in mock mode | unset |
| `Ai__BaseUrl` | OpenAI-compatible endpoint | `https://openrouter.ai/api/v1` |
| `Ai__Model` | Model ID (must read images and support structured output) | `google/gemini-3.5-flash-lite` |
| `Ai__TimeoutSeconds` | Time limit for one suggestion; slower answers return 503 | `30` |

## Frontend stack and structure

The UI is built on maintained libraries rather than hand-written equivalents:
[Mantine](https://mantine.dev) for components, theming, forms, modals,
notifications and the PNG dropzone; [TanStack Query](https://tanstack.com/query)
for server state and caching; [zod](https://zod.dev) schemas for form
validation; React Router's data router with lazily loaded pages; and Tabler
icons.

```text
frontend/src/
  api/         typed client (live + demo), query keys/options, mutations
  components/  small reusable UI pieces (cards, badges, empty/error states)
  features/    page sections grouped by domain (browse, auction, editor, auth, account)
  pages/       one component per route, composed from features
  layouts/     app shell, header and account menu
  hooks/       live updates and URL-backed filters
  lib/         pure helpers: pricing, formatting, limits, filter parsing
  auth.ts      sign-in redirect and protected-route loader
  routes.ts    route table
```

Tests live in `frontend/tests/`. Demo mode (`VITE_API_MODE=demo`) uses in-browser
data; sign in with `demo@example.com` / `demo1234` or register a demo account.
Demo data persists in browser storage and is only a local simulation; do not use
real credentials or payment details.
