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
    tagMode: z.enum(["or", "and"]),
    startsFrom: date,
    startsTo: date,
    endsFrom: date,
    endsTo: date,
  })
  .refine((v) => v.minPrice === "" || v.maxPrice === "" || v.maxPrice >= v.minPrice, {
    path: ["maxPrice"],
    error: "The maximum must not be lower than the minimum.",
  })
  .refine((v) => before(v.startsFrom, v.startsTo), {
    path: ["startsTo"],
    error: "Choose a time after “Starts after”.",
  })
  .refine((v) => before(v.endsFrom, v.endsTo), {
    path: ["endsTo"],
    error: "Choose a time after “Ends after”.",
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
      tagMode: filters.tagMode === "and" ? "and" : "or",
      startsFrom: urlDateToPicker(filters.startsFrom),
      startsTo: urlDateToPicker(filters.startsTo),
      endsFrom: urlDateToPicker(filters.endsFrom),
      endsTo: urlDateToPicker(filters.endsTo),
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
      startsFrom: pickerDateToUrl(values.startsFrom),
      startsTo: pickerDateToUrl(values.startsTo),
      endsFrom: pickerDateToUrl(values.endsFrom),
      endsTo: pickerDateToUrl(values.endsTo),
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
                { value: "or", label: "Any tag" },
                { value: "and", label: "Every tag" },
              ]}
              {...form.getInputProps("tagMode")}
            />
          </Stack>
        </SimpleGrid>
        <SimpleGrid cols={{ base: 1, sm: 2, md: 4 }}>
          <DateTimePicker label="Starts after" clearable {...form.getInputProps("startsFrom")} />
          <DateTimePicker label="Starts before" clearable {...form.getInputProps("startsTo")} />
          <DateTimePicker label="Ends after" clearable {...form.getInputProps("endsFrom")} />
          <DateTimePicker label="Ends before" clearable {...form.getInputProps("endsTo")} />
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
