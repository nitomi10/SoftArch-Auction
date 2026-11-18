import { Link, useParams } from "react-router";
import { Anchor, Badge, Grid, Group, Paper, Stack, Text, Title } from "@mantine/core";
import { IconArrowLeft } from "@tabler/icons-react";
import { useQuery } from "@tanstack/react-query";
import { auctionQuery, useSession } from "../api/queries";
import { LiveUpdatesAlert } from "../components/LiveUpdatesAlert";
import { PageLoader } from "../components/PageLoader";
import { QueryError } from "../components/QueryError";
import { BidHistory } from "../features/auction/BidHistory";
import { BidPanel } from "../features/auction/BidPanel";
import { ImageGallery } from "../features/auction/ImageGallery";
import { SimilarAuctions } from "../features/auction/SimilarAuctions";
import { useLiveUpdates } from "../hooks/useLiveUpdates";

export default function AuctionDetailPage() {
  const id = Number(useParams().id);
  const { user } = useSession();
  const auction = useQuery(auctionQuery(id));
  const live = useLiveUpdates(id);

  return (
    <Stack gap="xl">
      <Anchor component={Link} to="/" size="sm">
        <Group gap={4}>
          <IconArrowLeft size={16} aria-hidden /> Back to all auctions
        </Group>
      </Anchor>

      {live.disconnected && (
        <LiveUpdatesAlert onRefresh={() => void live.refresh()}>
          Your bid is still checked by the server.
        </LiveUpdatesAlert>
      )}

      {auction.isPending ? (
        <PageLoader />
      ) : auction.isError ? (
        <QueryError error={auction.error} onRetry={() => void auction.refetch()} />
      ) : (
        <>
          <Grid gap="xl">
            <Grid.Col span={{ base: 12, md: 7 }}>
              <Stack gap="lg">
                <ImageGallery
                  key={auction.data.id}
                  images={auction.data.images}
                  name={auction.data.title}
                />
                <Paper>
                  <Title order={2} size="h4" mb="sm">
                    About this item
                  </Title>
                  <Text style={{ whiteSpace: "pre-line" }}>{auction.data.description}</Text>
                  {auction.data.tags.length > 0 && (
                    <Group gap="xs" mt="md">
                      {auction.data.tags.map((tag) => (
                        <Badge
                          key={tag}
                          component={Link}
                          to={`/?tags=${encodeURIComponent(tag)}`}
                          variant="light"
                          tt="none"
                          style={{ cursor: "pointer" }}
                        >
                          {tag}
                        </Badge>
                      ))}
                    </Group>
                  )}
                </Paper>
              </Stack>
            </Grid.Col>
            <Grid.Col span={{ base: 12, md: 5 }}>
              <BidPanel auction={auction.data} user={user} />
            </Grid.Col>
          </Grid>

          <Paper component="section" aria-labelledby="bid-history-title">
            <Group justify="space-between" mb="sm">
              <Title order={2} size="h4" id="bid-history-title">
                Bid history
              </Title>
              <Text size="sm" c="dimmed">
                Bidder identities stay private
              </Text>
            </Group>
            <BidHistory auctionId={id} />
          </Paper>

          <SimilarAuctions auction={auction.data} />
        </>
      )}
    </Stack>
  );
}
