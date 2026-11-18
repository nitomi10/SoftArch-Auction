import {
  Grid,
  Group,
  Paper,
  SimpleGrid,
  Skeleton,
  Stack,
  Text,
  ThemeIcon,
  Title,
} from "@mantine/core";
import { IconLock, IconWallet } from "@tabler/icons-react";
import { useBalance } from "../api/queries";
import { Money } from "../components/Money";
import { PageHeader } from "../components/PageHeader";
import { QueryError } from "../components/QueryError";
import { TransactionsTable } from "../features/account/TransactionsTable";
import { TransferForm } from "../features/account/TransferForm";
import { COMMISSION_RATE } from "../lib/pricing";

export default function BalancePage() {
  const balance = useBalance();

  return (
    <>
      <PageHeader
        title="My balance"
        description="Add funds before bidding and withdraw what you do not need."
      />
      {balance.isError ? (
        <QueryError error={balance.error} onRetry={() => void balance.refetch()} />
      ) : (
        <Stack gap="xl">
          <Grid gap="lg">
            <Grid.Col span={{ base: 12, md: 7 }}>
              <Stack gap="lg">
                <SimpleGrid cols={{ base: 1, xs: 2 }} spacing="lg">
                  {[
                    {
                      label: "Available",
                      value: balance.data?.available,
                      icon: <IconWallet aria-hidden />,
                    },
                    {
                      label: "Reserved for bids",
                      value: balance.data?.locked,
                      icon: <IconLock aria-hidden />,
                    },
                  ].map((stat) => (
                    <Paper key={stat.label}>
                      <Group justify="space-between" align="flex-start">
                        <div>
                          <Text size="sm" c="dimmed">
                            {stat.label}
                          </Text>
                          {stat.value === undefined ? (
                            <Skeleton h={32} w={140} mt={4} />
                          ) : (
                            <Money value={stat.value} fz={28} fw={700} />
                          )}
                        </div>
                        <ThemeIcon variant="light" size="lg">
                          {stat.icon}
                        </ThemeIcon>
                      </Group>
                    </Paper>
                  ))}
                </SimpleGrid>
                <Paper bg="var(--mantine-color-default-hover)" withBorder={false}>
                  <Title order={2} size="h5" mb={4}>
                    How reservations work
                  </Title>
                  <Text size="sm" c="dimmed">
                    When you bid, the bid plus the {COMMISSION_RATE * 100}% buyer fee is reserved
                    from your available balance. It is released if you are outbid or the auction is
                    cancelled, and paid to the seller if you win.
                  </Text>
                </Paper>
              </Stack>
            </Grid.Col>
            <Grid.Col span={{ base: 12, md: 5 }}>
              <Paper component="section" aria-labelledby="transfer-title">
                <Title order={2} size="h4" id="transfer-title" mb="md">
                  Move money
                </Title>
                {balance.data ? (
                  <TransferForm key={balance.data.available} available={balance.data.available} />
                ) : (
                  <Skeleton h={180} />
                )}
              </Paper>
            </Grid.Col>
          </Grid>
          <TransactionsTable />
        </Stack>
      )}
    </>
  );
}
