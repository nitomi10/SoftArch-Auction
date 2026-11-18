import { useSearchParams } from "react-router";
import type { Filters } from "../api/types";
import { filtersFromParams } from "../lib/filters";

type FilterChanges = Partial<Record<keyof Filters | "page", string | undefined>>;

/** Browse filters, sort and page live in the URL so results can be shared and bookmarked. */
export function useAuctionFilters() {
  const [params, setParams] = useSearchParams();
  const filters = filtersFromParams(params);
  const page = Math.max(1, Math.floor(Number(params.get("page"))) || 1);

  function setFilters(changes: FilterChanges) {
    setParams((previous) => {
      const next = new URLSearchParams(previous);
      for (const [key, value] of Object.entries(changes)) {
        if (value) next.set(key, value);
        else next.delete(key);
      }
      // Any filter change starts again from the first page.
      if (!("page" in changes)) next.delete("page");
      return next;
    });
  }

  return {
    filters,
    page,
    setFilters,
    reset: () => setParams({}),
    hasFilters: Object.keys(filters).length > 0,
  };
}
