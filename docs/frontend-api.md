# Frontend API contract and integration notes

## Sources and scope

The frontend follows `docs/pages.md`, `docs/specification.md`, and the API design
at `origin/initial-system-design:docs/architecture.md` (commit `4d4edf8`).
The `origin/bootstrap-frontend` branch currently provides an ASP.NET scaffold,
not the auction implementation. No backend changes are made here.

The API mode is chosen explicitly with `VITE_API_MODE=demo|live`. Demo is the
default; live failures are never replaced with simulated success. In live mode,
all application data and mutations go through the API. Search results are
paginated in the frontend until a paginated backend contract is agreed.

## Transport and common shapes

- Configurable base URL: `VITE_API_BASE_URL`, default `/api`.
- Fetch and EventSource use cookies (`credentials: include` / `withCredentials`).
- JSON bodies and JSON responses except multipart uploads and bodyless success.
- Mutations may return 204 where the client doesn't need a returned entity.
- Errors should use a non-2xx status and Problem Details `detail`/`title` or a
  `message`. 401 from `GET /users/me` means a guest, not a connection failure.
  Use 400 for validation, 401 when signed out, 403 for the wrong owner, 404 for
  unknown resources and 409 for state conflicts. The client does not retry 4xx
  responses, so returning 5xx for these would delay error messages.
- IDs are strings, dates are ISO 8601 instants, money is integer HUF.
- Lists are bare arrays, not `{items: ...}` envelopes.
- The backend must enforce authorization, balances, schedules, increments,
  commission, input validation, upload limits, and atomic settlement. Frontend
  checks are UX aids, never authorization or accounting guarantees.
- Production cookie authentication needs CSRF protections, secure HttpOnly
  cookies, and credentialed CORS if the backend is cross-origin. The backend
  design does not yet specify a CSRF-token handshake; agree that before deployment.

```ts
User = { id, name, email }
Balance = { available, locked }
AuctionImage = { id, url }
Auction = {
  id, sellerId, sellerName, name, description,
  startingPrice, bidIncrement, currentPrice,
  startsAt, endsAt, status, tags, images,
  bidCount, isLeading
}
Bid = { id, amount, time, isMine }
Transaction = { id, amount, time, description }
```

`status` is `upcoming | active | closed | cancelled`. `currentPrice` equals the
starting price before the first bid. The buyer fee is a flat platform rate
(see Commission below), not a per-auction field.
`isLeading` is relative to the signed-in user and remains true for the winning
bidder after a successful close. Bidder IDs/names must never be exposed in history
or events. Image URLs must be safe browser-displayable URLs.

## Existing designed endpoints used

| Method | Path | Frontend expectation |
|---|---|---|
| POST | `/auth/register` | `{name,email,password}`; establishes session, returns User |
| POST | `/auth/login` | `{email,password}`; sets session cookie, returns User |
| POST | `/auth/logout` | Ends session |
| GET | `/users/me` | User; 401 if guest |
| PUT | `/users/me` | `{name,email,password?}`; returns User; omitted password unchanged |
| DELETE | `/users/me` | 409 for any bid on a still-active auction, including an outbid bid |
| GET | `/users/me/balance` | Balance |
| POST | `/users/me/balance/deposits` | `{amount}` |
| POST | `/users/me/balance/withdrawals` | `{amount}`; 409 for insufficient available funds |
| GET | `/auctions` | Auction[]; filters below |
| GET | `/auctions/{id}` | Auction |
| POST | `/auctions` | Auction input; returns created Auction |
| PUT | `/auctions/{id}` | Auction input; returns Auction, only seller and before start |
| DELETE | `/auctions/{id}` | Only seller and before start |
| POST | `/auctions/{id}/cancel` | Cancel without a winner; release reservation |
| POST | `/auctions/{id}/close` | End now, settle winner or close without bids |
| GET | `/users/me/auctions` | Auction[] owned by user |
| GET | `/users/me/bids` | Auction[] user has bid on; current leading/outbid state |
| POST | `/auctions/{id}/bids` | `{amount}`; validate atomically against latest bid |
| GET | `/auctions/{id}/bids` | Bid[]; anonymous except `isMine` |
| POST | `/auctions/{id}/images` | Multipart field `file`, PNG <= 5 MiB; returns AuctionImage |
| DELETE | `/auctions/{id}/images/{imageId}` | Only seller and before start |
| POST | `/auctions/ai-suggestions` | Multipart image files; returns `{name,description}` |
| GET | `/auctions/events` | SSE with list filters |
| GET | `/auctions/{id}/events` | SSE detail stream |

