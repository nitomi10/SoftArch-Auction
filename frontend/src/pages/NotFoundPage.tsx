import { Link } from "react-router";
import { Button } from "@mantine/core";
import { IconMapQuestion } from "@tabler/icons-react";
import { EmptyState } from "../components/EmptyState";

export default function NotFoundPage() {
  return (
    <EmptyState
      title="Page not found"
      icon={<IconMapQuestion aria-hidden />}
      action={
        <Button component={Link} to="/">
          Browse auctions
        </Button>
      }
    >
      This page may have moved, but there is still plenty to discover.
    </EmptyState>
  );
}
