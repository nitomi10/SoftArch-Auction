import { CATEGORIES } from "./filters";

export const TAG_MAX_LENGTH = 30;

// Same rules as the backend's ListingRules, so typed and AI tags compare the same way.
export function normalizeTag(tag: string): string {
  return tag.replaceAll("&", " and ").replace(/\s+/g, " ").trim().toLowerCase();
}

export function isValidTag(normalizedTag: string): boolean {
  return (
    normalizedTag.length >= 1 &&
    normalizedTag.length <= TAG_MAX_LENGTH &&
    /^[\p{L}0-9 -]+$/u.test(normalizedTag)
  );
}

// AI tags come normalized; a matching category keeps its UI spelling so the category chips still find it.
export function toCategorySpelling(tag: string): string {
  return CATEGORIES.find((category) => normalizeTag(category) === normalizeTag(tag)) ?? tag;
}

export function uniqueTags(tags: string[]): string[] {
  const seen = new Set<string>();
  return tags
    .map((tag) => tag.trim())
    .filter((tag) => {
      const key = normalizeTag(tag);
      if (!key || seen.has(key)) return false;
      seen.add(key);
      return true;
    });
}
