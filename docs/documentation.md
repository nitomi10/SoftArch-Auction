# Documentation

## Table of Contents

1. Table of Contents
1. Data Model
  1. Conceptual Entities
  1. Entity-Relation Diagram
  1. Entity and Schema Mapping
  1. Lifecycle and Transaction Scenarios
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

### Conceptual Entities

User
- user_id (PK)
- fullname
- email (unique)
- password_hash
- balance (non-negative)
- hold (non-negative)

Auction
- auction_id (PK)
- seller_user_id (nullable FK -> User, SET NULL when the seller is deleted)
- title
- description
- start_date
- end_date (must be after start_date)
- starting_price (non-negative)
- min_increment (positive)
- cancellation
- early_completion
- settled_at (nullable timestamp, concurrency token)

Media
- media_id (PK)
- auction_id (FK -> Auction, CASCADE on delete)
- blob_id  # identifier of the concrete media file in the object storage

Tag
- tag_id (PK)
- name
- normalized_name (unique)

AuctionTag
- auction_id (PK, FK -> Auction, CASCADE on delete)
- tag_id (PK, FK -> Tag, CASCADE on delete)

Bid
- bid_id (PK)
- buyer_user_id (nullable FK -> User, SET NULL when the buyer is deleted)
- auction_id (FK -> Auction, RESTRICT on delete)
- amount (non-negative)
- placed_at

ExternalPayment
- payment_id (PK)
- user_id (nullable FK -> User, SET NULL when the user is deleted)
- type  # DEPOSIT / WITHDRAWAL
- amount (positive)
- created_at

### Entity-Relation Diagram

Generated with `erd` from [er_diagram.er](figures/er_diagram.er):

![Entity-Relation Diagram](figures/er_diagram.png)

### Entity and Schema Mapping

The table below maps each conceptual entity to its .NET EF Core entity class in `AuctionHouse.Business.Entities` and its PostgreSQL table configured in `AuctionHouse.Data.Configurations`:

| Conceptual Entity | .NET EF Core Entity Class | PostgreSQL Table |
|---|---|---|
| `User` | `ApplicationUser` | `users` |
| `Auction` | `Auction` | `auctions` |
| `Media` | `Media` | `media` |
| `Tag` | `Tag` | `tags` |
| `AuctionTag` | `AuctionTag` | `auction_tags` |
| `Bid` | `Bid` | `bids` |
| `ExternalPayment` | `ExternalPayment` | `external_payments` |

Because `ApplicationDbContext` derives from `IdentityUserContext<ApplicationUser, long>`, ASP.NET Core Identity also maps three auxiliary tables in PostgreSQL without custom domain entities (`AspNetUserClaims` for `IdentityUserClaim<long>`, `AspNetUserLogins` for `IdentityUserLogin<long>`, and `AspNetUserTokens` for `IdentityUserToken<long>`). Role tables (`AspNetRoles`, `AspNetRoleClaims`, `AspNetUserRoles`) are omitted.

#### `User` -> `ApplicationUser` -> `users`

| Conceptual Field | .NET EF Core Property (`ApplicationUser`) | PostgreSQL Column (`users`) | Type & Constraints |
|---|---|---|---|
| `user_id` | `Id` *(inherited from `IdentityUser<long>`)* | `user_id` | `bigint`, PK, identity |
| `fullname` | `FullName` | `fullname` | `character varying(200)`, NOT NULL |
| `email` | `Email` *(inherited)* | `email` | `character varying(320)`, NOT NULL, unique index |
| `password_hash` | `PasswordHash` *(inherited)* | `password_hash` | `text`, NOT NULL |
| `balance` | `Balance` | `balance` | `numeric(18,2)`, NOT NULL, `CHECK ("balance" >= 0)` |
| `hold` | `Hold` | `hold` | `numeric(18,2)`, NOT NULL, `CHECK ("hold" >= 0)` |

