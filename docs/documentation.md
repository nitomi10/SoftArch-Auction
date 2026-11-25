# Documentation

## Table of Contents

1. Table of Contents
1. Data Model
1. UI Design
  1. Sitemap
1. Architecture
  1. Overview
  1. Database
  1. Backend
    1. Data Access Layer
    1. Business Logic Layer
    1. Presentation Layer
  1. Frontend
1. Deployment Guide
1. Tools
1. Summary
1. Future Work
1. References

## Data Model

#### Tables

User
- user_id (PK)
- fullname
- email
- password_hash
- balance
- hold

Auction
- auction_id (PK)
- seller_user_id (nullable FK, SET NULL when the seller is deleted)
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
- buyer_user_id (nullable FK, SET NULL when the buyer is deleted)
- auction_id (FK)
- amount
- placed_at

ExternalPayment
- payment_id (PK)
- user_id (nullable FK, SET NULL when the user is deleted)
- type # DEPOSIT/WITHDRAWAL
- amount
- created_at

Deleting a user physically removes the Identity account. Auction seller, bid buyer and external
payment user references use `ON DELETE SET NULL`, preserving historical auction, bid and payment
records without retaining the deleted user's identity. Before deletion, upcoming seller auctions
are removed, active seller auctions are cancelled and their leader's hold is released; deletion is
blocked while the user has any bid on an active auction. These changes and the account deletion run
in one database transaction.

#### Scenario1: userA places a bid on auctionX of userB for 1000 HUF (c: commission)

```diff
  auction(auction_id=x, seller_user_id=b)
- user(user_id=a, balance=1500, hold=500)
+ user(user_id=a, balance=500-c, hold=1500+c)
  user(user_id=b, balance=0, hold=1000)
+ bid(bid_id=1,buyer_user_id=a,auction_id=x,amount=1000,placed_at=now)
```

#### Scenario2: userA deposits 1000 HUF

```diff
- user(user_id=a, balance=1500, hold=500)
+ user(user_id=a, balance=2500, hold=500)
+ external_payment(payment_id=1, user_id=a, type=DEPOSIT, amount=1000, created_at=now)
```

#### Scenario3: userA wins auctionX of userB with early completion for 1000 HUF (c: commission)

```diff
- auction(auction_id=x, seller_user_id=b, early_completion=false)
+ auction(auction_id=x, seller_user_id=b, early_completion=true)
- user(user_id=a, balance=500, hold=1500+c)
+ user(user_id=a, balance=500, hold=500)
- user(user_id=b, balance=0, hold=1000)
+ user(user_id=b, balance=1000, hold=1000)
  bid(bid_id=1,buyer_user_id=a,auction_id=x,amount=1000)
```

## Sitemap & Page Design

- Header
    - Website name and logo
    - User
        - Name
        - Balance
    - Navigation
- Home page
    - Show X auctions per page, sorted by a selected criterion
    - Login option; when logged in, show the username, account details, and profile
    - Search and filters
    - Auction card
        - Name
        - Seller
        - Current bid
        - Timing
            - If the auction has started, show its end time or time remaining
            - If it has not started, show its start time
        - One image
        - Three-line description
        - A few tags
- Auction details page
    - For all users
        - Summary layout similar to the home page
        - Full description
        - All tags
        - Multiple images
        - Current bid
        - Several similar auctions based on tags
        - Auction bid history (?)
    - For buyers
        - Bid button
    - For sellers
        - Edit controls (only before the auction starts; alternatively, use a separate page)
        - Cancel auction
        - Close auction
        - Delete button
- Auction editor
    - Price / bid increment
    - Name
    - Description (AI generation button)
    - Image list with delete buttons
    - Start and end times
- New auction page
    - Same fields as the editor, but creates a new auction
- Auctions page (read-only)
    - Sorting control
    - My auctions
        - Name and image
        - End time
        - Current bid
        - "Create new auction" button at the top of the list
    - Auctions I've bid on
        - Name, image, and seller
        - End time
        - Current bid
        - Indicator showing whether my bid is the highest
