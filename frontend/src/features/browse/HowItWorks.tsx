import { Paper, SimpleGrid, Text, ThemeIcon, Title } from "@mantine/core";
import { IconGavel, IconSearch, IconTrophy } from "@tabler/icons-react";
import { COMMISSION_RATE } from "../../lib/pricing";

const steps = [
  {
    icon: IconSearch,
    title: "Find something",
    text: "Browse the listings, check the photos and details, and follow live prices.",
  },
  {
    icon: IconGavel,
    title: "Place your bid",
    text: `Add funds to your balance and bid. A ${COMMISSION_RATE * 100}% buyer fee is shown before you confirm.`,
  },
  {
    icon: IconTrophy,
    title: "Win and settle",
    text: "The highest bid wins when time is up. If you are outbid, your funds are released.",
  },
];

export function HowItWorks() {
  return (
    <section aria-labelledby="how-it-works">
      <Title order={2} id="how-it-works" mb="md">
        How it works
      </Title>
      <SimpleGrid cols={{ base: 1, sm: 3 }}>
        {steps.map(({ icon: Icon, title, text }) => (
          <Paper key={title}>
            <ThemeIcon variant="light" size="lg" mb="sm">
              <Icon size={20} aria-hidden />
            </ThemeIcon>
            <Title order={3} size="h5" mb={4}>
              {title}
            </Title>
            <Text size="sm" c="dimmed">
              {text}
            </Text>
          </Paper>
        ))}
      </SimpleGrid>
    </section>
  );
}
