import { useEffect, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { api } from "../api/client";
import { queryKeys } from "../api/queries";
import type { Filters } from "../api/types";

/**
 * Subscribes to server-sent events for one auction (`auctionId`) or for the
 * filtered list (`null`) and refetches affected queries when something changes.
 */
export function useLiveUpdates(auctionId: number | null, filters: Filters = {}) {
  const queryClient = useQueryClient();
  const subscriptionKey = JSON.stringify([auctionId, filters]);
  const [failedKey, setFailedKey] = useState<string | null>(null);

  useEffect(() => {
    const [id, currentFilters] = JSON.parse(subscriptionKey) as [number | null, Filters];
    return api.subscribe(
      id,
      currentFilters,
      () => {
        setFailedKey(null);
        void queryClient.invalidateQueries({ queryKey: queryKeys.auctions });
        void queryClient.invalidateQueries({ queryKey: queryKeys.balance });
      },
      () => setFailedKey(subscriptionKey),
    );
  }, [queryClient, subscriptionKey]);

  return {
    disconnected: failedKey === subscriptionKey,
    refresh: () => queryClient.invalidateQueries({ queryKey: queryKeys.auctions }),
  };
}
