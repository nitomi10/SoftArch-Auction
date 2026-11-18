import { Divider, Group, Stack, Text } from "@mantine/core";
import { formatMoney } from "../../lib/format";
import { buyerFee, COMMISSION_RATE, reservedAmount } from "../../lib/pricing";

interface CostBreakdownProps {
  amount: number;
  available?: number;
}

/** Bid, platform buyer fee and the total that will be reserved from the balance. */
export function CostBreakdown({ amount, available }: CostBreakdownProps) {
  const rows = [
    { label: "Your bid", value: amount },
    { label: `Buyer fee (${COMMISSION_RATE * 100}%)`, value: buyerFee(amount) },
  ];
  return (
    <Stack gap={6} style={{ fontVariantNumeric: "tabular-nums" }}>
      {rows.map((row) => (
        <Group key={row.label} justify="space-between">
          <Text size="sm" c="dimmed">
            {row.label}
          </Text>
          <Text size="sm">{formatMoney(row.value)}</Text>
        </Group>
      ))}
      <Divider />
      <Group justify="space-between">
        <Text size="sm" fw={700}>
          Total reserved
        </Text>
        <Text size="sm" fw={700}>
          {formatMoney(reservedAmount(amount))}
        </Text>
      </Group>
      {available !== undefined && (
        <Group justify="space-between">
          <Text size="sm" c="dimmed">
            Available balance
          </Text>
          <Text size="sm">{formatMoney(available)}</Text>
        </Group>
      )}
    </Stack>
  );
}
