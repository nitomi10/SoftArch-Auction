import { Button, NumberInput, SegmentedControl, Stack } from "@mantine/core";
import { schemaResolver, useForm } from "@mantine/form";
import { notifications } from "@mantine/notifications";
import { z } from "zod";
import { useTransfer } from "../../api/mutations";
import { QueryError } from "../../components/QueryError";
import { formatMoney } from "../../lib/format";
import { MONEY_MAX } from "../../lib/limits";

type TransferType = "deposits" | "withdrawals";

interface TransferValues {
  type: TransferType;
  amount: number | "";
}

const transferSchema = (available: number) =>
  z
    .object({
      type: z.enum(["deposits", "withdrawals"]),
      amount: z
        .number({ error: "Input is not recognized as a number. Please only use digits (0-9) in the input." })
        .int("Use a whole HUF amount.")
        .min(1, "Enter at least 1 HUF.")
        .max(MONEY_MAX, "That amount is too large."),
    })
    .refine((values) => values.type === "deposits" || values.amount <= available, {
      path: ["amount"],
      error: `You can withdraw at most ${formatMoney(available)}.`,
    });

/**
 * Basic money movement: deposits add to, withdrawals subtract from the available balance.
 * Give it `key={available}` so the withdrawal limit stays current.
 */
export function TransferForm({ available }: { available: number }) {
  const transfer = useTransfer();
  const form = useForm<TransferValues>({
    initialValues: { type: "deposits", amount: 10000 },
    validate: schemaResolver(transferSchema(available), { sync: true }),
  });
  const withdrawing = form.values.type === "withdrawals";

  return (
    <form
      noValidate
      onSubmit={form.onSubmit(({ type, amount }) => {
        if (typeof amount !== "number") return;
        transfer.mutate(
          { type, amount },
          {
            onSuccess: () => {
              notifications.show({
                color: "forest",
                message: `${formatMoney(amount)} ${type === "deposits" ? "added to" : "withdrawn from"} your balance.`,
              });
              form.reset();
            },
          },
        );
      })}
    >
      <Stack gap="md">
        <SegmentedControl
          fullWidth
          data={[
            { value: "deposits", label: "Add funds" },
            { value: "withdrawals", label: "Withdraw" },
          ]}
          {...form.getInputProps("type")}
        />
        <NumberInput
          label="Amount (HUF)"
          description={withdrawing ? `Available to withdraw: ${formatMoney(available)}` : undefined}
          min={1}
          max={withdrawing ? available : MONEY_MAX}
          withAsterisk
          {...form.getInputProps("amount")}
        />
        {transfer.isError && <QueryError error={transfer.error} title="Transfer failed" />}
        <Button
          type="submit"
          loading={transfer.isPending}
          disabled={withdrawing && available < 1}
          fullWidth
        >
          {withdrawing ? "Withdraw" : "Add funds"}
        </Button>
      </Stack>
    </form>
  );
}