Auction input: `{name,description,startingPrice,bidIncrement,startsAt,endsAt,tags}`.
The editor schedules starts in the future so images can be uploaded before the
auction opens. After creation, uploads are sequential; if an upload fails the
editor retains the created auction ID and unuploaded files for a safe retry,
instead of duplicating the listing.

Filters: `q`, `minPrice`, `maxPrice`, `startsFrom`, `startsTo`, `endsFrom`,
`endsTo`, `status`, `tags=a,b`, `tagMode=and|or`. Price bounds are inclusive;
all provided filter dimensions combine with AND. The UI offers local-date
inputs; the adapter serializes instants for the backend.

SSE event names: `auction.created`, `auction.updated`, `auction.deleted`,
`bid.placed`, `auction.closed`, `auction.cancelled`. The frontend refetches the
affected view, rather than assuming an undocumented event payload. Return event
IDs for native EventSource reconnection/Last-Event-ID. A disconnected stream is
visible and a manual refresh remains available. The backend should emit events
for natural expiration as well as manual close.

## Additions / decisions needed from backend

1. **`GET /users/me/transactions`** (not in the upstream API table):
   returns `Transaction[]`, newest first. Include deposits, withdrawals, bid
   reservations, released bids, buyer payments, and seller proceeds. A positive
   amount increases available funds; a negative amount decreases them. A winning
   settlement may have amount zero because its funds were already reserved;
   describe it explicitly. In a real ledger, distinguish reserved vs. settled
   movements instead of treating this display list as the authoritative ledger.
2. **List sorting:** `sort=ending|newest|price-asc|price-desc`.
   `ending` puts active auctions (by end) first, upcoming auctions (by start)
   next, then recently ended/cancelled auctions, so the first page is useful.
   `newest` currently means latest scheduled start (no created-at field exists).
   Results remain bare arrays; `page` is a frontend-only URL parameter.
3. **Tags:** retain optional tags on auction create/update/read; category buttons
   are ordinary tags (`Furniture`, `Electronics`, `Art & objects`, `Books`,
   `Outdoors`). No extra category endpoint is necessary.
4. **Image upload response:** return `{id,url}` immediately. URLs must remain
   usable for the lifetime of the view, or the backend must refresh them through
   auction reads. Existing image deletion is immediate, not deferred until Save.
5. **AI request shape:** multipart files under `files`. This stateless endpoint
   fills only empty editor fields. Demo suggestions are deterministic sample
   copy, not real image analysis. Agree how already-uploaded images are supplied
   for edits; the frontend currently sends only newly selected files.
6. **Session response:** login and register both return User and establish a
   cookie session. If the eventual Identity API returns a different response,
   adapt `frontend/src/api/client.ts`, not the page components. Protected pages
   redirect guests to `/login?from=<path>`; only same-origin paths are accepted.
7. **Commission:** a flat 5% buyer fee (`COMMISSION_RATE` in
   `frontend/src/lib/pricing.ts`), rounded up to the nearest HUF and included in
   affordability checks. The backend must enforce the same rate and rounding.

## Field limits

The forms enforce these limits; the backend should reject the same cases with 400:
auction title 1–120 characters, description 1–5,000, user name 1–100, password
8–256, up to 10 tags of 1–40 characters, PNG images up to 5 MiB.

## Simple balance rules

The minimum bid is `currentPrice + bidIncrement`, including the first bid,
matching the detailed specification. A bid reserves `amount + ceil(amount *
0.05)` from available funds. Replacing one's own leading bid releases
the old reservation before reserving the new one. Being outbid or cancelled
returns the whole reservation. Closing pays the bid amount to the seller;
the fee belongs to the platform. Withdrawals never use reserved funds.

There are no external payment providers, shipping, moderation, bank details,
watchlists, or password-reset workflows in this implementation.

## Demo limitations

The demo is a persistent browser-local simulation behind the same typed API
interface. It is not a backend and cannot guarantee transactions between
simultaneous tabs. Local storage can be edited by its user, has a small quota,
and must not contain real personal or payment data. Large PNGs may exhaust that
quota; persistence errors are shown. Natural expiry is processed on reads
and live refresh; a real backend must settle auctions even without an open
browser. Authentication and suggestions are for demonstration only.
