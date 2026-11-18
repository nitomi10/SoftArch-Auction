import { Group, Paper, Table, Text, Title, ActionIcon, Tooltip, Skeleton } from "@mantine/core";
import { IconRefresh } from "@tabler/icons-react";
import { useQuery } from "@tanstack/react-query";
import { transactionsQuery } from "../../api/queries";
import { EmptyState } from "../../components/EmptyState";
import { Money } from "../../components/Money";
import { QueryError } from "../../components/QueryError";
import { formatDate } from "../../lib/format";

export function TransactionsTable() {
  const transactions = useQuery(transactionsQuery);

  return (
    <Paper component="section" aria-labelledby="transactions-title">
      <Group justify="space-between" mb="sm">
        <Title order={2} size="h4" id="transactions-title">
          Transactions
        </Title>
        <Tooltip label="Refresh">
          <ActionIcon
            variant="subtle"
            color="gray"
            onClick={() => void transactions.refetch()}
            loading={transactions.isFetching}
            aria-label="Refresh transactions"
          >
            <IconRefresh size={18} />
          </ActionIcon>
        </Tooltip>
      </Group>
      {transactions.isPending ? (
        <Skeleton h={160} />
      ) : transactions.isError ? (
        <QueryError error={transactions.error} onRetry={() => void transactions.refetch()} />
      ) : !transactions.data.length ? (
        <EmptyState title="No transactions yet">
          Deposits, withdrawals and auction payments will be listed here.
        </EmptyState>
      ) : (
        <Table.ScrollContainer minWidth={480}>
          <Table striped highlightOnHover verticalSpacing="sm">
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Description</Table.Th>
                <Table.Th>Date</Table.Th>
                <Table.Th ta="right">Amount</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {transactions.data.map((item) => (
                <Table.Tr key={item.id}>
                  <Table.Td>{item.description}</Table.Td>
                  <Table.Td>
                    <Text size="sm" c="dimmed">
                      {formatDate(item.time)}
                    </Text>
                  </Table.Td>
                  <Table.Td ta="right">
                    <Text span fw={600} c={item.amount > 0 ? "forest" : undefined}>
                      {item.amount > 0 && "+"}
                      <Money value={item.amount} />
                    </Text>
                  </Table.Td>
                </Table.Tr>
              ))}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      )}
    </Paper>
  );
}
