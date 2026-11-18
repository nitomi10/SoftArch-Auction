import type { ReactNode } from "react";
import { Center, Paper, Stack, Text, Title } from "@mantine/core";

interface AuthLayoutProps {
  title: string;
  description: string;
  children: ReactNode;
  footer: ReactNode;
}

export function AuthLayout({ title, description, children, footer }: AuthLayoutProps) {
  return (
    <Center py="xl">
      <Stack w="100%" maw={420} gap="lg">
        <div>
          <Title order={1} ta="center">
            {title}
          </Title>
          <Text c="dimmed" ta="center" mt={4}>
            {description}
          </Text>
        </div>
        <Paper p="xl" shadow="xs">
          {children}
        </Paper>
        <Text ta="center" size="sm">
          {footer}
        </Text>
      </Stack>
    </Center>
  );
}
