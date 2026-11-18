# Auction House

Auction House is a web auction platform. The React + TypeScript frontend lives
in [`frontend/`](frontend/); the backend and local infrastructure are being
bootstrapped separately.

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

## Backend integration

The frontend's live adapter follows the API design documented on
`origin/initial-system-design` (commit `4d4edf8`). The current ASP.NET backend
branch is a scaffold and does not yet implement the auction API. The frontend
expects `/api` requests; Vite proxies that prefix to `http://localhost:5000`
and strips it during development. Production nginx currently serves the SPA;
its API proxy and backend service still need to be enabled together.

Set `VITE_API_MODE=live` in `frontend/.env.local` when the backend is ready.
`VITE_API_BASE_URL` defaults to `/api`. Live request failures are displayed and
never fall back to demo data. Before production, configure secure cookie
authentication, CSRF protection, and any required credentialed CORS.

See [frontend API contract and backend additions](docs/frontend-api.md) for
request/response expectations and endpoints still to implement. The UI follows
[page requirements](docs/pages.md) and [specification](docs/specification.md).

## Infrastructure

`compose.yaml` defines the current local infrastructure and nginx TLS/static
serving configuration. Follow the repository's deployment documentation for
backend, database, object storage, and local certificate setup.