- User profile editing page
    - Name
    - Email
    - Password
    - Delete account
- Finance
    - Current balance
    - Top up and withdraw
    - Transaction list
- Login page
    - Email
    - Password
- Registration page
    - Name
    - Email
    - Password

## Architecture

### Database

### Backend

The backend follows a three-layer architecture. The API references Business and Data, and Data
references Business. Controllers call business service interfaces, and services return DTOs,
never EF Core entities. The exception is `AccountController`, which signs users in and out through
ASP.NET Core Identity's `UserManager` and `SignInManager` directly.

| Project | Responsibility |
|---|---|
| `AuctionHouse.Api` | Controllers, exception middleware, service registration, mock services |
| `AuctionHouse.Business` | Entities, DTOs, service and repository interfaces, services, mapping, exceptions |
| `AuctionHouse.Data` | EF Core `ApplicationDbContext`, configurations, migrations, repositories, Identity, S3 storage, event stream |

Setting `UseMockServices=true` (launch profile `mock`) runs the API without PostgreSQL or object
storage: Identity uses an EF Core in-memory database, and `IAuctionService`, `IBidService`,
`IUserService` and `IAiDescriptionGenerator` are replaced by the in-memory implementations in
`AuctionHouse.Api/Mocks`. At startup it seeds the accounts `buyer@example.com` and
`seller@example.com` (password `Mock-Password-1`). Data is lost on restart.

#### Data Access Layer

Relational persistence with PostgreSQL via Entity Framework Core. `ApplicationDbContext` derives
from `IdentityUserContext<ApplicationUser, long>`, so Identity's role tables are not mapped
(migration `RemoveRolesRenameAuctionTitle`). Configurations in `AuctionHouse.Data.Configurations`:
- `ApplicationUserConfiguration` (`users`)
- `AuctionConfiguration` (`auctions`)
- `BidConfiguration` (`bids`)
- `MediaConfiguration` (`media`)
- `TagConfiguration` (`tags`)
- `AuctionTagConfiguration` (`auction_tags`)
- `ExternalPaymentConfiguration` (`external_payments`; the `ExternalPaymentType` enum is stored as `DEPOSIT`/`WITHDRAWAL`)

Repositories (interfaces in `AuctionHouse.Business.Repositories`, implementations in
`AuctionHouse.Data.Repositories`): `IAuctionRepository`, `IBidRepository`, `IUserRepository`,
`IMediaRepository`, `ITagRepository` and `IExternalPaymentRepository`, plus `IUnitOfWork`.

Static media binaries are stored in S3/Garage object storage via `IMediaStorage`, accessible
directly by browser clients rather than proxying through application controllers.

Authentication uses ASP.NET Core Identity with only the application cookie (`auctionhouse.auth`,
HttpOnly, Secure, SameSite=Lax, 14-day sliding expiry) and no roles. Passwords follow Identity's
default rules with a minimum length of 12: at least one lowercase letter, uppercase letter, digit and
symbol. The frontend's registration and profile forms check the same rules (`features/auth/schemas.ts`).

#### Business Logic Layer

Core business operations (auction lifecycle, bidding increments, hold reservations, and settlement)
are managed by services implementing:
- `IAuctionService`: search, retrieval, create, update, delete, cancel, close early, images, seller and bidder auctions, finalize expired auctions
- `IBidService`: bid placement and anonymous bid history
- `IUserService`: profile, account deletion, balance, deposits, withdrawals, transactions
- `IAuctionEventStream`: in-process publish/subscribe for Server-Sent Events (singleton)
- `IAiDescriptionGenerator`: listing suggestions from images (`Microsoft.Extensions.AI`)

Business errors are exceptions. `ExceptionHandlingMiddleware` turns them into problem details with
the message as `detail`; any other exception is left to ASP.NET Core (500):

| Exception | Status |
|---|---|
| `System.ComponentModel.DataAnnotations.ValidationException` | 422 |
| `UnauthorizedAccessException` | 403 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |

