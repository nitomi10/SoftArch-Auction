import { Button, Group, TextInput } from "@mantine/core";
import { IconAdjustmentsHorizontal, IconSearch } from "@tabler/icons-react";

interface SearchBarProps {
  query: string;
  filtersOpen: boolean;
  onSearch: (query: string) => void;
  onToggleFilters: () => void;
}

/** Uses a React form action, so no submit event handling is needed. */
export function SearchBar({ query, filtersOpen, onSearch, onToggleFilters }: SearchBarProps) {
  return (
    <form
      role="search"
      action={(data) => {
        const query = data.get("q");
        onSearch(typeof query === "string" ? query.trim() : "");
      }}
      // Remount when the URL query changes so the field shows the current search.
      key={query}
    >
      <Group gap="sm" wrap="nowrap" align="flex-end">
        <TextInput
          name="q"
          type="search"
          defaultValue={query}
          aria-label="Search auctions"
          placeholder="Search for a chair, a camera, a good story…"
          leftSection={<IconSearch size={18} aria-hidden />}
          flex={1}
          size="md"
        />
        <Button type="submit" size="md">
          Search
        </Button>
        <Button
          size="md"
          variant={filtersOpen ? "light" : "default"}
          onClick={onToggleFilters}
          aria-expanded={filtersOpen}
          aria-controls="advanced-filters"
          leftSection={<IconAdjustmentsHorizontal size={18} aria-hidden />}
        >
          Filters
        </Button>
      </Group>
    </form>
  );
}
