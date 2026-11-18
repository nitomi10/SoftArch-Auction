import { Link } from "react-router";
import { Anchor, Button, NumberInput, Stack, Text } from "@mantine/core";
import { schemaResolver, useForm } from "@mantine/form";
import { modals } from "@mantine/modals";
import { notifications } from "@mantine/notifications";
import { IconArrowRight } from "@tabler/icons-react";
import { z } from "zod";
import { usePlaceBid } from "../../api/mutations";
import { useBalance } from "../../api/queries";
import type { Auction } from "../../api/types";
import { errorMessage, formatMoney } from "../../lib/format";
import { MONEY_MAX } from "../../lib/limits";
import { minimumBid, reservedAmount } from "../../lib/pricing";
import { CostBreakdown } from "./CostBreakdown";

/**
 * Bid entry with a confirmation step. Give it `key={minimumBid(auction)}` so the
 * suggested amount resets when someone else raises the price.
 */
export function BidForm({ auction }: { auction: Auction }) {
  const minimum = minimumBid(auction);
  const balance = useBalance();
  const placeBid = usePlaceBid(auction.id);
  const form = useForm<{ amount: number | "" }>({
    initialValues: { amount: minimum },
    validate: schemaResolver(
      z.object({
        amount: z
          .number({ error: "Enter your bid." })
          .int("Bids are whole HUF amounts.")
          .min(minimum, `Your bid must be at least ${formatMoney(minimum)}.`)
          .max(MONEY_MAX),
      }),
      { sync: true },
    ),
  });

  const amount = typeof form.values.amount === "number" ? form.values.amount : 0;
  // A leader raising their own bid can reuse the funds already reserved for it.
  const currentHold = auction.isLeading ? reservedAmount(auction.currentPrice) : 0;
  const spendable = balance.data ? balance.data.available + currentHold : undefined;
  const affordable = spendable !== undefined && reservedAmount(amount) <= spendable;

  const review = form.onSubmit(({ amount }) => {
    if (typeof amount !== "number") return;
    if (!affordable) {
      form.setFieldError("amount", "Your available balance does not cover this bid and its fee.");
      return;
    }
    modals.openConfirmModal({
      title: "Confirm your bid",
      children: (
        <Stack gap="sm">
          <CostBreakdown amount={amount} available={balance.data?.available} />
          <Text size="sm" c="dimmed">
            The total is reserved until you are outbid or the auction ends.
            {currentHold > 0 && " Your existing reservation will be replaced."}
          </Text>
        </Stack>
      ),
      labels: { confirm: `Bid ${formatMoney(amount)}`, cancel: "Go back" },
      onConfirm: () =>
        placeBid.mutate(amount, {
          onSuccess: () =>
            notifications.show({
              color: "forest",
              message: "Bid placed. Your bid and buyer fee are now reserved.",
            }),
          onError: (error) => form.setFieldError("amount", errorMessage(error)),
        }),
    });
  });

  return (
    <form onSubmit={review} noValidate>
      <Stack gap="sm">
        <NumberInput
          label="Your bid (HUF)"
          description={`Minimum bid: ${formatMoney(minimum)}`}
          min={minimum}
          max={MONEY_MAX}
          step={auction.bidIncrement}
          size="md"
          {...form.getInputProps("amount")}
        />
        <CostBreakdown amount={amount} available={balance.data?.available} />
        {balance.data && !affordable && (
          <Text size="sm">
            <Anchor component={Link} to="/finance">
              Add funds to your balance
            </Anchor>{" "}
            to cover this bid and its fee.
          </Text>
        )}
        <Button
          type="submit"
          size="md"
          fullWidth
          loading={placeBid.isPending}
          disabled={!balance.data}
          rightSection={<IconArrowRight size={18} />}
        >
          Review your bid
        </Button>
      </Stack>
    </form>
  );
}
