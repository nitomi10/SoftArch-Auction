# Architecture

## Data Model -- Simplified

### Tables

User
- user_id (PK)
- fullname
- email
- password_hash
- balance
- hold

Auction
- auction_id (PK)
- seller_user_id (FK)
- title
- description
- start_date
- end_date
- starting_price
- min_increment
- cancellation
- early_completion

Media
- media_id (PK)
- auction_id (FK)
- blob_id  # direct access from S3/Garage/MinIO

Tag
- tag_id (PK)
- name (unique)

AuctionTag
- auction_id (PK, FK)
- tag_id (PK, FK)

Bid
- bid_id (PK)
- buyer_user_id (FK)
- auction_id (FK)
- amount
- placed_at

ExternalPayment
- payment_id (PK)
- user_id (FK)
- type # DEPOSIT/WITHDRAWAL
- amount
- created_at

### Scenario1: userA places a bid on auctionX of userB for 1000 HUF (c: commission)

```diff
  auction(auction_id=x, seller_user_id=b)
- user(user_id=a, balance=1500, hold=500)
+ user(user_id=a, balance=500-c, hold=1500+c)
  user(user_id=b, balance=0, hold=1000)
+ bid(bid_id=1,buyer_user_id=a,auction_id=x,amount=1000,placed_at=now)
```

### Scenario2: userA deposits 1000 HUF

```diff
- user(user_id=a, balance=1500, hold=500)
+ user(user_id=a, balance=2500, hold=500)
+ external_payment(payment_id=1, user_id=a, type=DEPOSIT, amount=1000, created_at=now)
```

### Scenario3: userA wins auctionX of userB with early completion for 1000 HUF (c: commission)

```diff
- auction(auction_id=x, seller_user_id=b, early_completion=false)
+ auction(auction_id=x, seller_user_id=b, early_completion=true)
- user(user_id=a, balance=500, hold=1500+c)
+ user(user_id=a, balance=500, hold=500)
- user(user_id=b, balance=0, hold=1000)
+ user(user_id=b, balance=1000, hold=1000)
  bid(bid_id=1,buyer_user_id=a,auction_id=x,amount=1000)
```

## Data Access Layer

Relational persistence with PostgreSQL via Entity Framework Core (`ApplicationDbContext`).
Configurations mapped in `AuctionHouse.Data.Configurations`:
- `ApplicationUserConfiguration` (`users`)
- `AuctionConfiguration` (`auctions`)
- `BidConfiguration` (`bids`)
- `MediaConfiguration` (`media`)
- `TagConfiguration` (`tags`)
- `AuctionTagConfiguration` (`auction_tags`)
- `ExternalPaymentConfiguration` (`external_payments`)

Static media binaries are stored in S3/Garage object storage via `IMediaStorage`, accessible directly by browser clients rather than proxying through application controllers.

## Business Logic Layer

Core business operations (auction lifecycle, bidding increments, hold reservations, and settlement) are managed by services implementing:
- `IAuctionService`: search, retrieval, create, update, delete, cancel, close early, finalize expired auctions
- `IBidService`: atomic bid placement, bid history, buyer bid retrieval
- `IUserService`: profile management, deposits, withdrawals, balance adjustments
- `IAuctionEventStream`: Server-Sent Events (SSE) notification stream
- `IAiDescriptionGenerator`: listing metadata suggestions from image files (`Microsoft.Extensions.AI`)

### API specification

Base path prefix: `/api` (configured via `VITE_API_BASE_URL` on the frontend, proxied to backend port `5011` in development).
Cookie-based session authentication with `credentials: include`. IDs are numbers (64-bit integers) on the wire and in the database, dates are ISO 8601 UTC instants, money is integer HUF. Lists are returned as bare arrays.

#### Models and DTOs

```ts
User = { id: number, fullName: string, email: string }
Balance = { available: number, locked: number }
Transaction = { id: number, amount: number, time: string, description: string }

AuctionImage = { id: number, url: string }
Auction = {
  id: number,
  sellerId: number,
  sellerName: string,
  name: string,
  description: string,
  startingPrice: number,
  bidIncrement: number,
  currentPrice: number,
  startsAt: string,
  endsAt: string,
  status: "upcoming" | "active" | "closed" | "cancelled",
  tags: string[],
  images: AuctionImage[],
  bidCount: number,
  isLeading: boolean
}

AuctionInput = {
  name: string,
  description: string,
  startingPrice: number,
  bidIncrement: number,
  startsAt: string,
  endsAt: string,
  tags: string[]
}

Bid = { id: number, amount: number, time: string, isMine: boolean }
ListingSuggestion = { name: string, description: string }

Filters = {
  q?: string,
  minPrice?: number,
  maxPrice?: number,
  status?: string,
  tags?: string,        // comma-separated tags
  tagMode?: "and" | "or",
  startsFrom?: string,
  startsTo?: string,
  endsFrom?: string,
  endsTo?: string,
  sort?: "ending" | "newest" | "price-asc" | "price-desc"
}
```

