import dayjs from "dayjs";
import type { Filters } from "../api/types";

export const CATEGORIES = ["Furniture", "Electronics", "Art & objects", "Books", "Outdoors"];

export const SORT_OPTIONS = [
  { value: "ending", label: "Ending soonest" },
  { value: "newest", label: "Starting latest" },
  { value: "price-asc", label: "Price: low to high" },
  { value: "price-desc", label: "Price: high to low" },
];

export const STATUS_OPTIONS = [
  { value: "active", label: "Live" },
  { value: "upcoming", label: "Coming soon" },
  { value: "closed", label: "Closed" },
  { value: "cancelled", label: "Cancelled" },
];

export const FILTER_KEYS = [
  "q",
  "minPrice",
  "maxPrice",
  "status",
  "tags",
  "tagMode",
  "startsFrom",
  "startsTo",
  "endsFrom",
  "endsTo",
  "sort",
] as const satisfies readonly (keyof Filters)[];

export const PAGE_SIZE = 6;

/** Only known filter keys are forwarded to the API; `page` stays client-side. */
export function filtersFromParams(params: URLSearchParams): Filters {
  const filters: Filters = {};
  for (const key of FILTER_KEYS) {
    const value = params.get(key);
    if (value) filters[key] = value;
  }
  return filters;
}

const URL_DATE = "YYYY-MM-DDTHH:mm";
const PICKER_DATE = "YYYY-MM-DD HH:mm:ss";

/** Local "YYYY-MM-DDTHH:mm" in the URL ⇄ Mantine's "YYYY-MM-DD HH:mm:ss" picker value. */
export const urlDateToPicker = (value: string | undefined) =>
  value && dayjs(value).isValid() ? dayjs(value).format(PICKER_DATE) : null;

export const pickerDateToUrl = (value: string | null) =>
  value ? dayjs(value).format(URL_DATE) : undefined;

export const splitTags = (value: string | undefined) =>
  value
    ? [
        ...new Set(
          value
            .split(",")
            .map((tag) => tag.trim())
            .filter(Boolean),
        ),
      ]
    : [];
