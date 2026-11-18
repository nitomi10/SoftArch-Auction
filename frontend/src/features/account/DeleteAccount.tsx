import { Button, Stack, Text } from "@mantine/core";
import { modals } from "@mantine/modals";
import { notifications } from "@mantine/notifications";
import { useDeleteAccount } from "../../api/mutations";
import { QueryError } from "../../components/QueryError";

export function DeleteAccount() {
  const remove = useDeleteAccount();

  const confirm = () =>
    modals.openConfirmModal({
      title: "Delete your account?",
      children: (
        <Text size="sm">
          Your upcoming auctions are deleted and your active auctions are cancelled. This cannot be
          undone.
        </Text>
      ),
      labels: { confirm: "Delete account", cancel: "Keep account" },
      confirmProps: { color: "red" },
      onConfirm: () =>
        // The error is shown inline from the mutation state; the page unmounts on success.
        remove
          .mutateAsync()
          .then(() => notifications.show({ message: "Your account has been deleted." }))
          .catch(() => undefined),
    });

  return (
    <Stack gap="sm" align="flex-start">
      <Text size="sm" c="dimmed">
        You cannot delete your account while you hold the highest bid on an active auction.
      </Text>
      {remove.isError && <QueryError error={remove.error} title="Account not deleted" />}
      <Button color="red" variant="light" onClick={confirm} loading={remove.isPending}>
        Delete account
      </Button>
    </Stack>
  );
}
