# Architecture

## Data Model -- Extended

### Tables

User
- user_id (PK)
- fullname
- email
- password

Account
- account_id (PK)
- user_id (FK)
- last_balance  # cached from ledger?
- last_hold     # cached from ledger?
- last_transaction_id

Auction
- auction_id (PK)
- seller_user_id (FK)
- name
- description
- start_date
- end_date
- starting_price
- min_increment
- cancellation
- early_completion
- last_bid  # cached from bids?

Media
- media_id (PK)
- auction_id (FK)
- blob_id  # from S3/Garage/MinIO

Bid
- bid_id (PK)
- buyer_user_id (FK)
- auction_id (FK)
- amount

InternalTransfer
- transfer_id (PK)
- auction_id (FK)
- ledger_entry_id (FK)

ExternalPayment
- payment_id (PK)
- type  # USER_DEPOSIT / USER_WITHDRAWAL / FEE_PAYMENT -- for accounting purpose only
- ledger_entry_id (FK)  # single ledger entry (either +/-)

LedgerEntry
- ledger_entry_id (PK)
- from_account_id (FK)
- to_account_id (FK)
- timestamp
- amount  # +/-

### Scenario1: userA wins the auctionX of userB
   auctionX(auction_id=x,seller_user_id=b)
   userA(user_id=a)
   userB(user_id=b)
   bid1(bid_id=1,buyer_user_id=a,auction_id=x,amount=1000)
   internalTransfer1(transfer_id=1,auction_id=x,buyer_ledger_entry_id=1,seller_ledger_entry_id=2)
   ledger1(ledger_entry_id=1,user_id=a,amount=-1000)
   ledger2(ledger_entry_id=2,user_id=b,amount=+1000)

### Scenario2: userA deposits
   userA(user_id=a)
   externalPayment(payment_id=1,type=DEPOSIT,ledger_entry_id=1)
   ledgerEntry1(ledger_entry_id=1,user_id=a,amount=+3000)

### Scenario3: userA bids on auctionX of userB
   auctionX(auction_id=x,seller_user_id=b)
   userA(user_id=a)
   accountA(account_id=a,user_id=a,last_balance=1500,last_hold=500)
   userB(user_id=b)
   accountB(account_id=b,user_id=b,last_balance=1000)
   bid2(bid_id=2,buyer_user_id=a,auction_id=x,amount=1000)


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
- name
- description
- start_date
- end_date
- starting_price
- min_increment
- cancellation
- early_completion
- last_bid  # cached from bids?

Media
- media_id (PK)
- auction_id (FK)
- blob_id  # from S3/Garage/MinIO

Bid
- bid_id (PK)
- buyer_user_id (FK)
- auction_id (FK)
- amount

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

**Account and balance**

| Method | Path | Notes |
|---|---|---|
| POST | `/auth/register` | `{name, email, password}` |
| POST | `/auth/login` | `{email, password}`, sets cookie |
| POST | `/auth/logout` | |
| GET / PUT | `/users/me` | view / update profile |
| DELETE | `/users/me` | 409 if blocked by active bids (see §4) |
| GET | `/users/me/balance` | `{available, locked}` |
| POST | `/users/me/balance/deposits` | `{amount}` |
| POST | `/users/me/balance/withdrawals` | `{amount}`, 409 if above available |

**Auctions**

| Method | Path | Notes |
|---|---|---|
| POST | `/auctions` | create (name, description, startingPrice, bidIncrement, startsAt, endsAt) |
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

<!-- 
sequence diagrams (how does a bid happen?)
-->
