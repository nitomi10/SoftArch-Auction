# Auction House

A React + TypeScript + Vite frontend for the auction platform. A quiet, responsive
marketplace with clear prices, keyboard-accessible controls, and no UI animations.
All amounts are whole Hungarian forints (HUF).

## Run locally

Requires Node.js 22.12+ (or a supported newer LTS) and npm.

```sh
npm ci
npm run dev
```

Open the address printed by Vite (normally http://127.0.0.1:5173).

```sh
npm test
npm run build
npm run preview
```

### Try it without a backend

Demo mode is enabled by default. Browse as a guest, or sign in with
`demo@example.com` / `demo1234`. The sign-in form is prefilled. The demo has
listings you can buy and listings you can manage, including upcoming auctions.
You can also register a separate demo account.

Data persists in this browser's local storage. Use made-up details and never reuse
a real password. This is a local simulation, not production authentication,
multi-user accounting, real AI, or payment processing. To start over, clear this
site's local storage using browser developer tools.

### Connect a backend

Copy [.env.example](.env.example) to `.env.local`, set `VITE_API_MODE=live`,
and restart Vite. The frontend calls `/api` with cookies; the development proxy
forwards those calls to `http://localhost:5000` without the `/api` prefix.
Change the target in [vite.config.ts](vite.config.ts) if needed.
In production, serve the SPA with a fallback to `index.html` and reverse-proxy
`/api` to the backend. A cross-origin API needs credentialed CORS, appropriate
cookie settings, and CSRF protection on the backend.

No automatic fallback to demo data occurs when live requests fail.

## Included pages

- Discover: search, category/tag and price/date/status filters, sorting,
  pagination, live auction updates.
- Auction: photo gallery, full description, anonymous bid history, similar
  listings, fee-inclusive bid review, seller close/cancel controls.
- Sell/edit: scheduled auctions, PNG uploads and deletion, optional description
  suggestions, edits only before bidding starts.
- My auctions: selling and bidding tabs, leading/outbid/won indicators.
- Balance: deposits, withdrawals, available/reserved funds, activity history.
- Account: registration, sign-in/out, profile and password editing, deletion.

## Design and backend handoff

The implementation follows [page requirements](docs/pages.md) and
[specification](docs/specification.md), with API endpoints from
`origin/initial-system-design:docs/architecture.md` (commit `4d4edf8`).
See [frontend API contract and additions](docs/frontend-api.md) for payloads,
assumptions, integration requirements, and endpoints not yet specified upstream.
