import { Link, useNavigate } from "react-router";
import { Button, Stack, Text } from "@mantine/core";
import { modals } from "@mantine/modals";
import { notifications } from "@mantine/notifications";
import { useAuctionAction } from "../../api/mutations";
import type { Auction } from "../../api/types";
import { errorMessage } from "../../lib/format";

type Action = "cancel" | "close" | "delete";

const copy: Record<Action, { title: string; body: string; confirm: string; done: string }> = {
  close: {
    title: "Close this auction now?",
    body: "The current highest bid wins and the auction is settled. This cannot be undone.",
    confirm: "Close auction",
    done: "Auction closed.",
  },
  cancel: {
    title: "Cancel this auction?",
    body: "No one wins and any reserved bid is returned to its bidder. This cannot be undone.",
    confirm: "Cancel auction",
    done: "Auction cancelled. Reserved funds have been released.",
  },
  delete: {
    title: "Delete this auction?",
    body: "The listing and its photos are removed permanently.",
    confirm: "Delete auction",
    done: "Auction deleted.",
  },
};

/** Seller controls: edit/delete before the start, close/cancel while live. */
export function OwnerActions({ auction }: { auction: Auction }) {
  const action = useAuctionAction(auction.id);
  const navigate = useNavigate();

  const confirm = (kind: Action) =>
    modals.openConfirmModal({
      title: copy[kind].title,
      children: <Text size="sm">{copy[kind].body}</Text>,
      labels: { confirm: copy[kind].confirm, cancel: "Keep auction" },
      confirmProps: { color: kind === "close" ? undefined : "red" },
      onConfirm: () =>
        action.mutate(kind, {
          onSuccess: () => {
            notifications.show({ message: copy[kind].done });
            if (kind === "delete") void navigate("/my-auctions", { replace: true });
          },
          onError: (error) => notifications.show({ color: "red", message: errorMessage(error) }),
        }),
    });

  if (auction.status === "upcoming")
    return (
      <Stack gap="xs">
        <Button component={Link} to={`/auctions/${auction.id}/edit`} variant="default" fullWidth>
          Edit auction
        </Button>
        <Button
          color="red"
          variant="subtle"
          loading={action.isPending}
          onClick={() => confirm("delete")}
        >
          Delete auction
        </Button>
      </Stack>
    );

  if (auction.status === "active")
    return (
      <Stack gap="xs">
        <Button fullWidth loading={action.isPending} onClick={() => confirm("close")}>
          Close auction and settle
        </Button>
        <Button
          color="red"
          variant="subtle"
          disabled={action.isPending}
          onClick={() => confirm("cancel")}
        >
          Cancel and refund bidder
        </Button>
      </Stack>
    );

  return null;
}
