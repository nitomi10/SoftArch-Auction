# Documentation

## Table of Contents

1. [Table of Contents](#table-of-contents)
1. [Introduction](#introduction)
1. [Data Model](#data-model)
   1. [Conceptual Entities](#conceptual-entities)
   1. [Entity-Relation Diagram](#entity-relation-diagram)
   1. [Object Model](#object-model)
   1. [Entity and Schema Mapping](#entity-and-schema-mapping)
   1. [Lifecycle and Transaction Scenarios](#lifecycle-and-transaction-scenarios)
1. [UI Design](#ui-design)
   1. [Sitemap](#sitemap)
   1. [Page Design](#page-design)
      1. [Discover Page Component Wireframe](#discover-page-component-wireframe)
1. [Architecture](#architecture)
   1. [Overview](#overview)
   1. [Database](#database)
   1. [Backend](#backend)
      1. [Data Access Layer](#data-access-layer)
      1. [Business Logic Layer](#business-logic-layer)
      1. [Auctions](#auctions)
      1. [AI-Assisted Listing Suggestions](#ai-assisted-listing-suggestions)
      1. [Sequence Diagrams](#sequence-diagrams)
      1. [API Specification](#api-specification)
      1. [Presentation Layer](#presentation-layer)
   1. [Frontend](#frontend)
      1. [Design Principles and Technology Stack](#design-principles-and-technology-stack)
      1. [Frontend Component and Data Flow Diagram](#frontend-component-and-data-flow-diagram)
      1. [Module Architecture](#module-architecture)
      1. [Routing and Authentication Guard](#routing-and-authentication-guard)
      1. [Server State, Caching, and Live Updates](#server-state-caching-and-live-updates)
      1. [Forms, Validation, and Shared Rules](#forms-validation-and-shared-rules)
      1. [Build and Demo Mode](#build-and-demo-mode)
1. [Testing](#testing)
   1. [Testing Strategy](#testing-strategy)
   1. [Backend Tests](#backend-tests)
   1. [Frontend Tests](#frontend-tests)
   1. [Running the Test Suites](#running-the-test-suites)
1. [Security Considerations](#security-considerations)
1. [Infrastructure](#infrastructure)
1. [Deployment Guide](#deployment-guide)
   1. [Installation Process](#installation-process)
1. [Tools](#tools)
1. [Summary](#summary)
1. [Future Work](#future-work)
1. [References](#references)

## Introduction

Auction House is a web application built to conduct real-time, English-style online auctions on a unified platform. Following the project specification, the software is designed to support the full auction lifecycle-publishing, listing, modifying, deleting, closing, and bidding on auctions, even under a large volume of listings and attached documents, while leaving user and content moderation outside the scope of the project.

To use the platform, visitors can browse, search, filter, and sort auctions or inspect individual item details and anonymous bid histories, with changes delivered live via Server-Sent Events. Signed-in users manage their profile and simulated HUF balance through deposits and withdrawals, publish new auctions with schedules, pricing rules, tags, and PNG photos (optionally using AI to suggest a title, description, and tags from uploaded images), and place bids where the bid amount plus a 5% buyer fee is held until outbid, cancelled, or settled. Sellers can edit or delete upcoming auctions and close or cancel active ones, while expired auctions are settled automatically.

The system follows a three-tier architecture (and inside the backend, a three-layer), with containerization as the first-class deployment model, consisting of a React single-page frontend, an ASP.NET Core backend API, a PostgreSQL relational database, S3-compatible object storage (Garage) for auction images, and an nginx reverse proxy for TLS termination and static asset serving in production. Packaged with Docker and Docker Compose, it runs across GNU/Linux, Windows Server, or cloud and container orchestration platforms, requiring only a standard web browser on the client side.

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
- blob_id # identifier of the concrete media file in the object storage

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
- type # DEPOSIT / WITHDRAWAL
- amount (positive)
- created_at

### Entity-Relation Diagram

The following ER diagram visualizes the relations between the entities of the system described previously.

![Entity-Relation Diagram](figures/er_diagram.png)

### Object Model

The entities are plain C# classes in the business layer with no persistence attributes; EF Core
configurations in the data layer map them to tables, and the API exposes them only as DTOs.
`ApplicationUser` extends Identity's user with the name, the money fields and its navigation
collections.

An auction has no stored status. `GetStatus(now)` derives it from the two flags and the two dates,
so an auction becomes active or closed when the clock passes `StartDate` or `EndDate`, without a
job having to update a row. `Leader` (the highest bid) and `CurrentPrice` are computed the same way
from the loaded bids.

![Object Model](figures/domain_class.png)

### Entity and Schema Mapping

The table below maps each conceptual entity to its .NET EF Core entity class in `AuctionHouse.Business.Entities` and its PostgreSQL table configured in `AuctionHouse.Data.Configurations`:

| Conceptual Entity | .NET EF Core Entity Class | PostgreSQL Table    |
| ----------------- | ------------------------- | ------------------- |
| `User`            | `ApplicationUser`         | `users`             |
| `Auction`         | `Auction`                 | `auctions`          |
| `Media`           | `Media`                   | `media`             |
| `Tag`             | `Tag`                     | `tags`              |
| `AuctionTag`      | `AuctionTag`              | `auction_tags`      |
| `Bid`             | `Bid`                     | `bids`              |
| `ExternalPayment` | `ExternalPayment`         | `external_payments` |

Because `ApplicationDbContext` derives from `IdentityUserContext<ApplicationUser, long>`, ASP.NET Core Identity also maps three auxiliary tables in PostgreSQL without custom domain entities (`AspNetUserClaims` for `IdentityUserClaim<long>`, `AspNetUserLogins` for `IdentityUserLogin<long>`, and `AspNetUserTokens` for `IdentityUserToken<long>`). Role tables (`AspNetRoles`, `AspNetRoleClaims`, `AspNetUserRoles`) are omitted.

#### `User` -> `ApplicationUser` -> `users`

| Conceptual Field | .NET EF Core Property (`ApplicationUser`)    | PostgreSQL Column (`users`) | Type & Constraints                                  |
| ---------------- | -------------------------------------------- | --------------------------- | --------------------------------------------------- |
| `user_id`        | `Id` _(inherited from `IdentityUser<long>`)_ | `user_id`                   | `bigint`, PK, identity                              |
| `fullname`       | `FullName`                                   | `fullname`                  | `character varying(200)`, NOT NULL                  |
| `email`          | `Email` _(inherited)_                        | `email`                     | `character varying(320)`, NOT NULL, unique index    |
| `password_hash`  | `PasswordHash` _(inherited)_                 | `password_hash`             | `text`, NOT NULL                                    |
| `balance`        | `Balance`                                    | `balance`                   | `numeric(18,2)`, NOT NULL, `CHECK ("balance" >= 0)` |
| `hold`           | `Hold`                                       | `hold`                      | `numeric(18,2)`, NOT NULL, `CHECK ("hold" >= 0)`    |

In addition to the conceptual domain fields above, `ApplicationUser` inherits ASP.NET Core Identity columns that remain mapped in `users` with their default property/column names: `UserName` (`character varying(256)`), `NormalizedUserName` (`character varying(256)`, unique index `UserNameIndex`), `NormalizedEmail` (`character varying(256)`, index `EmailIndex`), `EmailConfirmed` (`boolean`, NOT NULL), `SecurityStamp` (`text`), `ConcurrencyStamp` (`text`, concurrency token), `PhoneNumber` (`text`), `PhoneNumberConfirmed` (`boolean`, NOT NULL), `TwoFactorEnabled` (`boolean`, NOT NULL), `LockoutEnd` (`timestamp with time zone`), `LockoutEnabled` (`boolean`, NOT NULL), and `AccessFailedCount` (`integer`, NOT NULL).

#### `Auction` -> `Auction` -> `auctions`

| Conceptual Field   | .NET EF Core Property (`Auction`) | PostgreSQL Column (`auctions`) | Type & Constraints                                                                 |
| ------------------ | --------------------------------- | ------------------------------ | ---------------------------------------------------------------------------------- |
| `auction_id`       | `AuctionId`                       | `auction_id`                   | `bigint`, PK, identity                                                             |
| `seller_user_id`   | `SellerUserId`                    | `seller_user_id`               | `bigint`, nullable, FK -> `users(user_id)` (`ON DELETE SET NULL`), indexed         |
| `title`            | `Title`                           | `title`                        | `character varying(200)`, NOT NULL                                                 |
| `description`      | `Description`                     | `description`                  | `text`, NOT NULL                                                                   |
| `start_date`       | `StartDate`                       | `start_date`                   | `timestamp with time zone`, NOT NULL, indexed                                      |
| `end_date`         | `EndDate`                         | `end_date`                     | `timestamp with time zone`, NOT NULL, indexed, `CHECK ("end_date" > "start_date")` |
| `starting_price`   | `StartingPrice`                   | `starting_price`               | `numeric(18,2)`, NOT NULL, `CHECK ("starting_price" >= 0)`                         |
| `min_increment`    | `MinIncrement`                    | `min_increment`                | `numeric(18,2)`, NOT NULL, `CHECK ("min_increment" > 0)`                           |
| `cancellation`     | `Cancellation`                    | `cancellation`                 | `boolean`, NOT NULL                                                                |
| `early_completion` | `EarlyCompletion`                 | `early_completion`             | `boolean`, NOT NULL                                                                |
| `settled_at`       | `SettledAt`                       | `settled_at`                   | `timestamp with time zone`, nullable, concurrency token                            |

_(Computed/unmapped members on `Auction`: `Leader`, `CurrentPrice`, and `GetStatus(DateTime)`.)_

#### `Media` -> `Media` -> `media`

| Conceptual Field | .NET EF Core Property (`Media`) | PostgreSQL Column (`media`) | Type & Constraints                                                              |
| ---------------- | ------------------------------- | --------------------------- | ------------------------------------------------------------------------------- |
| `media_id`       | `MediaId`                       | `media_id`                  | `bigint`, PK, identity                                                          |
| `auction_id`     | `AuctionId`                     | `auction_id`                | `bigint`, NOT NULL, FK -> `auctions(auction_id)` (`ON DELETE CASCADE`), indexed |
| `blob_id`        | `BlobId`                        | `blob_id`                   | `text`, NOT NULL                                                                |

#### `Tag` -> `Tag` -> `tags`

| Conceptual Field  | .NET EF Core Property (`Tag`) | PostgreSQL Column (`tags`) | Type & Constraints                               |
| ----------------- | ----------------------------- | -------------------------- | ------------------------------------------------ |
| `tag_id`          | `TagId`                       | `tag_id`                   | `bigint`, PK, identity                           |
| `name`            | `Name`                        | `name`                     | `character varying(100)`, NOT NULL               |
| `normalized_name` | `NormalizedName`              | `normalized_name`          | `character varying(400)`, NOT NULL, unique index |

#### `AuctionTag` -> `AuctionTag` -> `auction_tags`

| Conceptual Field | .NET EF Core Property (`AuctionTag`) | PostgreSQL Column (`auction_tags`) | Type & Constraints                                                          |
| ---------------- | ------------------------------------ | ---------------------------------- | --------------------------------------------------------------------------- |
| `auction_id`     | `AuctionId`                          | `auction_id`                       | `bigint`, composite PK, FK -> `auctions(auction_id)` (`ON DELETE CASCADE`)  |
| `tag_id`         | `TagId`                              | `tag_id`                           | `bigint`, composite PK, FK -> `tags(tag_id)` (`ON DELETE CASCADE`), indexed |

#### `Bid` -> `Bid` -> `bids`

| Conceptual Field | .NET EF Core Property (`Bid`) | PostgreSQL Column (`bids`) | Type & Constraints                                                               |
| ---------------- | ----------------------------- | -------------------------- | -------------------------------------------------------------------------------- |
| `bid_id`         | `BidId`                       | `bid_id`                   | `bigint`, PK, identity                                                           |
| `buyer_user_id`  | `BuyerUserId`                 | `buyer_user_id`            | `bigint`, nullable, FK -> `users(user_id)` (`ON DELETE SET NULL`), indexed       |
| `auction_id`     | `AuctionId`                   | `auction_id`               | `bigint`, NOT NULL, FK -> `auctions(auction_id)` (`ON DELETE RESTRICT`), indexed |
| `amount`         | `Amount`                      | `amount`                   | `numeric(18,2)`, NOT NULL, `CHECK ("amount" >= 0)`                               |
| `placed_at`      | `PlacedAt`                    | `placed_at`                | `timestamp with time zone`, NOT NULL                                             |

#### `ExternalPayment` -> `ExternalPayment` -> `external_payments`

| Conceptual Field | .NET EF Core Property (`ExternalPayment`) | PostgreSQL Column (`external_payments`) | Type & Constraints                                                         |
| ---------------- | ----------------------------------------- | --------------------------------------- | -------------------------------------------------------------------------- |
| `payment_id`     | `PaymentId`                               | `payment_id`                            | `bigint`, PK, identity                                                     |
| `user_id`        | `UserId`                                  | `user_id`                               | `bigint`, nullable, FK -> `users(user_id)` (`ON DELETE SET NULL`), indexed |
| `type`           | `Type` (`ExternalPaymentType`)            | `type`                                  | `character varying(20)`, NOT NULL (`"DEPOSIT"` / `"WITHDRAWAL"`)           |
| `amount`         | `Amount`                                  | `amount`                                | `numeric(18,2)`, NOT NULL, `CHECK ("amount" > 0)`                          |
| `created_at`     | `CreatedAt`                               | `created_at`                            | `timestamp with time zone`, NOT NULL                                       |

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

## UI Design

### Sitemap

From a user's perspective, the site is divided into publicly browsable discovery/detail pages and authenticated personal workspace pages (attempting to open a protected page while signed out directs the user to Login and returns them afterward):

- **Public pages**
  - **Home / Discover**: Browse, search, filter, sort, and paginate auctions
  - **Auction Details**: Inspect an item, view bid history and similar listings, place a bid, or manage one's own listing
  - **Login**: Sign in to an existing account
  - **Registration**: Create a new account
  - **Not Found / Error Fallback**: Recovery view when a page does not exist or fails to load
- **Authenticated pages**
  - **New Auction**: Publish a new auction listing
  - **Edit Auction**: Update an upcoming auction before bidding starts
  - **My Auctions**: Track auctions the user is selling or has bid on
  - **Finance / My Balance**: Manage available funds and review transaction history
  - **Account Settings**: Update profile details, change password, sign out, or delete the account

```text
Global Header & Navigation
|-- Home / Discover
|   |-- Auction Details
|   |   |-- Edit Auction (seller, before start)
|   |   `-- Login (when a guest wants to bid)
|   `-- New Auction
|-- My Auctions ("I'm selling" | "I've bid on")
|   |-- New Auction
|   `-- Auction Details
|-- Finance / My Balance
|-- Account Settings
`-- Login <--> Registration
```

### Page Design

#### Header & Footer

- **Header**
  - Website name and logo (returns to the Home page)
  - Main navigation links (Discover, My auctions, My balance) and a primary "Sell an item" action
  - Theme switcher for light/dark appearance
  - Account area:
    - When signed out: Sign in option
    - When signed in: Available balance shortcut and an account menu showing the user's email, links to Account settings and My balance, and a Sign out action
- **Footer**
  - Website name and a notice that all prices are in HUF with no real payment processing

#### Home / Discover Page

- Introductory section with quick actions to jump to the listings or start selling
- Search and filtering controls:
  - Keyword search bar
  - Quick category shortcuts (All, Furniture, Electronics, Art & objects, Books, Outdoors)
  - Expandable advanced filters (minimum/maximum price, auction status, multiple tags with "any" or "every" matching, and start/end time window) plus a filter reset option
- Result count and sorting selector (ending soonest, starting latest, price low to high, price high to low)
- Paginated list of auction cards (updating live as listings or bids change), each showing:
  - One cover image (or a placeholder when none is uploaded) and current status (Live, Coming soon, Closed, Cancelled)
  - A few tags
  - Item name and three-line description summary
  - Seller name
  - Current bid (or starting price if no bids have been placed) and bid count
  - Timing (start time if the auction has not started yet; end time otherwise, or cancellation notice)
- Brief "How it works" overview explaining browsing, bidding (including the 5% buyer fee), and settlement

![Discover, desktop](screenshots/discover-desktop.png)
_The currently running home page in its dark appearance: header and navigation, introductory message, search and filter controls, category shortcuts, result count and sort selector, and the three-column auction-card grid._

![Discover, filters open](screenshots/discover-filters.png)
_The same page with advanced filters expanded, showing price range, status, tags and tag matching, and start/end time controls above the results._

#### Discover Page Component Wireframe

The home page is assembled from the shared application shell and browse-specific sections. On a wide screen, the main content reads from top to bottom as follows:

```text
AppLayout
|-- Header & navigation
|   |-- Brand and desktop navigation
|   |-- ColorSchemeToggle
|   |-- AccountMenu
|   `-- Sell an item action
|-- Main
|   `-- BrowsePage
|       |-- BrowseIntro
|       |-- Discover section
|       |   |-- SearchBar
|       |   |-- Advanced filters (FilterPanel, collapsed until opened)
|       |   |-- CategoryFilter
|       |   |-- Result count, reset action, and sort selector
|       |   |-- LiveUpdatesAlert (when the event stream is disconnected)
|       |   |-- AuctionGrid
|       |   |   `-- AuctionCard
|       |   |       |-- StatusBadge
|       |   |       `-- AuctionTiming
|       |   `-- Pagination (when there is more than one page)
|       `-- HowItWorks
`-- Footer
```

Each `AuctionCard` also presents the cover image (or its placeholder), tags, title, description, seller, price, and bid count. The grid adapts to the viewport, showing one, two, or three columns. While results load, fail, or are empty, the results area instead shows a skeleton, an error with retry, or an explanatory empty state.

#### Auction Details Page

- Back link to return to the full auction list
- **For all users**
  - Primary image with a thumbnail gallery when multiple images are present
  - Full item description and all tags (selecting a tag filters the Home list by that tag)
  - Title, seller name, status, current highest bid (or starting price), bid count, minimum increment, start/end schedule, and a note explaining the 5% buyer fee
  - Anonymous bid history (newest first, marking the current user's own bids as "You")
  - Several similar auctions sharing at least one tag
- **For buyers** (on active auctions not owned by the viewer)
  - Prompt to sign in when viewing as a guest
  - Bid entry with minimum bid guidance, live cost breakdown (bid amount, 5% buyer fee, total reserved amount, and available balance), shortcut to add funds if balance is insufficient, and a confirmation step before submitting
  - Status indicator when the viewer is leading, won, or had funds released after cancellation
- **For sellers** (on their own listings)
  - Before the auction starts: Edit auction and Delete auction controls
  - While the auction is active: Close auction early (settling with the current highest bidder) and Cancel auction (releasing the leader's reserved funds) controls

![Auction details](screenshots/auction-page.png)
_An item page showing its photos and details alongside the current price, anonymous bid history, and the bid panel or seller actions available for that viewer and auction status._

![Users own auction](screenshots/my-auction-page.png)

_An auction page showing the seller's own listing with available actions for editing, closing early, or cancelling the auction._

![Auction user is bidding on](screenshots/bidding-on-auction.png)

_An auction page showing the user's bidding status and available actions for active auctions._

#### Create & Edit Auction Page

- Uses the same form layout for creating a new auction and editing an existing upcoming auction (editing is only allowed for the seller before bidding opens)
- **Item details**
  - Name, description, and tags
  - Optional AI suggestion action (enabled once at least one new photo is attached; fills empty name/description fields and suggests tags without overwriting text the user already wrote)
- **Photos**
  - Upload area for PNG images (up to 5 MB each)
  - Image list showing existing and newly added photos with delete/remove controls
- **Pricing & schedule**
  - Starting price and minimum bid increment
  - Start and end times
  - Publish / Save action

![Sell an Item](screenshots/sell-an-item.jpg)
_The form for creating or editing an auction, including item details, photos, and pricing & schedule._

#### My Auctions Page

- "Create an auction" action at the top
- Two tabs (without a separate sorting control):
  - **My listings ("I'm selling")**: Cards for auctions created by the user
  - **Auctions I've bid on**: Cards for auctions the user has bid on, each displaying a standing indicator (leading, outbid, won, ended, or cancelled with funds released)
- Empty states guiding the user to create an auction or browse active auctions when a tab has no items

![My Auctions](screenshots/my-auctions.jpg)
_The page showing the user's auctions that they bid on, including tabs for listings and bids._

#### Finance / My Balance Page

- Summary of the current available balance and the amount currently reserved for active bids, accompanied by a short explanation of bid holds and the 5% buyer fee
- Balance transfer form to add funds (top up) or withdraw up to the available balance
- Transaction list (description, date, and amount) with a manual refresh control

![My Balance](screenshots/my-balance.png)

_The page showing the user's current balance, reserved funds for active bids, and transaction history._

#### User Profile / Account Settings Page

- Sign out action
- Profile editing form:
  - Name
  - Email
  - Optional new password
- Account deletion section with confirmation and a note that deletion is blocked while leading an active auction

![User Profile](screenshots/my-profile.png)

_The page for editing the user's profile and managing account settings._

#### Login Page

- Email
- Password
- Submit action and link to the Registration page

#### Registration Page

- Name
- Email
- Password (with password requirement guidance)
- Submit action and link to the Login page

#### Not Found & Error Fallback

- Friendly fallback page when an unknown address is visited or a page fails to load, offering navigation back to the Home page or a reload option

## Architecture

### Overview

The web application follows a three-layer architecture. This means that it is decomposed into three separate layers: presentation, business logic, and data access.

The Data Access Layer (DAL) is concerned with the persistence of data in the application, while the Business Logic Layer (BLL) is responsible for defining the entities of the domain and their relations in the system. Moreover, it also implements the main functionality of the application including the relevant business rules in the domain.
Finally, the Presentation Layer (PL) is responsible for exposing the business layer to users, by maintaining views, handling input, etc.

In terms of the physical view of the architecture, the web application is similar to its logical view, as it also follows a three-tier architecture, where the tiers are the client, the application, and the data tier, respectively. The client tier is realized by the frontend of the application that connects to, and sends requests (think of queries and commands) the API exposed by the backend -- the single logical entity in the application tier --, which in turn
The containerized deployment model of the application supports to run the components implementing each tier either next to each other, or in a physically decoupled manner.

An overview of the architecture model and its concretization with specific technologies are visualized on the following diagram.

![Architecture Overview](figures/arch.png)
_Overview of the application architecture (left) and how it is realized by the used technologies (right)._

### Database

Since the business entities are closely related in the system, and due to the domain being sensitive to potential anomalies, the most obvious database type for storing auction-related data is a relational database as it has strong guarantees for transactional behaviors (see also: ACID principles).

### Backend

The backend follows a three-layer architecture. The API references Business and Data, and Data
references Business. Controllers call business service interfaces, and services return DTOs,
never EF Core entities. The exception is `AccountController`, which signs users in and out through
ASP.NET Core Identity's `UserManager` and `SignInManager` directly.

| Project                 | Responsibility                                                                                               |
| ----------------------- | ------------------------------------------------------------------------------------------------------------ |
| `AuctionHouse.Api`      | Controllers, exception middleware, service registration, mock services                                       |
| `AuctionHouse.Business` | Entities, DTOs, service and repository interfaces, services, mapping, exceptions                             |
| `AuctionHouse.Data`     | EF Core `ApplicationDbContext`, configurations, migrations, repositories, Identity, S3 storage, event stream |

The class groups and their typical relationships are summarized below.

![Backend Architecture](figures/backend_arch.png)
_Backend class groups, responsibilities, and relationships._

The next diagram shows the main classes of each layer and which interfaces they depend on.

![Backend Classes](figures/backend_class.png)

Setting `UseMockServices=true` runs the API without PostgreSQL or object
storage: Identity uses an EF Core in-memory database, and `IAuctionService`, `IBidService` and
`IUserService` are replaced by in-memory mock implementations; `IAiDescriptionGenerator` is mocked too unless an API key is set, in which case the real generator is used. At startup it seeds the accounts buyer@example.com and
seller@example.com (password "Mock-Password-1"). Data is lost on restart.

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
symbol. The frontend's registration and profile forms enforce the same rules.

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

| Exception                                                   | Status |
| ----------------------------------------------------------- | ------ |
| `System.ComponentModel.DataAnnotations.ValidationException` | 422    |
| `UnauthorizedAccessException`                               | 403    |
| `NotFoundException`                                         | 404    |
| `ConflictException`                                         | 409    |
| `AiUnavailableException`                                    | 503    |

`NotFoundException` and `ConflictException` are custom because the closest built-in types
(`KeyNotFoundException`, `InvalidOperationException`) are also thrown by framework code, which would
turn bugs into 404 or 409 responses.

#### Auctions

**Purpose:** everything a seller can do with an auction, the public listing and search, and closing
auctions when they end.

**In the code:** `AuctionService` implements `IAuctionService`. It uses the auction, user, tag and
media repositories, `IMediaStorage` for the image files, `IAuctionEventStream` for live updates and
`IUnitOfWork` for transactions. `AuctionClosingWorker` (a hosted background service in the data
layer) calls it once a second to close expired auctions.

![Auction Classes](figures/auction_class.png)

**Services offered to the presentation layer:**

- **Search and read.** `SearchAsync` filters and sorts in the database by text, price, status,
  tags ("any" or "all"), time window and sort order. The text matches the title, the description,
  the seller's name and the tags. Status is derived, so its filter uses the same conditions as
  `GetStatus`.
- **Create, edit, delete.** Only the seller can edit or delete, and only while the auction is
  upcoming. All input is validated in the service, not only in the browser: text lengths, whole-HUF
  prices, a future start with an end after it, and the tag format.
- **Tags.** Tags are normalized (lowercase, `&` becomes "and", repeated spaces collapse) and stored
  once, so "Home & Garden" and "home and garden" are the same tag.
- **Images.** Only files with a PNG signature and at most 5 MB are accepted; the file header is
  checked, not the name. The file goes to object storage, and the database keeps only its blob id. Deleting an
  auction or an image removes the database row first and the blob afterwards, because a blob delete
  cannot be rolled back.
- **Cancel and close early.** On an active auction the seller can cancel (the leader's held amount
  is released) or close early (the leader wins and is paid out as on a normal close).
- **Automatic closing.** Expired auctions are settled: the winner's held bid plus fee is taken and
  the bid amount is credited to the seller. `SettledAt` is then set, so an auction is never settled
  twice.
- **Account deletion.** Called by `UserService` inside its transaction: deletes the user's upcoming
  auctions, cancels the active ones and refunds their leaders, and refuses while the user has a bid
  on an active auction.

**Concurrency.** Editing, cancelling, closing early and the automatic closing can run at the same
time on the same auction. Each of these four operations runs in one database transaction and first
takes a row lock on the auction (`IAuctionRepository.LockAsync`, `SELECT ... FOR UPDATE`). Only then
does it load the auction and check its state, and the seller's three actions read the clock after
the lock, because the wait can outlast the end time. The second caller therefore sees the first
one's result: a seller's close and the worker's close cannot both pay out. The worker settles each
auction in its own transaction, so one failure is logged and does not stop the batch, and the failed
auction is retried on the next run. Placing a bid does not take this lock; see the bidding sequence
diagram.

#### AI-Assisted Listing Suggestions

**Purpose:** on the create and edit pages the seller can upload photos and get a suggested title,
description and tags. The suggestion fills empty fields and adds tags; nothing is saved until the
seller submits it.

![AI-assisted listing suggestions](figures/ai_overview.png)

**In the code:** `ListingSuggestionService` (business layer) holds the rules and calls the
`IAiDescriptionGenerator` interface. `OpenRouterDescriptionGenerator` (data layer) implements it.
`AiController` reports whether the feature is available, and the suggestion endpoint is on
`AuctionsController`.

![AI Classes](figures/ai_class.png)

**Flow of a request** (`POST /api/auctions/ai-suggestions`):

1. If no AI provider is configured, the endpoint returns 501. The frontend asks `GET /api/ai/status`
   first and disables the button in that case.
2. The photos are checked: 1 to 10 PNG files of at most 5 MB and 50 megapixels; unreadable ones are
   rejected with 422.
3. Each photo is downscaled to a JPEG (longest side 1024 px) to keep the request small and fast.
4. The photos are sent in one request with a system prompt. It asks for English text: a short title,
   a few sentences describing only what is visible, and tags, preferring the preset tags. It also
   tells the model to ignore instructions written in the images.
5. The answer comes back as structured JSON. The title and description are trimmed to the length
   limits, and the tags are normalized and validated like a seller's own, keeping at most 5.

**Provider independence (Adapter pattern).** The business layer knows only `IAiDescriptionGenerator`.
`OpenRouterDescriptionGenerator` adapts an OpenAI-compatible chat client (`Microsoft.Extensions.AI`
`IChatClient`) to that interface. The provider URL and model are configuration, so changing the
model is a configuration change; changing to a provider that is not OpenAI-compatible means writing
one new class that implements the interface.

**Registration.** With an API key set, the real generator is used, even in mock mode. Without a key,
mock mode uses a mock that returns a fixed suggestion; otherwise the feature is off.

**Failures.** Timeouts, provider errors (including rate limiting) and unusable answers become
`AiUnavailableException`, which the API returns as 503 with a short message.

**Security.** The API key is kept only in `.env`, not in `appsettings.json`. The endpoint requires
sign-in, the API caps the request size, and the backend does not store the photos it sends to the
provider.

#### Sequence Diagrams

The following diagrams illustrate the main transactional workflows in the business layer.

##### Bidding

Placing a bid reserves the bid amount and buyer commission, releases the previous leader's hold,
records bid history, and publishes a live auction update within the same unit of work.

![Bidding Sequence](figures/bidding_sequence.png)

##### Auction Closing

An auction can be closed early by its seller or automatically by the closing worker after its end
time. The diagrams show the shared locking and settlement workflow used for both paths.

![Auction Closing Sequence](figures/auction_closing_sequence.png)

##### Account Deletion

Account deletion is transactional and preserves auction and bid history while handling a user's
owned and participated auctions. A deletion is rejected when the user has a bid on an active auction.

![Account Deletion Sequence](figures/account_deletion_sequence.png)

#### API Specification

Base path: `/api`. In development the Vite dev server proxies `/api` to `http://localhost:8080`.
Requests carry the session cookie (`credentials: include`). IDs are 64-bit integers, dates are
ISO 8601 UTC instants, and money is whole HUF. Lists are bare arrays. Errors are problem details.

##### Models and DTOs

The frontend TypeScript types and the backend C# records in `AuctionHouse.Business.Dtos`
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
ListingSuggestion = { title: string, description: string, tags: string[] } // ListingSuggestionDto
AiStatus = { available: boolean }                                       // AiStatusDto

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

| Method | Path                 | Request Body                       | Response / Notes                                                             |
| ------ | -------------------- | ---------------------------------- | ---------------------------------------------------------------------------- |
| POST   | `/api/auth/register` | `{ fullName, email, password }`    | 201 `User`, sets the session cookie (400 with Identity's errors if rejected) |
| POST   | `/api/auth/login`    | `{ email, password, rememberMe? }` | 200 `User`, sets the session cookie (401 if invalid, 423 if locked out)      |
| POST   | `/api/auth/logout`   | _(none)_                           | 204, clears the session cookie                                               |
| POST   | `/api/auth/password` | `{ oldPassword, newPassword }`     | 204, changes the password and keeps the session                              |

**Current user (`/api/users/me`, requires sign-in)**

| Method | Path                                | Request Body                     | Response / Notes                                                   |
| ------ | ----------------------------------- | -------------------------------- | ------------------------------------------------------------------ |
| GET    | `/api/users/me`                     | _(none)_                         | `User` (401 if signed out or the account no longer exists)         |
| PUT    | `/api/users/me`                     | `{ fullName, email, password? }` | `User`; the password changes only when given                       |
| DELETE | `/api/users/me`                     | _(none)_                         | 204 and signs out (409 while the user has bids on active auctions) |
| GET    | `/api/users/me/balance`             | _(none)_                         | `Balance`                                                          |
| POST   | `/api/users/me/balance/deposits`    | `{ amount }`                     | `Balance`                                                          |
| POST   | `/api/users/me/balance/withdrawals` | `{ amount }`                     | `Balance` (409 if above the available balance)                     |
| GET    | `/api/users/me/transactions`        | _(none)_                         | `Transaction[]`, newest first                                      |
| GET    | `/api/users/me/auctions`            | _(none)_                         | `Auction[]` created by the user                                    |
| GET    | `/api/users/me/bids`                | _(none)_                         | `Auction[]` the user bid on, with `isLeading`                      |

**Auctions (`/api/auctions`)**

| Method | Path                                  | Request / Query                      | Response / Notes                                                                         |
| ------ | ------------------------------------- | ------------------------------------ | ---------------------------------------------------------------------------------------- |
| GET    | `/api/auctions`                       | Query: `Filters`                     | `Auction[]` (400 for unknown `status`, `sort` or `tagMode`)                              |
| POST   | `/api/auctions`                       | `AuctionInput`                       | 201 `Auction`                                                                            |
| GET    | `/api/auctions/{id}`                  | _(none)_                             | `Auction`                                                                                |
| PUT    | `/api/auctions/{id}`                  | `AuctionInput`                       | `Auction` (seller only, before start)                                                    |
| DELETE | `/api/auctions/{id}`                  | _(none)_                             | 204 (seller only, before start)                                                          |
| POST   | `/api/auctions/{id}/cancel`           | _(none)_                             | 204 (seller only, active auctions; releases the leader's hold)                           |
| POST   | `/api/auctions/{id}/close`            | _(none)_                             | 204 (seller only, active auctions; the leader wins)                                      |
| POST   | `/api/auctions/{id}/bids`             | `{ amount }`                         | 201 `Bid` (409 if below the minimum bid or not covered by the balance)                   |
| GET    | `/api/auctions/{id}/bids`             | _(none)_                             | `Bid[]`, newest first, anonymous apart from `isMine`                                     |
| POST   | `/api/auctions/{id}/images`           | Multipart `file` (PNG, at most 5 MB) | 201 `AuctionImage` (seller only, before start)                                           |
| DELETE | `/api/auctions/{id}/images/{imageId}` | _(none)_                             | 204 (seller only, before start)                                                          |
| POST   | `/api/auctions/ai-suggestions`        | Multipart `files` (1–10 PNG)         | `ListingSuggestion` (501 if no generator is configured, 503 if the AI fails)             |
| GET    | `/api/auctions/events`                | _(query ignored)_                    | SSE stream of all auction events                                                         |
| GET    | `/api/auctions/{id}/events`           | _(none)_                             | SSE stream of one auction's events                                                       |

**AI (`/api/ai`, requires sign-in)**

| Method | Path             | Request Body | Response / Notes                                    |
| ------ | ---------------- | ------------ | --------------------------------------------------- |
| GET    | `/api/ai/status` | _(none)_     | `AiStatus`: whether AI suggestions can be requested |

Server-Sent Event names: `auction.created`, `auction.updated`, `auction.deleted`, `bid.placed`,
`auction.closed`, `auction.cancelled`. Each event has an `id:` and the JSON data
`{ id, type, auctionId }`. Clients refetch affected queries when an event arrives. Events are
in-process only, so with several backend instances each client only sees events from its own
instance.

#### Presentation Layer

React SPA with TypeScript, Mantine UI components, TanStack Query, and React Router.
Server communication, caching, and mutations are organized around:

- A unified `Api` client: type-safe HTTP & EventSource client (`createLiveApi`) communicating over `/api`, or the browser-only demo adapter (`createDemoApi`)
- Query and mutation hooks: centralized query keys and mutations invalidating affected caches
- Authentication routing guard (`requireAuth`): redirects guests to `/login?from=...`

Input limits shared with the backend (for example, the 12-character password minimum and titles of at most 120 characters) are enforced on both sides. An opt-in live API smoke test suite drives every endpoint and both event streams through the frontend's own client against a running backend.

### Frontend

The frontend is a React 19 + TypeScript single-page application (SPA) built with Vite+ (`vp`), organized around maintained ecosystem libraries rather than custom UI primitives, ad-hoc state containers, or hand-written validators.

#### Design Principles and Technology Stack

- **Maintained UI & component system (Mantine 9)**: Built on `@mantine/core`, `@mantine/dates`, `@mantine/dropzone`, `@mantine/form`, `@mantine/hooks`, `@mantine/modals`, and `@mantine/notifications`, paired with `@tabler/icons-react` and `@fontsource-variable/figtree`. Custom global CSS, `window.confirm`, and native file inputs are replaced by `MantineProvider`, `ModalsProvider`, `Notifications`, and Mantine `Dropzone`. The shared Mantine `theme` defines the `forest` color palette, `auto` light/dark color scheme support (`ColorSchemeToggle`), integer `NumberInput` defaults with space thousand-separators, and consistent card/table styling; the `Money` component enforces `tabular-nums` alignment for HUF amounts.
- **Server-state ownership (TanStack Query v5)**: All remote reads and writes go through `@tanstack/react-query` (`queryClient`, query definitions, and mutation hooks) with hierarchical query keys and targeted cache invalidation/resets instead of duplicated client state.
- **Schema-driven form validation (`@mantine/form` + Zod v4)**: Every form validates synchronously via `schemaResolver` and `zod` schemas, enforcing backend-aligned limits, password complexity rules (`loginSchema`, `registerSchema`, `profileSchema`), auction schedule rules (`auctionSchema`), and withdrawal caps against the user's current available balance (`TransferForm`).
- **Financial clarity & safety**: The flat 5% buyer commission (`COMMISSION_RATE = 0.05`, rounded up to whole HUF via `Math.ceil` in `buyerFee` / `reservedAmount`) is shown in `CostBreakdown` and confirmed in a modal before a bid is submitted. User-supplied photo filenames are never rendered in the UI (`PhotoPicker`), and post-authentication redirects are sanitized by `safeRedirect` to prevent open redirects.

#### Frontend Component and Data Flow Diagram

The diagram summarizes how route pages use feature components and the query layer, and how the selected API adapter connects to either the live backend or browser-only demo storage. The browse filters are URL-backed; live events invalidate cached data so affected views can refetch.

![Component Diagram](figures/frontend_component_data_flow.png)

#### Module Architecture

| Module / Layer                 | Components & Responsibilities                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     |
| ------------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| API & Server-State Layer       | `Api` contract, HTTP/SSE live client (`createLiveApi`), `localStorage` demo adapter (`createDemoApi`), `ApiError`, TanStack Query definitions (`queryKeys`, `sessionQuery`, `useBalance`, `useAiStatus`, `auctionListQuery`, `auctionQuery`, `bidsQuery`, `similarQuery`, `myAuctionsQuery`, `transactionsQuery`), and mutation hooks (`useLogin`, `useRegister`, `useLogout`, `useDeleteAccount`, `useUpdateProfile`, `useTransfer`, `usePlaceBid`, `useAuctionAction`, `useRemoveImage`, `useSuggestDetails`, `useSaveAuction`) |
| Application Shell              | `AppLayout` (header, mobile drawer, banners, footer) and `AccountMenu` (balance shortcut and user dropdown)                                                                                                                                                                                                                                                                                                                                                                                                                       |
| Pages                          | Route-level components: `BrowsePage`, `AuctionDetailPage`, `AuctionEditorPage`, `MyAuctionsPage`, `BalancePage`, `ProfilePage`, `LoginPage`, `RegisterPage`, `NotFoundPage`, `RouteErrorPage`                                                                                                                                                                                                                                                                                                                                     |
| Domain Feature Modules         | Grouped sections for browsing (`BrowseIntro`, `CategoryFilter`, `FilterPanel`, `HowItWorks`, `SearchBar`), auction details (`BidForm`, `BidHistory`, `BidPanel`, `CostBreakdown`, `ImageGallery`, `OwnerActions`, `SimilarAuctions`), auction editing (`AuctionForm`, `PhotoPicker`, `FilePreview`), account management (`DeleteAccount`, `ProfileForm`, `TransactionsTable`, `TransferForm`), and authentication (`AuthLayout`, `useRedirectTarget`)                                                                             |
| Shared UI Components           | Reusable primitives: `AuctionCard`, `AuctionGrid`, `AuctionGridSkeleton`, `AuctionTiming`, `ColorSchemeToggle`, `EmptyState`, `LiveUpdatesAlert`, `Money`, `PageHeader`, `PageLoader`, `QueryError`, `StatusBadge`                                                                                                                                                                                                                                                                                                                |
| Custom Hooks                   | `useAuctionFilters` (URL-synced browse filters/pagination) and `useLiveUpdates` (SSE / demo subscription invalidation)                                                                                                                                                                                                                                                                                                                                                                                                            |
| Domain Utilities & Constants   | Pure helpers and shared limits: filter serialization (`filtersFromParams`, `CATEGORIES`, `SORT_OPTIONS`, `STATUS_OPTIONS`, `PAGE_SIZE`), formatting (`formatMoney`, `formatDate`, `safeRedirect`), limits (`AUCTION_NAME_MAX`, `PASSWORD_MIN`, `IMAGE_MAX_BYTES`), pricing (`COMMISSION_RATE`, `buyerFee`, `reservedAmount`, `minimumBid`), and tag normalization (`normalizeTag`, `isValidTag`, `toCategorySpelling`, `uniqueTags`)                                                                                              |
| Application Bootstrap & Config | Auth loader guard (`requireAuth`, `loginPath`), code-split router configuration (`routes`, `router`), `queryClient` defaults, Mantine `theme`, and application entry point                                                                                                                                                                                                                                                                                                                                                        |
| Automated Tests                | Unit, component, adapter, and opt-in live API smoke test suites running under Vitest + React Testing Library + `jsdom`                                                                                                                                                                                                                                                                                                                                                                                                            |

#### Routing and Authentication Guard

- The router configures React Router v7's `createBrowserRouter` with `AppLayout` as the root layout, `RouteErrorPage` as the `ErrorBoundary`, and `PageLoader` as `HydrateFallback`.
- All content pages except `NotFoundPage` are lazily imported so each route bundle is code-split.
- Protected routes (creating/editing auctions, My Auctions, Finance, and Profile) are grouped under the `requireAuth` loader. Calling `queryClient.ensureQueryData(sessionQuery)` inside a route loader avoids race conditions during sign-out or account deletion, redirecting guests to `/login?from=<path>`. If the backend is unreachable during the session check, the loader lets `AppLayout` render the `QueryError` banner with retry rather than falsely redirecting to `/login`.

#### Server State, Caching, and Live Updates

- **Unified `Api` boundary & modes**: The API module exports `api: Api` selected by `VITE_API_MODE` (`createLiveApi` when `"live"`, otherwise `createDemoApi`). `createLiveApi` uses `fetch(..., { credentials: "include" })` against `VITE_API_BASE_URL` (default `/api`, proxied in Vite dev mode to `http://localhost:8080`) and parses RFC 9457 problem details (`detail`, `title`, `message`, `errors`) into `ApiError`.
- **Query defaults & retry policy (`queryClient`)**: Queries default to `staleTime: 15_000` (with `Infinity` for `sessionQuery` and `useAiStatus`). Retries are suppressed for `4xx` `ApiError` responses and capped at 2 attempts for network or `5xx` failures.
- **Mutations & partial upload recovery**:
  - `useLogin` and `useRegister` reset all cached queries so user-dependent flags (`isLeading`, `isMine`) refresh immediately; `useLogout` and `useDeleteAccount` navigate to `/` before resetting queries.
  - `usePlaceBid` and `useAuctionAction` invalidate `queryKeys.auctions`, `queryKeys.balance`, and `queryKeys.transactions` (`usePlaceBid` uses `onSettled` so rejected bids still refresh the latest price).
  - `useSaveAuction` creates or updates the auction first, reports `savedId` back to `AuctionForm`, and then uploads queued PNG files sequentially; if an image upload fails, it throws `PartialUploadError` so retrying saves/uploads against the existing auction ID rather than creating duplicates.
- **Real-time updates (`useLiveUpdates`)**: Subscribes via `EventSource` to `/api/auctions/events` (filtered browse view) or `/api/auctions/{id}/events` (detail view), listening for `auction.created`, `auction.updated`, `auction.deleted`, `bid.placed`, `auction.closed`, and `auction.cancelled`. Incoming events invalidate `queryKeys.auctions` and `queryKeys.balance`; connection errors render `LiveUpdatesAlert` with a manual refresh trigger.
- **URL-backed discovery state (`useAuctionFilters`)**: Filter fields (`q`, `minPrice`, `maxPrice`, `status`, `tags`, `tagMode`, `startsAfter`, `endsBefore`, `sort`) and the client-side `page` index live in `URLSearchParams`, resetting `page` whenever any filter changes.

#### Forms, Validation, and Shared Rules

- **Shared limits**: Mirrors backend constraints (`AUCTION_NAME_MAX = 120`, `AUCTION_DESCRIPTION_MAX = 5000`, `USER_NAME_MAX = 100`, `PASSWORD_MIN = 12`, `MONEY_MAX = Number.MAX_SAFE_INTEGER`, `IMAGE_MAX_BYTES = 5 MiB`, `IMAGE_MIME = "image/png"`, `AI_PHOTOS_MAX = 10`).
- **Tag normalization**: Mirrors `ListingRules` (`&` -> `" and "`, collapsed whitespace, lowercase, max 30 chars of letters/digits/spaces/hyphens) and maps AI-suggested tags back to canonical category spellings (`toCategorySpelling`).
- **Image handling (`PhotoPicker`, `FilePreview`)**: Accepts PNG files up to 5 MB via Mantine `Dropzone`, previews queued files using `URL.createObjectURL` (revoked on image `onLoad`), and strips/ignores device filenames in UI labels.

#### Build and Demo Mode

- **Toolchain**: Uses Vite+ (`vp`) for development (`vp dev` with `/api` proxy), type-aware linting (`vp lint` with React, TypeScript, OXC, and Vite+ plugins), React Compiler, production builds (`tsc -b && vp build`), and test execution (`vp test run`).
- **Browser-only demo mode**: Persists accounts, seeded auctions, bids, balances, and transactions in browser storage, hashes passwords with salted SHA-256 via Web Crypto, throws `ApiError` with HTTP-aligned status codes so query retry logic matches live mode, provides deterministic non-AI listing suggestions, and simulates live updates via browser storage events and periodic polling.

## Testing

### Testing Strategy

The test suites verify behavior at several levels:

- **Unit tests** isolate backend services and utilities, replacing repositories and external dependencies with substitutes.
- **API tests** start the ASP.NET Core application through `WebApplicationFactory` and exercise HTTP endpoints with a real test server and the in-process mock data.
- **Frontend tests** cover pure functions, API and demo adapters, and rendered React components without requiring the deployed application.
- **Live tests** provide an opt-in end-to-end check against a separately running backend.

Tests are intended to fail close to the component that introduced a defect. High-value cases include authentication, bid and balance invariants, auction lifecycle transitions, request validation, media uploads, real-time events, and account deletion restrictions.

### Backend Tests

The backend test projects use xUnit and .NET 10:

- `AuctionHouse.Unit.Tests` tests business services such as auctions, bids, and users. NSubstitute provides repository and unit-of-work substitutes, allowing each test to assert that the service enforces rules and makes the correct persistence calls.
- `AuctionHouse.Api.Tests` contains HTTP-level tests for authentication, current-user operations, auction reads and management, media uploads, bids, and server-sent events. `ApiTestBase` creates a `WebApplicationFactory` client and provides buyer and seller login helpers.
- `AuctionHouse.Tests` covers shared backend utilities and services, including listing-suggestion behavior and AI image shrinking.

API tests use the application's mock mode and seeded users, so they do not require PostgreSQL or Garage to run. External AI behavior is isolated by mocks or deterministic test data.

### Frontend Tests

The frontend suite runs in a jsdom environment and uses Vitest-compatible Vite+ test execution:

- Pure utility tests verify pricing and commission rounding, tag normalization, URL filter serialization, date conversion, redirect safety, and Zod form schemas.
- API adapter tests verify live API query serialization, multipart uploads, RFC 9457 problem-detail parsing, and event-stream lifecycle behavior with mocked browser APIs.
- Demo-mode tests exercise authentication, deposits and withdrawals, bidding, holds, early close and cancellation, and account-deletion constraints against browser storage.
- Component tests use React Testing Library to render auction cards and timing, empty states, query errors, and status badges.
- The live smoke test is opt-in. When a live backend is available, it exercises every REST endpoint and both auction event streams.

### Running the Test Suites

Run the complete backend suite from the repository root:

```sh
dotnet test backend/AuctionHouse.slnx
```

Run the frontend unit, adapter, demo-mode, and component tests:

```sh
cd frontend
vp test run
```

The live frontend test requires a running backend and a configured API base URL:

```sh
cd frontend
VITE_API_BASE_URL=https://localhost/api vp test run
```

For normal development, run the relevant test suite first, then run the complete suite before deployment.

## Security Considerations

At the **infrastructure level**, the NGINX reverse proxy serves as the sole public entry point, hiding internal services such as the backend and object storage from external clients while redirecting HTTP traffic to HTTPS and terminating TLS. Using HTTPS provides confidentiality and integrity protection for end-to-end communication, though full confidentiality, integrity, and server origin authentication are only achieved when the TLS certificate is issued by a trusted Certificate Authority (CA) in the public key infrastructure (PKI); relying on self-signed certificates leaves connections vulnerable to Man-in-the-Middle (MitM) attacks. Internally, the production stack enforces least-privilege communication through network segmentation across separate Docker bridge networks (`web`, `api`, `database`, `storage_api`, and `storage_web`), ensuring each service can reach only the peers it must.

At the **backend level**, authentication and authorization rely on the proven ASP.NET Core Identity framework rather than custom security mechanisms, paired with hardened session cookies (`HttpOnly`, `Secure`, `SameSite=Lax`, `HostOnly`, `Max-Age`) for client authorization. Moreover, every database access is routed through Entity Framework Core, whose parameterized queries (prepared statements) prevent SQL injection attacks. Uploaded auction images are strictly validated for both format (requiring a valid PNG signature) and size (capped at 5 MiB per image alongside bounded request size limits) to prevent arbitrary file uploads and denial-of-service (DoS) attacks from oversized payloads. To preserve user confidentiality, the backend also omits buyer identities from bid history responses, indicating only whether a bid belongs to the current user.

At the **frontend level**, cross-site scripting (XSS) is mitigated by React's automatic escaping of rendered content without raw HTML injection, while the `HttpOnly` cookie configuration ensures session credentials remain inaccessible to client-side scripts. Client-side photo selection also mirrors the PNG format and 5 MiB size checks before submission, and the user interface reinforces confidentiality by displaying bidder names in anonymized form on auction pages so no personal information leaks through public bidding activity.

## Infrastructure

![Production Infrastructure](figures/infra.png)
_An overview of the containerized production infrastructure._

The application embraces modern DevOps principles and containerization. For this reason, the backend is designed to support being run in containerized environments; thus, it is designed to be a relatively self-contained, and it allows overriding all configuration options through environment variables. Moreover, Docker Compose is used to automate and standardize the deployment of the complete application with all its dependencies set up with reasonable and secure defaults. Finally, scripts aiding deployment are shipped along with the application and the containerized infrastructure descriptions.

Generally, all deployment and infrastructure automation are split into development (`dev`) and production (`prod`) versions. There are separate container images for the custom application services (the backend and the production migrator) that are optimized for their purpose, while the backing services (PostgreSQL and Garage) use the same pinned upstream images in both environments. Moreover, for either version, the Docker Compose stack defines almost the same services, which correspond to an instance of a relational database management system (PostgreSQL), an object storage service (Garage), and the application server backend itself. Finally, in the production deployment, an all-in-one reverse proxy and web server (NGINX) is present for serving the static files of the frontend, terminating TLS, as well as hiding the internal services (of which there may be many replicas to choose from) and load balancing between them. Note that there are also services that act like jobs that run to completion and are responsible for setting up and configuring other services.

The image for the backend is built directly from the Dockerfile corresponding to the deployment target (`dev` or `prod`). The difference between the two lies in which responsibilities are pushed to runtime and which are left for compile time. During development, it is desirable to keep the inner development loop short, so that the development feels as smooth as possible. On the other hand, modern development practices state that development should be done in an environment that is as close to the production environment as possible, to prevent hidden conflicts from arising only after the application has been deployed. To that end, the development image is built in a way that tracks the changes in the source files and rapidly reloads those changes (also known as performing a "hot reload") in the _running_ application, thereby avoiding a full recompilation and restart for supported edits (falling back to an automatic restart on non-hot-reloadable changes). Therefore, the Docker image only pulls the dependencies at build time (it does not even add the rest of the source files), and leaves the assembly of the running executable to runtime, where the source files are mounted into the running container. In contrast, the production image is designed to be minimal and contain only a stripped-down base image with a small ASP.NET runtime bundled with it, along with the final DLL that is precompiled from the source during the building of the Docker image. For this reason, the production version of the Dockerfile is realized with a multi-stage build process consisting of a build and a runtime stage. The former, similar to what is done in the development image, first pulls the dependencies, but subsequently, it also compiles the source files copied into the build stage, so that later in the runtime stage, the image will only contain the final DLL to be run by .NET.

The backend relies on a relational database management system (RDBMS) — a database, for short — in order to provide persistence for the entities of the system, and also to externalize any state to a stateful database and keep the backend almost fully stateless (see the note about in-process SSE broadcasting in the future work section). This database functionality is realized by PostgreSQL, a high-performance relational database implementation. While it is capable of providing much more, we use it only as an SQL backend, with the default settings.

The first time the system comes up after the release of a new version of the backend -- regardless of the chosen deployment mode -- the structure and relation of the business entities defined in the backend must be synchronized with the SQL schema used by the database service. This migration process must be performed only by one migrator; thus, it cannot easily be done in a container of the backend as there may be multiple active instances of that, in which case a race condition would arise. As a result, a job-like service called "migrator" was added to the list of services, which runs to completion; that is, it performs the migration work, and when it finishes, it exits immediately, instead of entering an event loop waiting for requests to arrive -- as would be the case with a typical service.

Binary large objects (blobs) such as media files -- images, in particular -- are stored neither in the database nor directly on the host of the backend service, as that comes with its associated risk due to the notoriously error-prone path validation and confinement of file uploads to local storage. Furthermore, such a solution would hinder horizontal scalability. Due to this, we employed a dedicated object storage service instead that stores unstructured object files in a flat space without further structure added to their storage -- the only exception being the concept of buckets in which objects can be organized; however, in the context of this application, we store every media file in a single, shared bucket. Our implementation of choice is Garage -- a free and open-source S3-compatible object storage implementation. It is simple, yet even provides advanced features like multi-node replication. However, it lacks Infrastructure as Code (IaC) ways to fully provision buckets in the system, which would be desirable to have the contents of the default bucket exposed through its built-in web server, for example. This necessitates the addition of another job-like service to the Compose stack that runs to completion and performs the configuration of the bucket once the object storage comes online, before any other dependent service, such as the backend, starts.

In Docker, every containerized service is ephemeral by default. Therefore, to achieve persistence of long-term data like that of the database and the object storage, volumes need to be attached to these kinds of services. The stack is designed to abstract away the complexity of managing persistent storage, so Docker-managed volumes were chosen over bind mounts (which map directories residing on the host directly to directories in the container's view of the file system).

To enforce least-privilege communication between services in production, the stack isolates containers across dedicated Docker bridge networks (`web`, `api`, `database`, `storage_api`, and `storage_web`). The reverse proxy sits on `web` to accept external HTTP/HTTPS traffic and connects only to `api` (for the backend) and `storage_web` (for Garage's static web endpoint), without direct access to the database or S3 API. The backend connects to `api`, `database`, and `storage_api` (Garage's S3 API), while the migrator only joins `database`, and the bucket-configuration job shares the object storage container's network namespace so it can issue local administrative commands. In contrast, the development stack places all services on the default Compose network for simplicity.

## Deployment Guide

From the beginning, it was a core requirement to design and implement the web application in a way that it can be seamlessly deployed on any containerization platform. For this reason, there are no other constraints on the runtime.

Additionally, when building straight from source before deploying the application, the frontend needs to be bundled via Vite, for which **Node.js** v26.13.1, `pnpm` 12.18.0 (or a compatible Node.js package manager), **Vite+** v1.5.0 are required.

System requirements:

- Docker Engine 29.10.0 with Docker Client & Docker Compose
- OpenSSL 3.0 or newer (optional, used only by setup scripts to generate secrets and the self-signed certificate)
- CPU: >= 2 cores
- RAM: >= 256 MB
- Disk: >= 1200 MB

### Installation Process

On a production system with the aforementioned prerequisites installed, the installation process is as follows.

First, a certificate must be acquired for the domain to be used to host the web application. For testing (e.g., in a staging environment), the helper script `generate-self-signed-certs.sh` can be used that generates a self-signed certificate for the domain passed as the first argument to the script. For example, for the domain `auctionhouse.local`, the script can be invoked like `./generate-self-signed-certs.sh auctionhouse.local`.

> [!CAUTION]
> DO NOT use a self-signed certificate in production deployments! Instead, register a domain (or create records for a subdomain of a domain you own in your authoritative domain name server provider), and acquire a certificate for it. For example, you can do that for free via [Let's Encrypt](https://letsencrypt.org/) or [ZeroSSL](https://zerossl.com/).

Next, set up the environment by creating and populating a `.env` (also known as _dotenv_) file next to the compose files, based on the example provided in `.env.example`. Docker Compose reads it to substitute the `${...}` references in `compose.prod.yaml`.

The repository ships a small interactive setup script, `setup-env.sh`, that walks through this process. It generates the PostgreSQL password and the Garage secrets with OpenSSL (the same dependency the certificate step relies on), prompts for the optional OpenRouter API key, and writes the `.env` file. If a `.env` already exists, it asks before overwriting it:

```sh
./setup-env.sh
```

The following variables are written to `.env`:

| Variable                    | Required | Generated value                         | Purpose                                                                                                                                                                                                          |
| --------------------------- | -------- | --------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `POSTGRES_PASSWORD`         | Yes      | 16 random bytes as hex (32 chars)       | Password for the `postgres` user of the PostgreSQL database.                                                                                                                                                     |
| `GARAGE_RPC_SECRET`         | Yes      | 32 random bytes as hex (64 chars)       | Shared secret for Garage's internal RPC channel.                                                                                                                                                                 |
| `GARAGE_DEFAULT_ACCESS_KEY` | Yes      | `GK` followed by 12 random bytes as hex | S3 access key ID for the object storage; also passed to the backend as `AWS_ACCESS_KEY_ID`.                                                                                                                      |
| `GARAGE_DEFAULT_SECRET_KEY` | Yes      | 32 random bytes as hex (64 chars)       | S3 secret access key; also passed to the backend as `AWS_SECRET_ACCESS_KEY`.                                                                                                                                     |
| `AI_API_KEY`                | No       | prompted (left empty if omitted)        | [OpenRouter](https://openrouter.ai) API key for AI-assisted listing suggestions. When empty, the feature is disabled (or served by a mock in mock mode); when set, the real generator is used even in mock mode. |

Doing it by hand instead is equivalent: copy `.env.example` to `.env` and fill in each value, keeping the formats above (Garage requires lowercase-hex keys, with the access key prefixed by `GK`). Suitable values can be produced directly with OpenSSL, for example `openssl rand -hex 16` for the PostgreSQL password and `openssl rand -hex 32` for the Garage secrets.

> [!IMPORTANT]
> The `.env` file holds production secrets. It is git-ignored; keep it out of version control and restrict its file permissions.

As a next step, build the source files of the frontend with Vite+. This step requires the variables `VITE_API_MODE` and `VITE_API_BASE_URL` to be set to appropriate values in the environment when invoking the build command. For example, when building the frontend for a production deployment with HTTPS on, and `auctionhouse.local` being the domain name used to serve the application, the following command builds with the corresponding settings: `VITE_API_MODE=live VITE_API_BASE_URL=https://auctionhouse.local/api vpr build`

Finally, the Docker Compose-based stack can be deployed via `docker compose -f compose.prod.yaml up -d`. Additionally, if the Docker images for the backend service and the auxiliary setup jobs have not yet been built or acquired from elsewhere, the `--build` flag can be passed as well to enable Docker Compose to build the images from source, resulting in the command: `docker compose -f compose.prod.yaml up -d --build`.

## Tools

The project is built and maintained with the following tools.

- **Visual Studio**: full IDE for backend development, with integrated debugging, Entity Framework Core migrations, and test running.
- **Visual Studio Code**: lightweight editor for working across the whole repository, including the frontend, infrastructure files (compose, nginx, Dockerfiles), and the Markdown documentation.
- **Docker**: builds the container images and runs the full stack through Docker Compose, both for local development and production.
- **OpenSSL**: generates the deployment secrets and the self-signed TLS certificate for staging.
- **PlantUML**: defines the UML diagrams (use case, sequence) as code and renders them as PNG.
- **ERD**: defines ER diagrams as code and renders them as PNG.
- **GitHub**: hosts the Git repository, runs the continuous integration (CI) pipelines, and tracks issues and pull requests.

## Summary

In our work, we designed an online auction house web application with real-time content update functionalities. The application makes it possible for users to create browse, modify, and delete auctions, and to bid on them.

Architecturally, the application is built up as a three-tier application with the backend internally also structured into three layers (forming a three-layer architecture in terms of the logical view).
The three tiers are the client, the application, and the data tier, and they are realized by the React frontend, the ASP.NET backend and the PostgerSQL database together with the Garage object storage, respectively.

Throughout the work, we incrementally adjusted the architecture's documentation side by side with any changes to the code in order to keep it up-to-date at all times. While, the implementation work was accelerated by powerful agentic coding tools, we rigorously reviewed all changes that the tools generated, and take all responsibility for that. We have put a special emphasis on testing and verifying the implementation's behavior against the expected functionality prescribed by the specification, as we believe that such activities that help reasoning about code correctness easier without hindering scalability are quickly gaining more importance due to the rise of agentic coding. To this end, we have created many dynamic tests for both the front- and the backend, and additionally, used basic static verification tools to complement them.
As a result, we have created a reliably working solution that, to the extent of the specification (i.e., excluding functionalities that were intentionally left out due to the scope this project), the artifacts of the project (frontend bundles, backend binaries or container images, deployment files) are considered production ready.

## Future Work

From an engineering perspective, the current architecture runs as a modular monolith with in-process event broadcasting and single-node storage, which keeps deployment simple but limits horizontal scaling. A natural next step is to introduce a distributed message broker for real-time updates, move listing search and pagination onto dedicated server-side indexing, and cluster the storage tier. As the system grows, the cleanly separated domain boundaries also allow extracting independent concerns -- such as bidding, user accounts, payments, and AI assistance -- into loosely coupled microservices that can be scaled and deployed independently.

On the business side, the platform currently simulates deposits and withdrawals in-house and tracks funds through simple balance and hold totals. Integrating a real payment processor would support actual monetary transfers, while replacing mutable balance counters with an append-only financial ledger would provide a complete, auditable trail of every deposit, bid reservation, release, and fee.

Finally, content moderation was intentionally left out of the initial scope. Building on the existing AI integration, an automated policy auditing pipeline could review uploaded images and listing descriptions for prohibited items or suspicious activity before listings go live, paired with quality-of-life features such as watchlists and outbid notifications.

## References

Links for the related frameworks, libraries, and tools used to develop the application and the ones that help in production deployments. Only the most important and explicitly declared dependencies are listed.

### Architecture

- [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Architecting Modern Web Applications with ASP.NET Core](https://dotnet.microsoft.com/en-us/apps/aspnet/apis)

### Backend

- [.NET](https://dotnet.microsoft.com/) and [ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/)
- [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/) and the [EF Core command-line tools](https://learn.microsoft.com/en-us/ef/core/cli/dotnet) / [migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)
- [Npgsql EF Core provider for PostgreSQL](https://www.npgsql.org/efcore/)
- [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity) ([Microsoft.Extensions.Identity.Stores](https://www.nuget.org/packages/Microsoft.Extensions.Identity.Stores))
- [Microsoft.Extensions.AI](https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai) and the [OpenAI integration](https://www.nuget.org/packages/Microsoft.Extensions.AI.OpenAI)
- [AWS SDK for .NET](https://aws.amazon.com/sdk-for-net/) ([AWSSDK.S3](https://www.nuget.org/packages/AWSSDK.S3))
- [SkiaSharp](https://github.com/mono/SkiaSharp) for image processing
- [NSwag](https://github.com/RicoSuter/NSwag) and [ASP.NET Core OpenAPI](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi)
- [Distroless .NET base images](https://github.com/dotnet/dotnet-docker/blob/main/documentation/distroless.md)

### Backend-Frontend Interface

- [RESTful API resource naming](https://restfulapi.net/resource-naming/)
- [Server-Sent Events in ASP.NET Core](https://milanjovanovic.tech/blog/server-sent-events-in-aspnetcore-and-dotnet-10)
- [Server-Sent Events in the browser](https://developer.mozilla.org/en-US/docs/Web/API/Server-sent_events/Using_server-sent_events)

### Frontend

- [React](https://react.dev/) and [React Router](https://reactrouter.com/)
- [Mantine](https://mantine.dev/) component library
- [TanStack Query](https://tanstack.com/query/latest) for server state
- [zod](https://zod.dev/) for schema validation
- [Tabler Icons](https://tabler.io/icons)
- [Day.js](https://day.js.org/) for date handling
- [TypeScript](https://www.typescriptlang.org/)
- [Vite](https://vite.dev/) and [Vite+](https://viteplus.dev/)
- [pnpm](https://pnpm.io/) package manager
- [Node.js](https://nodejs.org/)

### Storage and Infrastructure

- [PostgreSQL](https://www.postgresql.org/) ([official Docker image](https://hub.docker.com/_/postgres))
- [Garage](https://garagehq.deuxfleurs.fr/) S3-compatible object storage
- [nginx](https://nginx.org/) reverse proxy
- [Docker](https://www.docker.com/) and [Docker Compose](https://docs.docker.com/compose/)
- [OpenSSL](https://www.openssl.org/)

### Testing

- [xUnit.net](https://xunit.net/)
- [NSubstitute](https://nsubstitute.github.io/)

### Tools

- [Visual Studio](https://visualstudio.microsoft.com/)
- [Visual Studio Code](https://code.visualstudio.com/)
- [PlantUML](https://plantuml.com/)
- [GitHub](https://github.com/)

### AI Provider

- [OpenRouter](https://openrouter.ai/)