In addition to the conceptual domain fields above, `ApplicationUser` inherits ASP.NET Core Identity columns that remain mapped in `users` with their default property/column names: `UserName` (`character varying(256)`), `NormalizedUserName` (`character varying(256)`, unique index `UserNameIndex`), `NormalizedEmail` (`character varying(256)`, index `EmailIndex`), `EmailConfirmed` (`boolean`, NOT NULL), `SecurityStamp` (`text`), `ConcurrencyStamp` (`text`, concurrency token), `PhoneNumber` (`text`), `PhoneNumberConfirmed` (`boolean`, NOT NULL), `TwoFactorEnabled` (`boolean`, NOT NULL), `LockoutEnd` (`timestamp with time zone`), `LockoutEnabled` (`boolean`, NOT NULL), and `AccessFailedCount` (`integer`, NOT NULL).

#### `Auction` -> `Auction` -> `auctions`

| Conceptual Field | .NET EF Core Property (`Auction`) | PostgreSQL Column (`auctions`) | Type & Constraints |
|---|---|---|---|
| `auction_id` | `AuctionId` | `auction_id` | `bigint`, PK, identity |
| `seller_user_id` | `SellerUserId` | `seller_user_id` | `bigint`, nullable, FK -> `users(user_id)` (`ON DELETE SET NULL`), indexed |
| `title` | `Title` | `title` | `character varying(200)`, NOT NULL |
| `description` | `Description` | `description` | `text`, NOT NULL |
| `start_date` | `StartDate` | `start_date` | `timestamp with time zone`, NOT NULL, indexed |
| `end_date` | `EndDate` | `end_date` | `timestamp with time zone`, NOT NULL, indexed, `CHECK ("end_date" > "start_date")` |
| `starting_price` | `StartingPrice` | `starting_price` | `numeric(18,2)`, NOT NULL, `CHECK ("starting_price" >= 0)` |
| `min_increment` | `MinIncrement` | `min_increment` | `numeric(18,2)`, NOT NULL, `CHECK ("min_increment" > 0)` |
| `cancellation` | `Cancellation` | `cancellation` | `boolean`, NOT NULL |
| `early_completion` | `EarlyCompletion` | `early_completion` | `boolean`, NOT NULL |
| `settled_at` | `SettledAt` | `settled_at` | `timestamp with time zone`, nullable, concurrency token |

*(Computed/unmapped members on `Auction`: `Leader`, `CurrentPrice`, and `GetStatus(DateTime)`.)*

#### `Media` -> `Media` -> `media`

| Conceptual Field | .NET EF Core Property (`Media`) | PostgreSQL Column (`media`) | Type & Constraints |
|---|---|---|---|
| `media_id` | `MediaId` | `media_id` | `bigint`, PK, identity |
| `auction_id` | `AuctionId` | `auction_id` | `bigint`, NOT NULL, FK -> `auctions(auction_id)` (`ON DELETE CASCADE`), indexed |
| `blob_id` | `BlobId` | `blob_id` | `text`, NOT NULL |

#### `Tag` -> `Tag` -> `tags`

| Conceptual Field | .NET EF Core Property (`Tag`) | PostgreSQL Column (`tags`) | Type & Constraints |
|---|---|---|---|
| `tag_id` | `TagId` | `tag_id` | `bigint`, PK, identity |
| `name` | `Name` | `name` | `character varying(100)`, NOT NULL |
| `normalized_name` | `NormalizedName` | `normalized_name` | `character varying(400)`, NOT NULL, unique index |

#### `AuctionTag` -> `AuctionTag` -> `auction_tags`

| Conceptual Field | .NET EF Core Property (`AuctionTag`) | PostgreSQL Column (`auction_tags`) | Type & Constraints |
|---|---|---|---|
| `auction_id` | `AuctionId` | `auction_id` | `bigint`, composite PK, FK -> `auctions(auction_id)` (`ON DELETE CASCADE`) |
| `tag_id` | `TagId` | `tag_id` | `bigint`, composite PK, FK -> `tags(tag_id)` (`ON DELETE CASCADE`), indexed |

#### `Bid` -> `Bid` -> `bids`

