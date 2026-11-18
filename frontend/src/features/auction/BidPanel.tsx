import { Link, useLocation } from "react-router";
import { Alert, Button, Card, Divider, Group, SimpleGrid, Stack, Text, Title } from "@mantine/core";
import { IconCircleCheck, IconClock, IconInfoCircle } from "@tabler/icons-react";
import { loginPath } from "../../auth";
import type { Auction, User } from "../../api/types";
import { AuctionTiming } from "../../components/AuctionTiming";
import { Money } from "../../components/Money";
import { StatusBadge } from "../../components/StatusBadge";
import { formatDate, plural } from "../../lib/format";
import { COMMISSION_RATE, minimumBid } from "../../lib/pricing";
import { BidForm } from "./BidForm";
import { OwnerActions } from "./OwnerActions";

const leadingMessage = {
  active: "You're the highest bidder.",
  closed: "You won this auction.",
  cancelled: "This auction was cancelled. Your reserved funds were released.",
  upcoming: null,
} as const;

function statusNotice(auction: Auction) {
  if (auction.status === "upcoming")
    return `Bidding opens on ${formatDate(auction.startsAt)}. Come back then to make your offer.`;
  if (auction.status === "cancelled") return "This auction was cancelled. No payment is due.";
  if (auction.status === "closed")
    return auction.bidCount
      ? "Bidding has ended. The highest bidder wins."
      : "This auction ended without any bids.";
  return null;
}

export function BidPanel({ auction, user }: { auction: Auction; user: User | null }) {
  const { pathname } = useLocation();
  const isOwner = user?.id === auction.sellerId;
  const leading = auction.isLeading ? leadingMessage[auction.status] : null;
  const notice = statusNotice(auction);

  return (
    <Stack gap="md">
      <div>
        <StatusBadge status={auction.status} mb="xs" />
        <Title order={1} size="h2">
          {auction.title}
        </Title>
        <Text c="dimmed" mt={4}>
          Offered by <strong>{auction.sellerName}</strong>
          {isOwner && " (you)"}
        </Text>
      </div>

      <Card>
        <Stack gap="md">
          <div>
            <Text size="sm" c="dimmed">
              {auction.bidCount ? "Current highest bid" : "Starting price"}
            </Text>
            <Money value={auction.currentPrice} fz={32} fw={700} />
            <Text size="sm" c="dimmed">
              {plural(auction.bidCount, "bid")} · <Money value={auction.bidIncrement} /> minimum
              increment
            </Text>
          </div>
          <Group gap="xs" c="dimmed">
            <IconClock size={18} aria-hidden />
            <Text size="sm">
              <AuctionTiming auction={auction} />
            </Text>
          </Group>

          {leading && (
            <Alert color="forest" icon={<IconCircleCheck />} p="xs">
              {leading}
            </Alert>
          )}

          {auction.status === "active" &&
            !isOwner &&
            (user ? (
              <BidForm key={minimumBid(auction)} auction={auction} />
            ) : (
              <Button component={Link} to={loginPath(pathname)} size="md" fullWidth>
                Sign in to place a bid
              </Button>
            ))}

          {notice && (
            <Alert color="gray" icon={<IconInfoCircle />} p="xs">
              {notice}
            </Alert>
          )}

          {isOwner && (auction.status === "upcoming" || auction.status === "active") && (
            <>
              <Divider label="Your listing" labelPosition="left" />
              <OwnerActions auction={auction} />
            </>
          )}
        </Stack>
      </Card>

      <Text size="sm" c="dimmed">
        Buyers pay a {COMMISSION_RATE * 100}% platform fee on top of the winning bid. The full
        amount is shown before you confirm.
      </Text>

      <SimpleGrid cols={3} spacing="sm">
        {[
          { label: "Starts", value: formatDate(auction.startsAt) },
          { label: "Ends", value: formatDate(auction.endsAt) },
          { label: "Starting price", value: <Money value={auction.startingPrice} /> },
        ].map((fact) => (
          <div key={fact.label}>
            <Text size="xs" c="dimmed">
              {fact.label}
            </Text>
            <Text size="sm" fw={600}>
              {fact.value}
            </Text>
          </div>
        ))}
      </SimpleGrid>
    </Stack>
  );
}
