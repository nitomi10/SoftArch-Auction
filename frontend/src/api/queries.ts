import { queryOptions, useQuery } from "@tanstack/react-query";
import { api } from "./client";
import type { Auction, Filters } from "./types";

/**
 * Every server read goes through these keys so mutations and live events can
 * invalidate exactly what changed. All auction data lives under "auctions".
 */
export const queryKeys = {
  session: ["session"] as const,
  balance: ["balance"] as const,
  transactions: ["transactions"] as const,
  auctions: ["auctions"] as const,
  auctionList: (filters: Filters) => ["auctions", "list", filters] as const,
  auction: (id: number) => ["auctions", "detail", id] as const,
  bids: (id: number) => ["auctions", "detail", id, "bids"] as const,
  similar: (id: number, tags: string[]) => ["auctions", "similar", id, tags] as const,
  myAuctions: ["auctions", "mine"] as const,
  myBids: ["auctions", "my-bids"] as const,
  aiStatus: ["ai-status"] as const,
};

export const sessionQuery = queryOptions({
  queryKey: queryKeys.session,
  queryFn: () => api.me(),
  staleTime: Infinity,
});

export function useSession() {
  const query = useQuery(sessionQuery);
  return { ...query, user: query.data ?? null };
}

export function useBalance() {
  const { user } = useSession();
  return useQuery({
    queryKey: queryKeys.balance,
    queryFn: () => api.balance(),
    enabled: !!user,
  });
}

export function useAiStatus() {
  const { user } = useSession();
  return useQuery({
    queryKey: queryKeys.aiStatus,
    queryFn: () => api.aiStatus(),
    enabled: !!user,
    // Only changes when the server restarts with a different AI key.
    staleTime: Infinity,
  });
}

export const transactionsQuery = queryOptions({
  queryKey: queryKeys.transactions,
  queryFn: () => api.transactions(),
});

export const auctionListQuery = (filters: Filters) =>
  queryOptions({
    queryKey: queryKeys.auctionList(filters),
    queryFn: () => api.auctions(filters),
  });

export const auctionQuery = (id: number) =>
  queryOptions({ queryKey: queryKeys.auction(id), queryFn: () => api.auction(id) });

export const bidsQuery = (id: number) =>
  queryOptions({ queryKey: queryKeys.bids(id), queryFn: () => api.bids(id) });

export const similarQuery = (auction: Auction) =>
  queryOptions({
    queryKey: queryKeys.similar(auction.id, auction.tags),
    queryFn: async () =>
      (await api.auctions({ tags: auction.tags.join(","), tagMode: "any" }))
        .filter((item) => item.id !== auction.id)
        .slice(0, 3),
    enabled: auction.tags.length > 0,
  });

export const myAuctionsQuery = (tab: "selling" | "bids") =>
  queryOptions({
    queryKey: tab === "selling" ? queryKeys.myAuctions : queryKeys.myBids,
    queryFn: () => (tab === "selling" ? api.myAuctions() : api.myBids()),
  });
