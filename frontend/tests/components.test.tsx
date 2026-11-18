// @vitest-environment jsdom
import { describe, expect, it, vi } from "vite-plus/test";
import { screen } from "@testing-library/react";
import { AuctionCard } from "../src/components/AuctionCard";
import { AuctionTiming } from "../src/components/AuctionTiming";
import { EmptyState } from "../src/components/EmptyState";
import { QueryError } from "../src/components/QueryError";
import { StatusBadge } from "../src/components/StatusBadge";
import { auction, renderWithProviders } from "./utils";

describe("AuctionCard", () => {
  it("links the whole card through its title and avoids empty image sources", () => {
    const { container } = renderWithProviders(<AuctionCard auction={auction} />);
    const link = screen.getByRole("link", { name: /Oak & linen chair/ });
    expect(link.getAttribute("href")).toBe("/auctions/chair");
    expect(screen.getAllByRole("link")).toHaveLength(1);
    expect(screen.getByText("Starting price")).toBeTruthy();
    expect(container.querySelector('img[src=""]')).toBeNull();
  });

  it("distinguishes starting prices from live bids", () => {
    renderWithProviders(<AuctionCard auction={{ ...auction, bidCount: 1 }} />);
    expect(screen.getByText("Current bid")).toBeTruthy();
    expect(screen.getByText("1 bid")).toBeTruthy();
  });
});

describe("StatusBadge", () => {
  it.each([
    ["active", "Live"],
    ["upcoming", "Coming soon"],
    ["closed", "Closed"],
    ["cancelled", "Cancelled"],
  ] as const)("labels %s auctions explicitly", (status, text) => {
    renderWithProviders(<StatusBadge status={status} />);
    expect(screen.getByText(text)).toBeTruthy();
  });
});

describe("AuctionTiming", () => {
  it("uses the opening time for upcoming auctions", () => {
    renderWithProviders(<AuctionTiming auction={{ ...auction, status: "upcoming" }} />);
    expect(document.querySelector(`time[datetime="${auction.startsAt}"]`)).toBeTruthy();
    expect(document.querySelector(`time[datetime="${auction.endsAt}"]`)).toBeNull();
  });

  it("does not imply that cancelled auctions will still close later", () => {
    renderWithProviders(<AuctionTiming auction={{ ...auction, status: "cancelled" }} />);
    expect(screen.getByText("Auction cancelled")).toBeTruthy();
    expect(document.querySelector("time")).toBeNull();
  });
});

describe("feedback states", () => {
  it("announces errors, escapes server text and offers a retry", () => {
    const onRetry = vi.fn();
    const { container } = renderWithProviders(
      <QueryError error={new Error("<script>Bad request</script>")} onRetry={onRetry} />,
    );
    expect(screen.getByRole("alert").textContent).toContain("<script>Bad request</script>");
    expect(container.querySelector("script")).toBeNull();
    screen.getByRole("button", { name: "Try again" }).click();
    expect(onRetry).toHaveBeenCalledOnce();
  });

  it("explains empty results instead of showing an empty page", () => {
    renderWithProviders(<EmptyState title="No finds">Try another search.</EmptyState>);
    expect(screen.getByRole("heading", { name: "No finds" })).toBeTruthy();
    expect(screen.getByText("Try another search.")).toBeTruthy();
  });
});