| Conceptual Field | .NET EF Core Property (`Bid`) | PostgreSQL Column (`bids`) | Type & Constraints |
|---|---|---|---|
| `bid_id` | `BidId` | `bid_id` | `bigint`, PK, identity |
| `buyer_user_id` | `BuyerUserId` | `buyer_user_id` | `bigint`, nullable, FK -> `users(user_id)` (`ON DELETE SET NULL`), indexed |
| `auction_id` | `AuctionId` | `auction_id` | `bigint`, NOT NULL, FK -> `auctions(auction_id)` (`ON DELETE RESTRICT`), indexed |
| `amount` | `Amount` | `amount` | `numeric(18,2)`, NOT NULL, `CHECK ("amount" >= 0)` |
| `placed_at` | `PlacedAt` | `placed_at` | `timestamp with time zone`, NOT NULL |

#### `ExternalPayment` -> `ExternalPayment` -> `external_payments`

| Conceptual Field | .NET EF Core Property (`ExternalPayment`) | PostgreSQL Column (`external_payments`) | Type & Constraints |
|---|---|---|---|
| `payment_id` | `PaymentId` | `payment_id` | `bigint`, PK, identity |
| `user_id` | `UserId` | `user_id` | `bigint`, nullable, FK -> `users(user_id)` (`ON DELETE SET NULL`), indexed |
| `type` | `Type` (`ExternalPaymentType`) | `type` | `character varying(20)`, NOT NULL (`"DEPOSIT"` / `"WITHDRAWAL"`) |
| `amount` | `Amount` | `amount` | `numeric(18,2)`, NOT NULL, `CHECK ("amount" > 0)` |
| `created_at` | `CreatedAt` | `created_at` | `timestamp with time zone`, NOT NULL |

### Lifecycle and Transaction Scenarios

Deleting a user physically removes the Identity account. Auction seller, bid buyer and external
payment user references use `ON DELETE SET NULL`, preserving historical auction, bid and payment
records without retaining the deleted user's identity. Before deletion, upcoming seller auctions
are removed, active seller auctions are cancelled and their leader's hold is released; deletion is
blocked while the user has any bid on an active auction. These changes and the account deletion run
in one database transaction.

#### Scenario 1: `userA` places a bid on `auctionX` of `userB` for 1000 HUF (`c`: buyer fee / commission)

```diff
  auctions(auction_id=x, seller_user_id=b)
- users(user_id=a, balance=1500, hold=500)
+ users(user_id=a, balance=500-c, hold=1500+c)
  users(user_id=b, balance=0, hold=1000)
+ bids(bid_id=1, buyer_user_id=a, auction_id=x, amount=1000, placed_at=now)
```

#### Scenario 2: `userA` deposits 1000 HUF

```diff
- users(user_id=a, balance=1500, hold=500)
+ users(user_id=a, balance=2500, hold=500)
+ external_payments(payment_id=1, user_id=a, type=DEPOSIT, amount=1000, created_at=now)
```

#### Scenario 3: `userA` wins `auctionX` of `userB` with early completion for 1000 HUF (`c`: buyer fee / commission)

```diff
- auctions(auction_id=x, seller_user_id=b, early_completion=false, settled_at=null)
+ auctions(auction_id=x, seller_user_id=b, early_completion=true, settled_at=now)
- users(user_id=a, balance=500, hold=1500+c)
+ users(user_id=a, balance=500, hold=500)
- users(user_id=b, balance=0, hold=1000)
+ users(user_id=b, balance=1000, hold=1000)
  bids(bid_id=1, buyer_user_id=a, auction_id=x, amount=1000)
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

The web application follows a three-layer architecture. This means that it is decomposed into three separate layers: presentation, business logic, and data access.

The Data Accesss Layer (DAL) is concerned with the persistence of data in the application, while the Business Logic Layer (BLL) is responsible for defining the entities of the domain and their relations in the system. Moreover, it also implements the main functionality of the application including the relevant business rules in the domain.
Finally, the Presentation Layer (PL) is responsible for exposing the business layer to users, by maintaining views, handling input, etc.

In terms of the physical view of the architecture, the web application is similar to its logical view, as it also follows a three-tier architecture, where the tiers are the client, the application, and the data tier, respectively. The client tier is realized by the frontend of the application that connects to, and sends requests (think of queries and commands) the API exposed by the backend -- the single logical entity in the application tier --, which in turn
The containerized deployment model of the application supports to run the components implementing each tier either next to each other, or in a physically decoupled manner.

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

The frontend follows a single-page application (SPA)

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
