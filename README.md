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

Requires the .NET 10 SDK. The ASP.NET Core API in [`backend/`](backend/) has three
layers (`AuctionHouse.Api`, `AuctionHouse.Business`, `AuctionHouse.Data`); see
[architecture](docs/architecture.md) for the layers and the API contract.

### Run with mock services

The `mock` launch profile replaces the business and data layers with in-memory
services, so no database or object storage is needed. Data is lost on restart.

```sh
cd backend
dotnet run --project src/AuctionHouse.Api --launch-profile mock
```

The API listens on https://localhost:7084 (and http://localhost:5011). Three
sample auctions are preloaded, and two accounts exist, both with the password
`Mock-Password-1`:

| Email | Role |
|---|---|
| `buyer@example.com` | Bidder with a balance of 200,000 HUF |
| `seller@example.com` | Seller of the sample auctions (can close or cancel them) |

You can also register new accounts.

### Run against PostgreSQL

Start the database and object storage with `docker compose up -d database
objectstorage` (see `sample.env`), apply the migrations, then run the `https`
profile:

```sh
cd backend
dotnet ef database update --project src/AuctionHouse.Data --startup-project src/AuctionHouse.Api
dotnet run --project src/AuctionHouse.Api --launch-profile https
```

The repositories are implemented, but the database-backed auction, bid and
user services are still stubs that throw `NotImplementedException`. Sign-up and
sign-in work.

### Connect the frontend

Set `VITE_API_MODE=live` in `frontend/.env.local`. With the default
`VITE_API_BASE_URL=/api`, the Vite dev server proxies `/api` to
https://localhost:7084 and the browser only talks to its own origin. To call
the API directly instead (`VITE_API_BASE_URL=https://localhost:7084/api`), the
API's CORS policy in `Program.cs` allows `http://localhost:5173`.
Live request failures are displayed and never fall back to demo data.

### Live smoke test

`frontend/tests/live.test.ts` calls every endpoint and both event streams
through the frontend's API client. It is skipped unless `VITE_API_BASE_URL`
is set. Node does not trust the ASP.NET Core development certificate, so
export it first:

```sh
dotnet dev-certs https --export-path aspnet-dev.crt --format Pem --no-password
cd frontend
NODE_EXTRA_CA_CERTS=../aspnet-dev.crt VITE_API_BASE_URL=https://localhost:7084/api pnpm exec vp test run tests/live.test.ts
```

Before production, enable the nginx API proxy and backend service in
`compose.yaml`, and review CSRF protection and any required credentialed CORS.
The UI follows [page requirements](docs/pages.md) and
[specification](docs/specification.md).

## Infrastructure

`compose.yaml` defines the current local infrastructure and nginx TLS/static
serving configuration. Follow the repository's deployment documentation for
backend, database, object storage, and local certificate setup.
