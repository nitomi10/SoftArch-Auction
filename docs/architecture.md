# Architecture

## Data Model -- Simplified

### Tables

User
- user_id (PK)
- fullname
- email
- password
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
- early_completion
- cancellation

Media
- media_id (PK)
- auction_id (FK)
- blob_id  # from S3/Garage/MinIO

Bid
- bid_id (PK)
- buyer_user_id (FK)
- auction_id (FK)
- amount

ExternalPayment
- payment_id (PK)
- user_id (FK)
- type # DEPOSIT/WITHDRAWAL
- amount

### Scenario1: userA places a bid on auctionX of userB for 1000 HUF (c: commission)

```diff
  auction(auction_id=x, seller_user_id=b)
- user(user_id=a, balance=1500, hold=500)
+ user(user_id=a, balance=500-c, hold=1500+c)
  user(user_id=b, balance=0, hold=1000)
+ bid(bid_id=1,buyer_user_id=a,auction_id=x,amount=1000)
```

### Scenario2: userA deposits 1000 HUF

```diff
- user(user_id=a, balance=1500, hold=500)
+ user(user_id=a, balance=2500, hold=500)
+ external_payment(payment_id=1, user_id=a, type=DEPOSIT, amount=1000)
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

<!-- Queries -->
<!-- DAO? -->

## Business Logic Layer

<!-- Procedures, rules defining the business (auction handling, bidding) -->

<!-- pub/sub for online bidding -->

<!-- Transactional outbox pattern for handling `natural' auction completion? -->
<!-- Valet Key pattern for image upload -->

### API specification

<!-- DTO? -->

<!-- TODO -->

#### Endpoints

**Account**

| Method | Path | Notes |
|---|---|---|
| POST | `/auth/register` | `{name, email, password}` |
| POST | `/auth/login` | `{email, password}`, sets cookie |
| POST | `/auth/logout` | resets cookie |
| GET / PUT | `/users/me` | view / update profile |
| DELETE | `/users/me` | 409 if blocked by active bids (see §4) |
| GET | `/users/me/balance` | `{available, locked}` |
| POST | `/users/me/balance/deposits` | `{amount}` |
| POST | `/users/me/balance/withdrawals` | `{amount}`, 409 if above available |

**Auctions**

| Method | Path | Notes |
|---|---|---|
| POST | `/auctions` | create |
| GET | `/auctions` | search and filter, see below |
| GET | `/auctions/{id}` | details, current price, status, commission |
| PUT | `/auctions/{id}` | seller only, only before start |
| DELETE | `/auctions/{id}` | seller only, only before start |
| POST | `/auctions/{id}/cancel` | early termination: closes unsuccessfully, releases the lock |
| POST | `/auctions/{id}/close` | early close: the top bidder wins, or unsuccessful if no bids |
| GET | `/users/me/auctions` | auctions I created |
| GET | `/users/me/bids` | auctions I bid on, with leading/outbid state |
| POST | `/auctions/ai-suggestions` | uses uploaded images, if any, `{name, description}` out. It's stateless because the auction doesn't exist yet when the seller uses it. |

`GET /auctions` query parameters: `q` (free text), `minPrice`, `maxPrice`, `startsFrom`, `startsTo` or `endsFrom`, `endsTo`, `status`, and (if you keep tags) `tags=a,b` with `tagMode=and|or`.

**Images**

| Method | Path | Notes |
|---|---|---|
| POST | `/auctions/{id}/images` | multipart, PNG only, ≤5 MB, only before start |
| DELETE | `/auctions/{id}/images/{imageId}` | |

**Bids**

| Method | Path | Notes |
|---|---|---|
| POST | `/auctions/{id}/bids` | `{amount}` |
| GET | `/auctions/{id}/bids` | anonymous history: amount, time, and an `isMine` flag |

**Live updates (SSE)**

| Endpoint | Purpose |
|---|---|
| `GET /auctions/events?<same filters as list>` | new auctions matching the filter appear automatically in the list |
| `GET /auctions/{id}/events` | live updates on a detail page |

Event types: `auction.created`, `auction.updated`, `auction.deleted`, `bid.placed` (new price and bid count), `auction.closed` (result), `auction.cancelled`. Include an `id:` on each event so clients can resume via `Last-Event-ID`.

Don't leak bidder identity in events either (see the anonymous history note in your TODO comments).

## Presentation Layer

<!-- User-centric? -->

## end-to-end???

<!-- sequence diagrams (how does a bid happen?) -->
