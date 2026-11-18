import { Link } from "react-router";
import { Button, Group, Stack, Text, Title } from "@mantine/core";

export function BrowseIntro() {
  return (
    <Stack gap="sm" py={{ base: "md", sm: "xl" }} maw={680}>
      <Title order={1} fz={{ base: 32, sm: 44 }} lh={1.15}>
        Good things deserve a second story.
      </Title>
      <Text size="lg" c="dimmed">
        A simple place to buy and sell pre-loved items, one bid at a time. Prices are shown in full
        before you commit.
      </Text>
      <Group mt="xs">
        <Button component="a" href="#discover" size="md">
          Explore the auctions
        </Button>
        <Button component={Link} to="/sell" size="md" variant="default">
          Sell something
        </Button>
      </Group>
    </Stack>
  );
}
