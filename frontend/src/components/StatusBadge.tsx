import { Badge, type BadgeProps } from "@mantine/core";
import type { AuctionStatus } from "../api/types";

const statusDisplay: Record<AuctionStatus, { label: string; color: string }> = {
  active: { label: "Live", color: "forest" },
  upcoming: { label: "Coming soon", color: "blue" },
  closed: { label: "Closed", color: "gray" },
  cancelled: { label: "Cancelled", color: "red" },
};

export function StatusBadge({ status, ...props }: { status: AuctionStatus } & BadgeProps) {
  const { label, color } = statusDisplay[status];
  return (
    <Badge color={color} variant={status === "active" ? "filled" : "light"} {...props}>
      {label}
    </Badge>
  );
}
