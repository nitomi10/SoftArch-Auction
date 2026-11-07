export interface User {
  id: string;
  name: string;
  email: string;
}
export interface Balance {
  available: number;
  locked: number;
}
export type AuctionStatus = "upcoming" | "active" | "closed" | "cancelled";
export interface AuctionImage {
  id: string;
  url: string;
}
export interface Auction {
  id: string;
  sellerId: string;
  sellerName: string;
  name: string;
  description: string;
  startingPrice: number;
  bidIncrement: number;
  currentPrice: number;
  startsAt: string;
  endsAt: string;
  status: AuctionStatus;
  tags: string[];
  images: AuctionImage[];
  bidCount: number;
  isLeading: boolean;
  commissionRate: number;
}
export interface Bid {
  id: string;
  amount: number;
  time: string;
  isMine: boolean;
}
export interface Transaction {
  id: string;
  amount: number;
  time: string;
  description: string;
}
export interface AuctionInput {
  name: string;
  description: string;
  startingPrice: number;
  bidIncrement: number;
  startsAt: string;
  endsAt: string;
  tags: string[];
}
export interface Filters {
  q?: string;
  minPrice?: string;
  maxPrice?: string;
  status?: string;
  tags?: string;
  tagMode?: string;
  startsFrom?: string;
  startsTo?: string;
  endsFrom?: string;
  endsTo?: string;
  sort?: string;
}
export interface Api {
  me(): Promise<User | null>;
  login(email: string, password: string): Promise<User>;
  register(name: string, email: string, password: string): Promise<User>;
  logout(): Promise<void>;
  updateProfile(input: { name: string; email: string; password?: string }): Promise<User>;
  deleteProfile(): Promise<void>;
  balance(): Promise<Balance>;
  transfer(type: "deposits" | "withdrawals", amount: number): Promise<void>;
  transactions(): Promise<Transaction[]>;
  auctions(filters?: Filters): Promise<Auction[]>;
  auction(id: string): Promise<Auction>;
  myAuctions(): Promise<Auction[]>;
  myBids(): Promise<Auction[]>;
  bids(id: string): Promise<Bid[]>;
  bid(id: string, amount: number): Promise<void>;
  create(input: AuctionInput): Promise<Auction>;
  update(id: string, input: AuctionInput): Promise<Auction>;
  action(id: string, action: "cancel" | "close" | "delete"): Promise<void>;
  upload(id: string, file: File): Promise<AuctionImage>;
  removeImage(id: string, imageId: string): Promise<void>;
  suggest(files: File[]): Promise<{ name: string; description: string }>;
  subscribe(
    id: string | null,
    filters: Filters,
    onChange: () => void,
    onError: () => void,
  ): () => void;
}
