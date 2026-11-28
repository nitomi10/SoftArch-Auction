# Requirements Specification
*Building an Online Auction System - Software Architectures course homework*

## Brief Task Description

The software to be developed is a web application capable of conducting real-time online auctions (creating, listing, modifying, deleting, and closing auctions, bidding on auctions, etc.).

Moderating auctions and user activity is outside the scope of this project. The goal of the software is to enable large numbers of auctions to be conducted online, even when many documents are involved. A more detailed description can be found in the Detailed Task Description section.

## The Development Team
Team members:

| Team member name  | Neptun code  | E-mail address  |
| :---- | :---- | :---- |
| Niethammer Tamás | UXLVRE  | niethammer.tomi@gmail.com  |
| Szatmáry Zoltán |  AIO6BZ | szatmary.zoltan@edu.bme.hu |
| Szabó Gergő István | YBKOCW | szabo.gergoistvan@edu.bme.hu |
| Szijártó Marcal | KEUGC6 | szijarto.marcal@edu.bme.hu |

Given the small size of the team, we did not consider it important to assign dedicated roles within the team.

## Detailed Task Description

Our goal in this project is to build a web application capable of managing *English auction* type online auctions on a unified website. After logging in, users can manage auctions and have their associated bids and their own auctions stored.


### Use Case Diagram

The use case diagram below helps illustrate what is described in the task description.

![Use Case](figures/use_case.png)

### Description

In the system, users are characterized by the following properties:

- A user can **register** in the system, providing their *details* in the process.
  - *name*: the user's full name
  - *e-mail address*: a unique e-mail address used to identify the user
  - *password*: a password used to authenticate the user
- A user can **log in** to the system, providing their *credentials* in the process.
- A user can **log out** of the system, whereupon the system ends the user's authenticated session.
- A user can **view** their own details, whereupon the system displays their *details*.
- A user can **modify** their own details, changing their *details* in the process.
- A user can **delete** their own account, whereupon the system ends the user's authenticated session and deletes the user's data.
  - A user cannot delete their account if they have placed bids on auctions that have not yet closed.
  - Upon deletion, auctions created by the user are deleted if they have not started yet; auctions that have already started close without a result, and the system releases the amount held on the balance of the buyer who placed the most recent bid.
- A user can **deposit** to their own balance, whereupon the system increases the user's balance by the deposited amount.
- A user can **withdraw** from their own balance, whereupon the system decreases the user's balance by the withdrawn amount.

In the system, auctions are characterized by the following properties:

- A user (hereinafter: *seller*) can **create** an *auction*, providing the *auction details* in the process.
  - *starting price*: a price specified in HUF; bids lower than this are not accepted
  - *bid increment*: a minimum amount specified in HUF by which the next bidding buyer's bid must exceed the most recent bid amount (or, if there is none, the starting price)
  - *name*: the name of the item to be sold
  - *description*: a free-text description
  <!-- - *tags*: a list of existing or newly created tags describing the nature and category of the item (maximum 5) -->
  - *images*: image files in PNG format (max. 5 MB in size)
  - *auction start*: an exact date and time before which no bids can be placed on the auction
  - *auction end*: an exact date and time after which no bids can be placed on the auction
- When creating an auction, the seller can optionally use **AI-based processing**, which sets the item's name and short description based on the uploaded image, if these have not been filled in yet.
- Once created, the auction immediately **appears** among the browsable auctions in the registry.
- The seller can **modify** the auction details after creation.
- After the auction has started, its details can no longer be modified.
- The seller can **delete** the auction in three ways:
  - By deleting it before the auction starts, in which case the system immediately removes the auction from the registry.
  - By cancelling it prematurely after the auction has started, in which case the auction closes without a result, buyers can no longer place bids on it, and the system releases the amount held on the balance of the buyer who placed the most recent bid.
  - By closing it prematurely after the auction has started, in which case the buyer who placed the most recent bid **wins** the auction, if there is one; otherwise the auction closes without a result.
- An auction is *active* at a given moment if, at that moment, the auction start has already passed, the auction end has not yet been reached, and the seller has not deleted the auction.

- In the list (registry) of created auctions, a user can **follow** auctions **live** and **browse** them, which includes:
  - **searching** auctions by their details (free-text search across any of the auction details);
  - **filtering** auctions:
    - by their tags:
      - tagged with a single specified tag
      - tagged with all of several specified tags ("AND relation")
      - tagged with any of several specified tags ("OR relation")
    - by price range
    - by time range
  - **automatic display** of new auctions that match the search criteria.

- A user (hereinafter: *buyer*) can **bid**, i.e. place a *bid* on an auction with a specific *bid amount*, provided that the following conditions are met:
  - the auction is *active*,
  - the *bid amount* is greater than or equal to the sum of the bid amount of the most recent bid on the auction and the *bid increment* defined for the auction,
  - and the buyer's *balance* covers the *bid*, i.e. the *balance* is greater than or equal to the combined sum of the *bid amount* and the *commission* payable to the platform after the transaction.
- Upon a successful bid, the system places a hold on the bid amount and the commission from the buyer's balance, and at the same time **releases** the hold of the buyer who previously placed the most recent bid on the auction, **refunding** the held amount.

- An auction **closes successfully** if there was a bidding buyer and the auction either reached its end or was closed prematurely.
  - After a successful close, the buyer who placed the most recent bid is the *winner*.
  - After closing, the system deducts from the winner's balance the amount held during their most recent bid together with the commission, and credits the buyer's bid amount to the seller's balance.
- An auction **closes without a result** if the auction reached its end or was closed prematurely and there was no bidding buyer, or if the auction ended through premature cancellation initiated by the seller.

## Technical Parameters 

The application follows a three-tier architecture.
The backend server is built on **ASP.NET Core**, while the web frontend is based on **React.js** technology, using modern component libraries.
The decision in favor of a web platform was made for the sake of compatibility and development speed, as this allows users to access the application through any popular browser, regardless of the operating system they use.
The application stores its structured data in a *relational database management system (RDBMS)*, using a **PostgreSQL** database backend for this purpose.
The backend accesses the database through an *object-relational mapper (ORM)* system, relying on **Entity Framework (EF) Core** for this.
The backend implements the authentication infrastructure required for user registration and login, as well as the related data models, building on **ASP.NET Core Identity**.
The application performs live updates of auctions using the .NET **Server-Sent Events** API.
For artificial intelligence features, the backend relies on the **`Microsoft.Extensions.AI`** library.
The system is designed so that, in line with industry standards, it can be easily operated on any cloud platform, or on on-premises infrastructure based on **GNU/Linux** (e.g. Debian 13, Ubuntu Server 26.04, Red Hat Enterprise Linux 10.2) or Windows Server. Furthermore, as deployment models, it also supports **Docker** or **Kubernetes** based containerization technologies as first-class target platforms.
