import type { Auction } from "../api/types";
import { formatDate } from "../lib/format";

/** "Starts …" for upcoming auctions, "Ends …"/"Ended …" otherwise. */
export function AuctionTiming({
  auction,
}: {
  auction: Pick<Auction, "status" | "startsAt" | "endsAt">;
}) {
  if (auction.status === "cancelled") return <>Auction cancelled</>;
  const upcoming = auction.status === "upcoming";
  const time = upcoming ? auction.startsAt : auction.endsAt;
  return (
    <>
      {upcoming ? "Starts" : auction.status === "closed" ? "Ended" : "Ends"}{" "}
      <time dateTime={time}>{formatDate(time)}</time>
    </>
  );
}
