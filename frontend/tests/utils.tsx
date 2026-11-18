import type { ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { MantineProvider } from "@mantine/core";
import { render } from "@testing-library/react";
import type { Auction } from "../src/api/types";
import { theme } from "../src/theme";

export const auction: Auction = {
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
};

export function renderWithProviders(ui: ReactNode) {
  return render(
    <MantineProvider theme={theme} env="test">
      <MemoryRouter>{ui}</MemoryRouter>
    </MantineProvider>,
  );
}
