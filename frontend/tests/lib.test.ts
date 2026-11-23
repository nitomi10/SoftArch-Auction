import { describe, expect, it } from "vite-plus/test";
import dayjs from "dayjs";
import { loginSchema, profileSchema, registerSchema } from "../src/features/auth/schemas";
import { auctionSchema, toAuctionInput, toFormValues } from "../src/features/editor/auctionSchema";
import { filtersFromParams, pickerDateToUrl, splitTags, urlDateToPicker } from "../src/lib/filters";
import { formatMoney, plural, safeRedirect } from "../src/lib/format";
import { buyerFee, minimumBid, reservedAmount } from "../src/lib/pricing";
import { isValidTag, normalizeTag, toCategorySpelling, uniqueTags } from "../src/lib/tags";
import { auction } from "./utils";
import { loginPath } from "../src/auth";

describe("pricing", () => {
  it("requires an increment even on the first bid", () => {
    expect(minimumBid(auction)).toBe(10500);
    expect(minimumBid({ ...auction, currentPrice: 15000 })).toBe(15500);
  });

  it("rounds the buyer fee up to whole HUF", () => {
    expect(buyerFee(6500)).toBe(325);
    expect(buyerFee(6501)).toBe(326);
    expect(reservedAmount(6501)).toBe(6827);
  });
});

describe("format", () => {
  it("formats whole HUF amounts without decimals", () => {
    expect(formatMoney(12500)).toMatch(/12[\s,.]?500/);
    expect(formatMoney(12500)).not.toMatch(/\.\d{2}$/);
  });

  it("pluralises counts", () => {
    expect(plural(1, "bid")).toBe("1 bid");
    expect(plural(3, "bid")).toBe("3 bids");
  });

  it.each([
    ["/auctions/1?x=1", "/auctions/1?x=1"],
    ["//evil.example", "/"],
    ["/\\evil.example", "/"],
    ["https://evil.example", "/"],
    ["/login", "/"],
    [undefined, "/"],
    [42, "/"],
  ])("only accepts internal redirect targets (%s)", (value, expected) => {
    expect(safeRedirect(value)).toBe(expected);
  });

  it("builds sign-in links that return to the current page", () => {
    expect(loginPath("/auctions/1?x=1")).toBe("/login?from=%2Fauctions%2F1%3Fx%3D1");
    expect(loginPath("/", "/register")).toBe("/register");
  });
});

describe("filters", () => {
  it("forwards known filters only and keeps paging client-side", () => {
    const params = new URLSearchParams("q=chair&page=2&unknown=1&status=active&minPrice=");
    expect(filtersFromParams(params)).toEqual({ q: "chair", status: "active" });
  });

  it("round-trips picker dates through the URL format", () => {
    expect(urlDateToPicker("2026-05-01T10:30")).toBe("2026-05-01 10:30:00");
    expect(pickerDateToUrl("2026-05-01 10:30:00")).toBe("2026-05-01T10:30");
    expect(urlDateToPicker("not a date")).toBeNull();
  });

  it("splits, trims and de-duplicates tags", () => {
    expect(splitTags(" Books, ,Art,Books ")).toEqual(["Books", "Art"]);
    expect(splitTags(undefined)).toEqual([]);
  });
});

describe("tags", () => {
  it("normalizes like the backend, with & as and", () => {
    expect(normalizeTag("  Art &  Objects ")).toBe("art and objects");
    expect(isValidTag(normalizeTag("Caf\u00e9 chairs"))).toBe(true);
    expect(isValidTag(normalizeTag("bad!tag"))).toBe(false);
    expect(isValidTag("x".repeat(31))).toBe(false);
  });

  it("maps AI tags to the category spelling and keeps the first spelling of duplicates", () => {
    expect(toCategorySpelling("art and objects")).toBe("Art & objects");
    expect(toCategorySpelling("watches")).toBe("watches");
    expect(uniqueTags(["Furniture", " furniture", "", "watches"])).toEqual([
      "Furniture",
      "watches",
    ]);
  });
});

describe("auction schema", () => {
  const valid = {
    ...toFormValues(undefined, dayjs().add(1, "day")),
    title: "Chair",
    description: "Sturdy oak chair.",
  };

  it("accepts a complete new auction but requires a title and description", () => {
    expect(auctionSchema.safeParse(valid).success).toBe(true);
    expect(auctionSchema.safeParse(toFormValues()).success).toBe(false);
  });

  it("rejects a start time in the past and an end before the start", () => {
    const result = auctionSchema.safeParse({
      ...valid,
      startsAt: dayjs().subtract(1, "hour").format("YYYY-MM-DD HH:mm:ss"),
      endsAt: dayjs().subtract(2, "hour").format("YYYY-MM-DD HH:mm:ss"),
    });
    expect(result.success).toBe(false);
    const paths = result.error?.issues.map((issue) => issue.path.join("."));
    expect(paths).toContain("startsAt");
    expect(paths).toContain("endsAt");
  });

  it("accepts any number of valid tags but rejects a bad one", () => {
    const many = Array.from({ length: 8 }, (_, index) => `tag ${index}`);
    expect(auctionSchema.safeParse({ ...valid, tags: [...many, "Art & objects"] }).success).toBe(
      true,
    );
    expect(auctionSchema.safeParse({ ...valid, tags: ["bad!tag"] }).success).toBe(false);
  });

  it("rejects empty prices and fractional amounts", () => {
    expect(auctionSchema.safeParse({ ...valid, startingPrice: "" }).success).toBe(false);
    expect(auctionSchema.safeParse({ ...valid, bidIncrement: 1.5 }).success).toBe(false);
  });

  it("sends trimmed, unique tags and UTC instants to the API", () => {
    const input = toAuctionInput(
      auctionSchema.parse({ ...valid, title: " Chair ", tags: ["Books", " Books", ""] }),
    );
    expect(input.title).toBe("Chair");
    expect(input.tags).toEqual(["Books"]);
    expect(input.startsAt).toBe(dayjs(valid.startsAt).toISOString());
  });
});

describe("account schemas", () => {
  it("validates sign-in and registration input", () => {
    expect(loginSchema.safeParse({ email: "nope", password: "x" }).success).toBe(false);
    const account = { fullName: "Ada Lovelace", email: "ada@example.com" };
    expect(registerSchema.safeParse({ ...account, password: "short" }).success).toBe(false);
    expect(registerSchema.safeParse({ ...account, password: "Correct-Horse-9" }).success).toBe(
      true,
    );
  });

  it.each([
    ["too short", "Abc-1234"],
    ["no lowercase", "CORRECT-HORSE-9"],
    ["no uppercase", "correct-horse-9"],
    ["no digit", "Correct-Horse-X"],
    ["no symbol", "CorrectHorse9X"],
  ])("rejects passwords Identity would reject (%s)", (_reason, password) => {
    const account = { fullName: "Ada Lovelace", email: "ada@example.com" };
    expect(registerSchema.safeParse({ ...account, password }).success).toBe(false);
  });

  it("lets the profile keep the current password", () => {
    const profile = { fullName: "Ada", email: "ada@example.com" };
    expect(profileSchema.safeParse({ ...profile, password: "" }).success).toBe(true);
    expect(profileSchema.safeParse({ ...profile, password: "short" }).success).toBe(false);
    expect(profileSchema.safeParse({ ...profile, password: "Correct-Horse-9" }).success).toBe(true);
  });
});
