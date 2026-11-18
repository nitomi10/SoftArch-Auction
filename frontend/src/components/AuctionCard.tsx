import type { ReactNode } from "react";
import { Link } from "react-router";
import { AspectRatio, Badge, Card, Group, Image, Stack, Text, Title } from "@mantine/core";
import { IconPhoto } from "@tabler/icons-react";
import type { Auction } from "../api/types";
import { formatMoney, plural } from "../lib/format";
import { AuctionTiming } from "./AuctionTiming";
import { StatusBadge } from "./StatusBadge";
import classes from "./AuctionCard.module.css";

interface AuctionCardProps {
  auction: Auction;
  /** Optional content shown above the title, such as the viewer's bid standing. */
  extra?: ReactNode;
}

export function AuctionCard({ auction, extra }: AuctionCardProps) {
  const image = auction.images[0];
  return (
    <Card component="article" className={classes.card}>
      <Card.Section pos="relative">
        <AspectRatio ratio={4 / 3}>
          {image ? (
            <Image src={image.url} alt="" loading="lazy" width={480} height={360} />
          ) : (
            <div className={classes.placeholder}>
              <IconPhoto size={40} aria-hidden />
            </div>
          )}
        </AspectRatio>
        <StatusBadge status={auction.status} className={classes.status} />
      </Card.Section>

      <Stack gap="xs" mt="md" flex={1}>
        {extra}
        {auction.tags.length > 0 && (
          <Group gap={4}>
            {auction.tags.slice(0, 3).map((tag) => (
              <Badge key={tag} variant="default" size="sm" tt="none" fw={500}>
                {tag}
              </Badge>
            ))}
          </Group>
        )}
        <Title order={3} size="h4" lineClamp={2}>
          <Link to={`/auctions/${auction.id}`} className={classes.titleLink}>
            {auction.title}
          </Link>
        </Title>
        <Text size="sm" c="dimmed" lineClamp={3}>
          {auction.description}
        </Text>
        <Text size="sm">Offered by {auction.sellerName}</Text>
      </Stack>

      <Group justify="space-between" align="flex-end" mt="md">
        <div>
          <Text size="xs" c="dimmed">
            {auction.bidCount ? "Current bid" : "Starting price"}
          </Text>
          <Text fw={700} size="lg" className={classes.price}>
            {formatMoney(auction.currentPrice)}
          </Text>
        </div>
        <Text size="sm" c="dimmed">
          {plural(auction.bidCount, "bid")}
        </Text>
      </Group>
      <Text size="sm" c="dimmed" mt={4}>
        <AuctionTiming auction={auction} />
      </Text>
    </Card>
  );
}