`NotFoundException` and `ConflictException` are custom because the closest built-in types
(`KeyNotFoundException`, `InvalidOperationException`) are also thrown by framework code, which would
turn bugs into 404 or 409 responses.

Implementation status: the mock services implement the whole API. The database-backed
`AuctionService` and `BidService` remain stubs; `UserService` implements profile, deletion, balance
and transaction operations, using the implemented repositories.
#### API specification

Base path: `/api`. In development the Vite dev server proxies `/api` to `http://localhost:8080`.
Requests carry the session cookie (`credentials: include`). IDs are 64-bit integers, dates are
ISO 8601 UTC instants, and money is whole HUF. Lists are bare arrays. Errors are problem details.

##### Models and DTOs

The TypeScript types are in `frontend/src/api/types.ts`; the C# records in `AuctionHouse.Business.Dtos`
serialize to the same camelCase shapes.

```ts
User = { id: number, fullName: string, email: string }                  // UserDto
Balance = { available: number, locked: number }                         // BalanceDto
Transaction = { id: number, amount: number, time: string, description: string } // TransactionDto

AuctionImage = { id: number, url: string }                              // AuctionImageDto
Auction = {                                                             // AuctionDto
  id: number,
  sellerId: number | null, // null after the seller deletes their account
  sellerName: string,
  title: string,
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

AuctionInput = {                                                        // AuctionInputDto
  title: string,
  description: string,
  startingPrice: number,
  bidIncrement: number,
  startsAt: string,
  endsAt: string,
  tags: string[]
}

Bid = { id: number, amount: number, time: string, isMine: boolean }     // BidDto
ListingSuggestion = { title: string, description: string }              // ListingSuggestionDto

Filters = {                                                             // AuctionFilterDto (query string)
  q?: string,
  minPrice?: number,
  maxPrice?: number,
  status?: "upcoming" | "active" | "closed" | "cancelled",
  tags?: string[],       // repeated: tags=a&tags=b
  tagMode?: "any" | "all",
  startsAfter?: string,  // with endsBefore: auctions running within a time window
  endsBefore?: string,
  sort?: "ending" | "newest" | "priceAsc" | "priceDesc"
}
```

##### Endpoints

**Authentication (`/api/auth`)**

