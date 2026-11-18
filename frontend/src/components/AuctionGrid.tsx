import type { ReactNode } from "react";
import { Card, SimpleGrid, Skeleton } from "@mantine/core";

export function AuctionGrid({ children }: { children: ReactNode }) {
  return (
    <SimpleGrid cols={{ base: 1, xs: 2, md: 3 }} spacing="lg">
      {children}
    </SimpleGrid>
  );
}

export function AuctionGridSkeleton({ count = 6 }: { count?: number }) {
  return (
    <AuctionGrid>
      {Array.from({ length: count }, (_, index) => (
        <Card key={index} aria-hidden>
          <Card.Section>
            <Skeleton h={220} radius={0} />
          </Card.Section>
          <Skeleton h={14} w="40%" mt="md" />
          <Skeleton h={20} mt="sm" />
          <Skeleton h={14} mt="sm" />
          <Skeleton h={14} w="70%" mt={6} />
          <Skeleton h={24} w="50%" mt="lg" />
        </Card>
      ))}
    </AuctionGrid>
  );
}
