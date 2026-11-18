import { Skeleton, Table } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { bidsQuery } from "../../api/queries";
import { EmptyState } from "../../components/EmptyState";
import { Money } from "../../components/Money";
import { QueryError } from "../../components/QueryError";
import { formatDate } from "../../lib/format";

/** Anonymous bid history, newest first. */
export function BidHistory({ auctionId }: { auctionId: number }) {
  const bids = useQuery({
    ...bidsQuery(auctionId),
    select: (items) => items.toSorted((a, b) => Date.parse(b.time) - Date.parse(a.time)),
  });

  if (bids.isPending) return <Skeleton h={120} />;
  if (bids.isError) return <QueryError error={bids.error} onRetry={() => void bids.refetch()} />;
  if (bids.data.length === 0)
    return <EmptyState title="No bids yet">Be the first to make an offer.</EmptyState>;

  return (
    <Table.ScrollContainer minWidth={420}>
      <Table>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>Bidder</Table.Th>
            <Table.Th>Time</Table.Th>
            <Table.Th ta="right">Amount</Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {bids.data.map((bid) => (
            <Table.Tr key={bid.id} fw={bid.isMine ? 600 : undefined}>
              <Table.Td>{bid.isMine ? "You" : "Anonymous bidder"}</Table.Td>
              <Table.Td>
                <time dateTime={bid.time}>{formatDate(bid.time)}</time>
              </Table.Td>
              <Table.Td ta="right">
                <Money value={bid.amount} />
              </Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>
    </Table.ScrollContainer>
  );
}
