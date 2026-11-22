export interface User {
  id: number;
  fullName: string;
  email: string;
}
export interface Balance {
  available: number;
  locked: number;
}
export type AuctionStatus = "upcoming" | "active" | "closed" | "cancelled";
export interface AuctionImage {
  id: number;
  url: string;
}
export interface Auction {
  id: number;
  sellerId: number | null;
  sellerName: string;
  title: string;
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
}
export interface Bid {
  id: number;
  amount: number;
  time: string;
  isMine: boolean;
}
export interface Transaction {
  id: number;
  amount: number;
  time: string;
  description: string;
}
export interface AuctionInput {
  title: string;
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
  startsAfter?: string;
  endsBefore?: string;
  sort?: string;
}
export interface Api {
  me(): Promise<User | null>;
  login(email: string, password: string): Promise<User>;
  register(fullName: string, email: string, password: string): Promise<User>;
  logout(): Promise<void>;
  updateProfile(input: { fullName: string; email: string; password?: string }): Promise<User>;
  deleteProfile(): Promise<void>;
  balance(): Promise<Balance>;
  transfer(type: "deposits" | "withdrawals", amount: number): Promise<void>;
  transactions(): Promise<Transaction[]>;
  auctions(filters?: Filters): Promise<Auction[]>;
  auction(id: number): Promise<Auction>;
  myAuctions(): Promise<Auction[]>;
  myBids(): Promise<Auction[]>;
  bids(id: number): Promise<Bid[]>;
  bid(id: number, amount: number): Promise<void>;
  create(input: AuctionInput): Promise<Auction>;
  update(id: number, input: AuctionInput): Promise<Auction>;
  action(id: number, action: "cancel" | "close" | "delete"): Promise<void>;
  upload(id: number, file: File): Promise<AuctionImage>;
  removeImage(id: number, imageId: number): Promise<void>;
  suggest(files: File[]): Promise<{ title: string; description: string; tags: string[] }>;
  aiStatus(): Promise<{ available: boolean }>;
  subscribe(
    id: number | null,
    filters: Filters,
    onChange: () => void,
    onError: () => void,
  ): () => void;
}
