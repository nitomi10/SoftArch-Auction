import { Link, useSearchParams } from "react-router";
import { Badge, Button, Stack, Tabs } from "@mantine/core";
import { IconGavel, IconPlus, IconTag } from "@tabler/icons-react";
import { useQuery } from "@tanstack/react-query";
import { myAuctionsQuery } from "../api/queries";
import type { Auction } from "../api/types";
import { AuctionCard } from "../components/AuctionCard";
import { AuctionGrid, AuctionGridSkeleton } from "../components/AuctionGrid";
import { EmptyState } from "../components/EmptyState";
import { PageHeader } from "../components/PageHeader";
import { QueryError } from "../components/QueryError";

type Tab = "selling" | "bids";

function standing(auction: Auction) {
  if (auction.isLeading) {
    if (auction.status === "closed") return { label: "You won", color: "forest" };
    if (auction.status === "cancelled")
      return { label: "Cancelled · funds released", color: "gray" };
    return { label: "You're leading", color: "forest" };
  }
  if (auction.status === "active") return { label: "You've been outbid", color: "orange" };
  return { label: "Bidding ended", color: "gray" };
}

function AuctionList({ tab }: { tab: Tab }) {
  const auctions = useQuery(myAuctionsQuery(tab));

  if (auctions.isPending) return <AuctionGridSkeleton count={3} />;
  if (auctions.isError)
    return <QueryError error={auctions.error} onRetry={() => void auctions.refetch()} />;
  if (!auctions.data.length)
    return tab === "selling" ? (
      <EmptyState
        title="You are not selling anything yet"
        icon={<IconTag aria-hidden />}
        action={
          <Button component={Link} to="/sell">
            Create an auction
          </Button>
        }
      >
        List an item with photos, a starting price and a schedule.
      </EmptyState>
    ) : (
      <EmptyState
        title="You have not placed any bids yet"
        icon={<IconGavel aria-hidden />}
        action={
          <Button component={Link} to="/?status=active">
            Browse live auctions
          </Button>
        }
      >
        Auctions you bid on appear here, together with whether you are still leading.
      </EmptyState>
    );

  return (
    <AuctionGrid>
      {auctions.data.map((auction) => {
        const badge = tab === "bids" ? standing(auction) : null;
        return (
          <AuctionCard
            key={auction.id}
            auction={auction}
            extra={
              badge && (
                <Badge color={badge.color} variant="light">
                  {badge.label}
                </Badge>
              )
            }
          />
        );
      })}
    </AuctionGrid>
  );
}

export default function MyAuctionsPage() {
  const [params, setParams] = useSearchParams();
  const tab: Tab = params.get("tab") === "bids" ? "bids" : "selling";

  return (
    <Stack gap={0}>
      <PageHeader
        title="My auctions"
        description="Keep track of what you sell and what you bid on."
        actions={
          <Button component={Link} to="/sell" leftSection={<IconPlus size={18} />}>
            Create an auction
          </Button>
        }
      />
      <Tabs
        value={tab}
        onChange={(value) => setParams(value === "bids" ? { tab: "bids" } : {}, { replace: true })}
        keepMounted={false}
      >
        <Tabs.List mb="lg">
          <Tabs.Tab value="selling" leftSection={<IconTag size={16} />}>
            I'm selling
          </Tabs.Tab>
          <Tabs.Tab value="bids" leftSection={<IconGavel size={16} />}>
            I've bid on
          </Tabs.Tab>
        </Tabs.List>
        <Tabs.Panel value="selling">
          <AuctionList tab="selling" />
        </Tabs.Panel>
        <Tabs.Panel value="bids">
          <AuctionList tab="bids" />
        </Tabs.Panel>
      </Tabs>
    </Stack>
  );
}
