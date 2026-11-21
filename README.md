# Auction House

Auction House is a web auction platform. The React + TypeScript frontend lives
in [`frontend/`](frontend/) and the ASP.NET Core backend in
[`backend/`](backend/).

## Run the frontend

Requires Node.js 22.12+ and pnpm.

```sh
cd frontend
pnpm install
pnpm dev
```

Open the address printed by Vite (normally http://localhost:5173). To verify
the app:

```sh
pnpm exec vp check   # format, lint and type check
pnpm test            # unit and component tests (Vitest via Vite+)
pnpm build
```

### Frontend stack and structure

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

Tests live in `frontend/tests/`.

Demo mode is enabled by default. Sign in with `demo@example.com` /
`demo1234`, or register a separate demo account. Demo data persists in browser
storage and is only a local simulation; do not use real credentials or payment
details.

## Backend

The ASP.NET Core API in [`backend/`](backend/) has three layers
(`AuctionHouse.Api`, `AuctionHouse.Business`, `AuctionHouse.Data`); see
[architecture](docs/architecture.md) for the layers and the API contract. It runs
in Docker Compose and is configured entirely through environment variables.

Copy `sample.env` to `.env` and fill in the secrets before starting any stack.

### Development stack

```sh
docker compose -f compose.dev.yaml up --build
```

This starts the backend, PostgreSQL, and Garage (S3-compatible storage) without
network separation, TLS, or a reverse proxy. The backend runs with `dotnet watch`
against a bind mount of [`backend/`](backend/), so saving a source file hot-reloads
the running API. It defaults to development mode with trace-level logging, mock
services (`UseMockServices=true`), CORS allowed from the Vite dev server
(`http://localhost:5173`), and cross-site auth cookies (`Cookie__SameSite=None`).
The API listens on http://localhost:8080.

With mock services, three sample auctions are preloaded and two accounts exist,
both with the password `Mock-Password-1`:

| Email | Role |
|---|---|
| `buyer@example.com` | Bidder with a balance of 200,000 HUF |
| `seller@example.com` | Seller of the sample auctions (can close or cancel them) |

Set `UseMockServices=false` in `compose.dev.yaml` to run against the real
PostgreSQL and Garage services; apply the migrations first:

```sh
dotnet ef database update --project backend/src/AuctionHouse.Data --startup-project backend/src/AuctionHouse.Api
```

The repositories are implemented, but the database-backed auction, bid and user
services are still stubs that throw `NotImplementedException`. Sign-up and
sign-in work.

### Production stack

```sh
docker compose -f compose.prod.yaml up --build
```

This adds the nginx reverse proxy (TLS termination, static frontend, same-origin
`/api`), network separation between the web, api, and storage tiers, and a
hardened read-only PostgreSQL. The backend image is a slim multi-stage publish
running as a non-root user. Production mode enforces `Cookie__SameSite=Lax`, adds
no CORS policy (everything is same-origin behind nginx), and logs at information
level and above.

### Connect the frontend

Set `VITE_API_MODE=live` in `frontend/.env.local`. With the default
`VITE_API_BASE_URL=/api`, the Vite dev server proxies `/api` to the backend, so
the browser talks only to its own origin, the same single-origin setup nginx
provides in production. The development backend additionally allows the Vite
origin directly via CORS.
Live request failures are displayed and never fall back to demo data.

### Configuration

Every setting comes from the environment (the ASP.NET Core convention nests keys
with `__`). `backend/src/AuctionHouse.Api/appsettings.json` holds only the static,
non-secret defaults shared by all environments (the Garage AWS SDK flags and the
bucket name); there is no `appsettings.Development.json` or `launchSettings.json`.
Per-environment values live in the compose files, and secrets in `.env`.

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

## Infrastructure

`compose.dev.yaml` and `compose.prod.yaml` define the development and production
stacks. The production stack uses `nginx.conf` for TLS termination and static
serving; provide the certificate and key referenced there. Both read secrets from
`.env` (see `sample.env`).
