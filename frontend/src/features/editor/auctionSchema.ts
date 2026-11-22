import dayjs from "dayjs";
import { z } from "zod";
import type { Auction, AuctionInput } from "../../api/types";
import { AUCTION_DESCRIPTION_MAX, AUCTION_NAME_MAX, MONEY_MAX } from "../../lib/limits";
import { TAG_MAX_LENGTH, isValidTag, normalizeTag, uniqueTags } from "../../lib/tags";

const PICKER_DATE = "YYYY-MM-DD HH:mm:ss";

const money = (label: string) =>
  z
    .number({ error: `Enter a ${label}.` })
    .int(`The ${label} must be a whole HUF amount.`)
    .min(1, `The ${label} must be at least 1 HUF.`)
    .max(MONEY_MAX, `The ${label} is too large.`);

export const auctionSchema = z
  .object({
    title: z
      .string()
      .trim()
      .min(1, "Add a name.")
      .max(AUCTION_NAME_MAX, `Use at most ${AUCTION_NAME_MAX} characters.`),
    description: z
      .string()
      .trim()
      .min(1, "Add a description.")
      .max(AUCTION_DESCRIPTION_MAX, `Use at most ${AUCTION_DESCRIPTION_MAX} characters.`),
    // Checked on the whole list so the error shows on the tag field; empty entries are dropped later.
    tags: z
      .array(z.string())
      .refine(
        (tags) => tags.every((tag) => !tag.trim() || isValidTag(normalizeTag(tag))),
        `Tags can use letters, digits, spaces and hyphens, up to ${TAG_MAX_LENGTH} characters.`,
      ),
    startingPrice: money("starting price"),
    bidIncrement: money("bid increment"),
    startsAt: z
      .string({ error: "Choose a start time." })
      .refine(
        (value) => dayjs(value).isAfter(dayjs()),
        "Choose a start time in the future, so photos can be added before bidding opens.",
      ),
    endsAt: z.string({ error: "Choose an end time." }),
  })
  .refine((values) => dayjs(values.endsAt).isAfter(dayjs(values.startsAt)), {
    path: ["endsAt"],
    error: "The end time must be after the start time.",
  });

export interface AuctionFormValues {
  title: string;
  description: string;
  tags: string[];
  startingPrice: number | "";
  bidIncrement: number | "";
  startsAt: string | null;
  endsAt: string | null;
}

export function toFormValues(auction?: Auction, now = dayjs()): AuctionFormValues {
  return auction
    ? {
        title: auction.title,
        description: auction.description,
        tags: auction.tags,
        startingPrice: auction.startingPrice,
        bidIncrement: auction.bidIncrement,
        startsAt: dayjs(auction.startsAt).format(PICKER_DATE),
        endsAt: dayjs(auction.endsAt).format(PICKER_DATE),
      }
    : {
        title: "",
        description: "",
        tags: [],
        startingPrice: 1000,
        bidIncrement: 500,
        startsAt: now.add(1, "hour").startOf("minute").format(PICKER_DATE),
        endsAt: now.add(7, "day").startOf("minute").format(PICKER_DATE),
      };
}

/** Converts validated form values (local picker times) to the API payload (UTC instants). */
export function toAuctionInput(values: z.output<typeof auctionSchema>): AuctionInput {
  return {
    ...values,
    tags: uniqueTags(values.tags),
    startsAt: dayjs(values.startsAt).toISOString(),
    endsAt: dayjs(values.endsAt).toISOString(),
  };
}
