import { Alert, Button, Group, Text } from "@mantine/core";
import { IconAlertCircle } from "@tabler/icons-react";
import { errorMessage } from "../lib/format";

interface QueryErrorProps {
  error: unknown;
  title?: string;
  onRetry?: () => void;
}

/** Announced error message for failed requests, with an optional retry action. */
export function QueryError({ error, title = "Something went wrong", onRetry }: QueryErrorProps) {
  return (
    <Alert color="red" title={title} icon={<IconAlertCircle />} role="alert">
      <Group justify="space-between" gap="sm">
        <Text size="sm">{errorMessage(error)}</Text>
        {onRetry && (
          <Button size="xs" variant="white" color="red" onClick={onRetry}>
            Try again
          </Button>
        )}
      </Group>
    </Alert>
  );
}
