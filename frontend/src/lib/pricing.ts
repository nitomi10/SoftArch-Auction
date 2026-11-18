import type { Auction } from "../api/types";

/** Platform-wide buyer commission (specification: "jutalék"). It is not configurable per auction. */
export const COMMISSION_RATE = 0.05;

export const buyerFee = (amount: number) => Math.ceil(amount * COMMISSION_RATE);

/** Amount locked from the bidder's balance: the bid plus the buyer fee. */
export const reservedAmount = (amount: number) => amount + buyerFee(amount);

export const minimumBid = (auction: Pick<Auction, "currentPrice" | "bidIncrement">) =>
  auction.currentPrice + auction.bidIncrement;
