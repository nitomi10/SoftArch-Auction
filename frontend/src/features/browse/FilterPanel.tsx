import {
  Button,
  Group,
  NumberInput,
  SegmentedControl,
  Select,
  SimpleGrid,
  Stack,
  TagsInput,
  Text,
} from "@mantine/core";
import { DateTimePicker } from "@mantine/dates";
import { schemaResolver, useForm } from "@mantine/form";
import dayjs from "dayjs";
import { z } from "zod";
import type { Filters } from "../../api/types";
import {
  CATEGORIES,
  pickerDateToUrl,
  splitTags,
  STATUS_OPTIONS,
  urlDateToPicker,
} from "../../lib/filters";

const price = z.union([z.number().int().min(0), z.literal("")]);
const date = z.string().nullable();
const before = (from: string | null, to: string | null) =>
  !from || !to || !dayjs(to).isBefore(dayjs(from));

const schema = z
  .object({
    minPrice: price,
    maxPrice: price,
    status: z.string().nullable(),
    tags: z.array(z.string()),
    tagMode: z.enum(["any", "all"]),
    startsAfter: date,
    endsBefore: date,
  })
  .refine((v) => v.minPrice === "" || v.maxPrice === "" || v.maxPrice >= v.minPrice, {
    path: ["maxPrice"],
    error: "The maximum must not be lower than the minimum.",
  })
  .refine((v) => before(v.startsAfter, v.endsBefore), {
    path: ["endsBefore"],
    error: "Choose a time after “Starts after”.",
  });

type FilterValues = z.infer<typeof schema>;

const toNumber = (value: string | undefined) =>
  value && Number.isFinite(Number(value)) ? Number(value) : "";

interface FilterPanelProps {
  filters: Filters;
  onApply: (changes: Filters) => void;
  onClear: () => void;
}

/** Advanced filters. Remount with a new `key` to reset it when the URL changes. */
export function FilterPanel({ filters, onApply, onClear }: FilterPanelProps) {
  const form = useForm<FilterValues>({
    initialValues: {
      minPrice: toNumber(filters.minPrice),
      maxPrice: toNumber(filters.maxPrice),
      status: filters.status ?? null,
      tags: splitTags(filters.tags),
      tagMode: filters.tagMode === "all" ? "all" : "any",
      startsAfter: urlDateToPicker(filters.startsAfter),
      endsBefore: urlDateToPicker(filters.endsBefore),
    },
    validate: schemaResolver(schema, { sync: true }),
  });

  const apply = form.onSubmit((values) =>
    onApply({
      minPrice: values.minPrice === "" ? undefined : String(values.minPrice),
      maxPrice: values.maxPrice === "" ? undefined : String(values.maxPrice),
      status: values.status ?? undefined,
      tags: values.tags.join(",") || undefined,
      tagMode: values.tags.length > 1 ? values.tagMode : undefined,
      startsAfter: pickerDateToUrl(values.startsAfter),
      endsBefore: pickerDateToUrl(values.endsBefore),
    }),
  );

  return (
    <form onSubmit={apply} aria-label="Advanced filters">
      <Stack gap="md">
        <SimpleGrid cols={{ base: 1, sm: 2, md: 3 }}>
          <NumberInput label="Minimum price (HUF)" min={0} {...form.getInputProps("minPrice")} />
          <NumberInput label="Maximum price (HUF)" min={0} {...form.getInputProps("maxPrice")} />
          <Select
            label="Status"
            placeholder="Any status"
            data={STATUS_OPTIONS}
            clearable
            {...form.getInputProps("status")}
          />
          <TagsInput
            label="Tags"
            placeholder="Type a tag and press Enter"
            data={CATEGORIES}
            clearable
            {...form.getInputProps("tags")}
          />
          <Stack gap={4}>
            <Text size="sm" fw={500} component="span" id="tag-mode-label">
              Match tags
            </Text>
            <SegmentedControl
              aria-labelledby="tag-mode-label"
              data={[
                { value: "any", label: "Any tag" },
                { value: "all", label: "Every tag" },
              ]}
              {...form.getInputProps("tagMode")}
            />
          </Stack>
        </SimpleGrid>
        <SimpleGrid cols={{ base: 1, sm: 2 }}>
          <DateTimePicker label="Starts after" clearable {...form.getInputProps("startsAfter")} />
          <DateTimePicker label="Ends before" clearable {...form.getInputProps("endsBefore")} />
        </SimpleGrid>
        <Group>
          <Button type="submit">Apply filters</Button>
          <Button variant="subtle" onClick={onClear}>
            Clear all
          </Button>
        </Group>
      </Stack>
    </form>
  );
}
