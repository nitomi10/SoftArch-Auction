import type { ReactNode } from "react";
import { Alert, Button, Group, Text } from "@mantine/core";
import { IconPlugConnectedX } from "@tabler/icons-react";

interface LiveUpdatesAlertProps {
  onRefresh: () => void;
  children?: ReactNode;
}

export function LiveUpdatesAlert({ onRefresh, children }: LiveUpdatesAlertProps) {
  return (
    <Alert color="yellow" icon={<IconPlugConnectedX />} role="status" mb="md">
      <Group justify="space-between" gap="sm">
        <Text size="sm">Live updates are disconnected. {children}</Text>
        <Button size="xs" variant="light" color="yellow" onClick={onRefresh}>
          Refresh now
        </Button>
      </Group>
    </Alert>
  );
}
