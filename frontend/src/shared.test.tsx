import { describe, expect, it } from "vite-plus/test";
import { renderToStaticMarkup } from "react-dom/server";
import { MemoryRouter } from "react-router-dom";
import type { Auction } from "./types";
import {
  AuctionCard,
  Empty,
  ErrorBox,
  LoadState,
  minimumBid,
  money,
  Status,
  Timing,
} from "./shared";

const auction: Auction = {
  id: "chair",
  sellerId: "seller",
  sellerName: "Demo seller",
  name: "Oak & linen chair",
  description: "An honest description.",
  startingPrice: 10000,
  currentPrice: 10000,
  bidIncrement: 500,
  startsAt: "2026-10-30T12:00:00Z",
  endsAt: "2026-11-02T12:00:00Z",
  status: "active",
  tags: ["Furniture"],
  images: [],
  bidCount: 0,
  isLeading: false,
  commissionRate: 0.05,
};

describe("marketplace display", () => {
  it("formats whole HUF amounts without decimal places", () => {
    expect(money(12500).replace(/\s/g, " ")).toBe("12 500 HUF");
  });
  it("requires an increment even on the first bid", () => {
    expect(minimumBid(auction)).toBe(10500);
    expect(minimumBid({ ...auction, currentPrice: 15000, bidCount: 2 })).toBe(15500);
  });
  it("renders an accessible card with a linked name and no missing image URL", () => {
    const html = renderToStaticMarkup(
      <MemoryRouter>
        <AuctionCard auction={auction} />
      </MemoryRouter>,
    );
    expect(html).toContain('href="/auctions/chair"');
    expect(html).toContain("View Oak &amp; linen chair");
    expect(html).toContain("Starting price");
    expect(html).not.toContain('src=""');
  });
  it("distinguishes starting prices from live bids", () => {
    const html = renderToStaticMarkup(
      <MemoryRouter>
        <AuctionCard auction={{ ...auction, bidCount: 1 }} />
      </MemoryRouter>,
    );
    expect(html).toContain("Current bid");
    expect(html).toContain("1 bid");
  });
  it.each([
    ["active", "Live auction"],
    ["upcoming", "Coming soon"],
    ["closed", "Closed"],
    ["cancelled", "Cancelled"],
  ] as const)("labels %s auctions explicitly", (status, text) => {
    expect(renderToStaticMarkup(<Status auction={{ ...auction, status }} />)).toContain(text);
  });
  it("uses the opening time for upcoming auctions", () => {
    const html = renderToStaticMarkup(<Timing auction={{ ...auction, status: "upcoming" }} />);
    expect(html).toContain("Starts");
    expect(html).toContain(auction.startsAt);
    expect(html).not.toContain(auction.endsAt);
  });
  it("does not imply that cancelled auctions will still close later", () => {
    expect(renderToStaticMarkup(<Timing auction={{ ...auction, status: "cancelled" }} />)).toBe(
      "Auction cancelled",
    );
  });
});

describe("loading and error states", () => {
  it("makes errors screen-reader announcements and escapes server text", () => {
    expect(renderToStaticMarkup(<ErrorBox error="<script>Bad request</script>" />)).toContain(
      'role="alert"',
    );
    expect(renderToStaticMarkup(<ErrorBox error="<script>Bad request</script>" />)).not.toContain(
      "<script>",
    );
    expect(renderToStaticMarkup(<ErrorBox error="" />)).toBe("");
  });
  it("does not display successful content while loading or failing", () => {
    const loading = renderToStaticMarkup(
      <LoadState loading error="" retry={() => {}}>
        Secret content
      </LoadState>,
    );
    expect(loading).toContain('role="status"');
    expect(loading).not.toContain("Secret content");
    const failed = renderToStaticMarkup(
      <LoadState loading={false} error="Connection failed" retry={() => {}}>
        Secret content
      </LoadState>,
    );
    expect(failed).toContain("Try again");
    expect(failed).not.toContain("Secret content");
  });
  it("explains empty results instead of showing an empty page", () => {
    expect(renderToStaticMarkup(<Empty title="No finds">Try another search.</Empty>)).toContain(
      "Try another search.",
    );
  });
});