#### Endpoints

**Authentication & Account (`/api/account` and `/api/auth`)**

| Method | Path | Request Body | Response / Notes |
|---|---|---|---|
| POST | `/api/account/register` (or `/api/auth/register`) | `{ fullName, email, password }` | 201 Created with `UserDto` (`{ id, fullName, email }`), sets `auctionhouse.auth` session cookie |
| POST | `/api/account/login` (or `/api/auth/login`) | `{ email, password, rememberMe? }` | 200 OK with `UserDto`, sets `auctionhouse.auth` session cookie |
| POST | `/api/account/logout` (or `/api/auth/logout`) | *(empty)* | 204 No Content, signs out session |
| POST | `/api/account/password` | `{ oldPassword, newPassword }` | 204 No Content, changes password and keeps current session |
| POST | `/api/account/sign-out-everywhere` | *(none)* | 204 No Content, updates security stamp and keeps current session |

**User & Account (`/api/users/me`)**

| Method | Path | Request Body | Response / Notes |
|---|---|---|---|
| GET | `/api/users/me` | *(none)* | `User` (401 if unauthenticated) |
| PUT | `/api/users/me` | `{ fullName, email, password? }` | `User` profile update |
| DELETE | `/api/users/me` | *(none)* | 204 No Content (409 if blocked by active bids) |
| GET | `/api/users/me/balance` | *(none)* | `Balance` (`{ available, locked }`) |
| POST | `/api/users/me/balance/deposits` | `{ amount }` | 200 OK / 204 No Content |
| POST | `/api/users/me/balance/withdrawals` | `{ amount }` | 200 OK / 204 No Content (409 if above available) |
| GET | `/api/users/me/transactions` | *(none)* | `Transaction[]` |
| GET | `/api/users/me/auctions` | *(none)* | `Auction[]` created by current user |
| GET | `/api/users/me/bids` | *(none)* | `Auction[]` current user bid on (with `isLeading` state) |

**Auctions (`/api/auctions`)**

| Method | Path | Request / Query | Response / Notes |
|---|---|---|---|
| GET | `/api/auctions` | Query: `Filters` | `Auction[]` matching filters |
| POST | `/api/auctions` | `AuctionInput` (JSON) | `Auction` created |
| GET | `/api/auctions/{id}` | *(none)* | `Auction` details |
| PUT | `/api/auctions/{id}` | `AuctionInput` (JSON) | `Auction` updated (seller only, before start) |
| DELETE | `/api/auctions/{id}` | *(none)* | 204 No Content (seller only, before start) |
| POST | `/api/auctions/{id}/cancel` | *(none)* | 204 No Content (early termination, releases holds) |
| POST | `/api/auctions/{id}/close` | *(none)* | 204 No Content (early close: highest bidder wins) |
| POST | `/api/auctions/{id}/bids` | `{ amount }` | `Bid` placed (atomic validation against increment & hold) |
| GET | `/api/auctions/{id}/bids` | *(none)* | `Bid[]` (anonymous history with `isMine` flag) |
| POST | `/api/auctions/{id}/images` | Multipart `file` (PNG <= 5MB) | `AuctionImage` (`{ id, url }`) |
| DELETE | `/api/auctions/{id}/images/{imageId}` | *(none)* | 204 No Content |
| POST | `/api/auctions/ai-suggestions` | Multipart `files` | `ListingSuggestion` (`{ name, description }`) |
| GET | `/api/auctions/events` | Query: `Filters` | SSE stream (`text/event-stream`) for auction list updates |
| GET | `/api/auctions/{id}/events` | *(none)* | SSE stream (`text/event-stream`) for auction details |

Server-Sent Event names: `auction.created`, `auction.updated`, `auction.deleted`, `bid.placed`, `auction.closed`, `auction.cancelled`. Events include an `id:` for `Last-Event-ID` reconnection.

## Presentation Layer

React SPA with TypeScript, Mantine UI components, TanStack Query, and React Router.
State, data fetching, mutations, and optimistic updates reside in `frontend/src/api`:
- `client.ts`: type-safe HTTP & EventSource client communicating over `/api`
- `queries.ts` & `mutations.ts`: query keys and mutations invalidating affected caches
- `auth.ts`: authentication routing guard (`requireAuth`) redirecting guests to `/login?from=...`
