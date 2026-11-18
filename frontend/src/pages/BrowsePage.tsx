import { Link } from "react-router";
import {
  Anchor,
  Button,
  Collapse,
  Divider,
  Group,
  Pagination,
  Paper,
  Select,
  Stack,
  Text,
  Title,
} from "@mantine/core";
import { useDisclosure } from "@mantine/hooks";
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { auctionListQuery } from "../api/queries";
import { AuctionCard } from "../components/AuctionCard";
import { AuctionGrid, AuctionGridSkeleton } from "../components/AuctionGrid";
import { EmptyState } from "../components/EmptyState";
import { LiveUpdatesAlert } from "../components/LiveUpdatesAlert";
import { QueryError } from "../components/QueryError";
import { BrowseIntro } from "../features/browse/BrowseIntro";
import { CategoryFilter } from "../features/browse/CategoryFilter";
import { FilterPanel } from "../features/browse/FilterPanel";
import { HowItWorks } from "../features/browse/HowItWorks";
import { SearchBar } from "../features/browse/SearchBar";
import { useAuctionFilters } from "../hooks/useAuctionFilters";
import { useLiveUpdates } from "../hooks/useLiveUpdates";
import { PAGE_SIZE, SORT_OPTIONS } from "../lib/filters";

export default function BrowsePage() {
  const { filters, page, setFilters, reset, hasFilters } = useAuctionFilters();
  const [filtersOpen, filtersPanel] = useDisclosure(false);
  const auctions = useQuery({ ...auctionListQuery(filters), placeholderData: keepPreviousData });
  const live = useLiveUpdates(null, filters);

  const results = auctions.data ?? [];
  const pageCount = Math.max(1, Math.ceil(results.length / PAGE_SIZE));
  const currentPage = Math.min(page, pageCount);
  const visible = results.slice((currentPage - 1) * PAGE_SIZE, currentPage * PAGE_SIZE);

  return (
    <Stack gap={48}>
      <BrowseIntro />

      <Stack gap="md" component="section" id="discover" aria-labelledby="discover-title">
        <Group justify="space-between" align="flex-end">
          <Title order={2} id="discover-title">
            Find your next favourite
          </Title>
          <Anchor component={Link} to="/sell" size="sm">
            Have something to sell?
          </Anchor>
        </Group>

        <SearchBar
          query={filters.q ?? ""}
          filtersOpen={filtersOpen}
          onSearch={(q) => setFilters({ q })}
          onToggleFilters={filtersPanel.toggle}
        />
        <Collapse expanded={filtersOpen} id="advanced-filters">
          <Paper>
            <FilterPanel
              key={JSON.stringify(filters)}
              filters={filters}
              onApply={setFilters}
              onClear={reset}
            />
          </Paper>
        </Collapse>
        <CategoryFilter
          tags={filters.tags}
          onChange={(tags) => setFilters({ tags, tagMode: undefined })}
        />

        <Group justify="space-between" align="flex-end">
          <Group gap="xs">
            <Text aria-live="polite">
              <strong>{results.length}</strong> {results.length === 1 ? "find" : "finds"}
            </Text>
            {hasFilters && (
              <Button variant="subtle" size="compact-sm" onClick={reset}>
                Reset filters
              </Button>
            )}
          </Group>
          <Select
            label="Sort by"
            data={SORT_OPTIONS}
            value={filters.sort ?? "ending"}
            onChange={(sort) => setFilters({ sort: sort ?? undefined })}
            allowDeselect={false}
            w={220}
          />
        </Group>

        {live.disconnected && <LiveUpdatesAlert onRefresh={() => void live.refresh()} />}

        {auctions.isPending ? (
          <AuctionGridSkeleton count={PAGE_SIZE} />
        ) : auctions.isError ? (
          <QueryError error={auctions.error} onRetry={() => void auctions.refetch()} />
        ) : results.length === 0 ? (
          <EmptyState
            title="No finds just yet"
            action={
              hasFilters && (
                <Button variant="default" onClick={reset}>
                  Clear filters
                </Button>
              )
            }
          >
            Try a different search, a wider price range or another category.
          </EmptyState>
        ) : (
          <>
            <AuctionGrid>
              {visible.map((auction) => (
                <AuctionCard key={auction.id} auction={auction} />
              ))}
            </AuctionGrid>
            {pageCount > 1 && (
              <Group justify="center" mt="md">
                <Pagination
                  total={pageCount}
                  value={currentPage}
                  onChange={(next) => setFilters({ page: String(next) })}
                  getControlProps={(control) => ({
                    "aria-label": control === "previous" ? "Previous page" : "Next page",
                  })}
                />
              </Group>
            )}
          </>
        )}
      </Stack>

      <Divider />
      <HowItWorks />
    </Stack>
  );
}
