import { Link } from "react-router";
import { Anchor, Group, Stack, Title } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { similarQuery } from "../../api/queries";
import type { Auction } from "../../api/types";
import { AuctionCard } from "../../components/AuctionCard";
import { AuctionGrid } from "../../components/AuctionGrid";

/** Up to three other auctions sharing a tag. Hidden when there are none. */
export function SimilarAuctions({ auction }: { auction: Auction }) {
  const similar = useQuery(similarQuery(auction));
  if (!similar.data?.length) return null;
  return (
    <Stack gap="md" component="section" aria-labelledby="similar-title">
      <Group justify="space-between" align="flex-end">
        <Title order={2} size="h3" id="similar-title">
          You might also like
        </Title>
        <Anchor component={Link} to="/" size="sm">
          All auctions
        </Anchor>
      </Group>
      <AuctionGrid>
        {similar.data.map((item) => (
          <AuctionCard key={item.id} auction={item} />
        ))}
      </AuctionGrid>
    </Stack>
  );
}