| Method | Path | Request Body | Response / Notes |
|---|---|---|---|
| POST | `/api/auth/register` | `{ fullName, email, password }` | 201 `User`, sets the session cookie (400 with Identity's errors if rejected) |
| POST | `/api/auth/login` | `{ email, password, rememberMe? }` | 200 `User`, sets the session cookie (401 if invalid, 423 if locked out) |
| POST | `/api/auth/logout` | *(none)* | 204, clears the session cookie |
| POST | `/api/auth/password` | `{ oldPassword, newPassword }` | 204, changes the password and keeps the session |

**Current user (`/api/users/me`, requires sign-in)**

| Method | Path | Request Body | Response / Notes |
|---|---|---|---|
| GET | `/api/users/me` | *(none)* | `User` (401 if signed out or the account no longer exists) |
| PUT | `/api/users/me` | `{ fullName, email, password? }` | `User`; the password changes only when given |
| DELETE | `/api/users/me` | *(none)* | 204 and signs out (409 while the user has bids on active auctions) |
| GET | `/api/users/me/balance` | *(none)* | `Balance` |
| POST | `/api/users/me/balance/deposits` | `{ amount }` | `Balance` |
| POST | `/api/users/me/balance/withdrawals` | `{ amount }` | `Balance` (409 if above the available balance) |
| GET | `/api/users/me/transactions` | *(none)* | `Transaction[]`, newest first |
| GET | `/api/users/me/auctions` | *(none)* | `Auction[]` created by the user |
| GET | `/api/users/me/bids` | *(none)* | `Auction[]` the user bid on, with `isLeading` |

**Auctions (`/api/auctions`)**

| Method | Path | Request / Query | Response / Notes |
|---|---|---|---|
| GET | `/api/auctions` | Query: `Filters` | `Auction[]` (400 for unknown `status`, `sort` or `tagMode`) |
| POST | `/api/auctions` | `AuctionInput` | 201 `Auction` |
| GET | `/api/auctions/{id}` | *(none)* | `Auction` |
| PUT | `/api/auctions/{id}` | `AuctionInput` | `Auction` (seller only, before start) |
| DELETE | `/api/auctions/{id}` | *(none)* | 204 (seller only, before start) |
| POST | `/api/auctions/{id}/cancel` | *(none)* | 204 (seller only, active auctions; releases the leader's hold) |
| POST | `/api/auctions/{id}/close` | *(none)* | 204 (seller only, active auctions; the leader wins) |
| POST | `/api/auctions/{id}/bids` | `{ amount }` | 201 `Bid` (409 if below the minimum bid or not covered by the balance) |
| GET | `/api/auctions/{id}/bids` | *(none)* | `Bid[]`, newest first, anonymous apart from `isMine` |
| POST | `/api/auctions/{id}/images` | Multipart `file` (PNG, at most 5 MB) | 201 `AuctionImage` (seller only, before start) |
| DELETE | `/api/auctions/{id}/images/{imageId}` | *(none)* | 204 (seller only, before start) |
| POST | `/api/auctions/ai-suggestions` | Multipart `files` (PNG) | `ListingSuggestion` from the first file (501 if no generator is configured) |
| GET | `/api/auctions/events` | *(query ignored)* | SSE stream of all auction events |
| GET | `/api/auctions/{id}/events` | *(none)* | SSE stream of one auction's events |

Server-Sent Event names: `auction.created`, `auction.updated`, `auction.deleted`, `bid.placed`,
`auction.closed`, `auction.cancelled`. Each event has an `id:` and the JSON data
`{ id, type, auctionId }`. Clients refetch affected queries when an event arrives. Events are
in-process only, so with several backend instances each client only sees events from its own
instance.

#### Presentation Layer

React SPA with TypeScript, Mantine UI components, TanStack Query, and React Router.
State, data fetching, mutations, and optimistic updates reside in `frontend/src/api`:
- `client.ts`: type-safe HTTP & EventSource client communicating over `/api`, or the browser-only demo adapter (`demo.ts`)
- `queries.ts` & `mutations.ts`: query keys and mutations invalidating affected caches
- `auth.ts`: authentication routing guard (`requireAuth`) redirecting guests to `/login?from=...`

Input limits shared with the backend are in `frontend/src/lib/limits.ts` (for example, the password
length and titles of at most 120 characters).

`frontend/tests/live.test.ts` drives every endpoint and both event streams through the frontend's
own client against a running backend; see the README for how to run it.

### Frontend

TODO

## Deployment Guide

From the beginning, it was a core requirement to design and implement the web application in a way that it can be seamlessly deployed on any containerization platform. For this reason, there are no other constraints on the runtime.

System requirements:

- Docker Engine 29.10.0 with Docker Client & Docker Compose
- CPU: >= 2 cores
- RAM: >= 256 MB
- Disk: >= 1200 MB

## Tools

TODO: elaborate on tool usage scenarios (brief use cases)
- Visual Studio: ...
- Visual Studio Code: ...
- Docker: ...
- Plant UML: ...
- GitHub: ...

## Summary

TODO

## Future Work

TODO (mention things like performance/engineering-enhancements (improved scalability, decoupled layers, better separation of concerns with microservices), and business features (integration with real payment processors, ledger, ML-based content policy auditing))

## References

TODO (maybe include the relevant sources from [references](/docs/references.md), but cross check it with actual dependencies of the backend's [Api](/backend/src/AuctionHouse.Api/AuctionHouse.Api.csproj), [Business](/backend/src/AuctionHouse.Business/AuctionHouse.Business.csproj), [Data](/backend/src/AuctionHouse.Data/AuctionHouse.Data.csproj) and the [frontend](/frontend/package.json))
