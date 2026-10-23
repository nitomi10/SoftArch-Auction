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

## Business Layer

<!-- Procedures, high-level queries -->

<!-- pub/sub for online bidding -->

### API specification

<!-- TODO -->

## Presentation Layer

<!-- User-centric? -->


## end-to-end???

<!-- 
sequence diagrams (how does a bid happen?)

-->
