import { Chip, Group } from "@mantine/core";
import { CATEGORIES } from "../../lib/filters";

const ALL = "all";

/** Quick category shortcuts. Categories are ordinary tags. */
export function CategoryFilter({
  tags,
  onChange,
}: {
  tags?: string;
  onChange: (tag?: string) => void;
}) {
  const value = tags && CATEGORIES.includes(tags) ? tags : tags ? "" : ALL;
  return (
    <Chip.Group value={value} onChange={(next) => onChange(next === ALL ? undefined : next)}>
      <Group gap="xs" role="group" aria-label="Categories">
        <Chip value={ALL}>All finds</Chip>
        {CATEGORIES.map((category) => (
          <Chip key={category} value={category}>
            {category}
          </Chip>
        ))}
      </Group>
    </Chip.Group>
  );
}
