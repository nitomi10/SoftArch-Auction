import { isRouteErrorResponse, useRouteError } from "react-router";
import { Button, Container, Group } from "@mantine/core";
import { QueryError } from "../components/QueryError";
import NotFoundPage from "./NotFoundPage";

/** Catches render errors and failed lazy page loads (for example after a redeploy). */
export function RouteErrorPage() {
  const error = useRouteError();
  if (isRouteErrorResponse(error) && error.status === 404) return <NotFoundPage />;
  return (
    <Container size="sm" py="xl">
      <QueryError title="This page could not be displayed" error={error} />
      <Group mt="md">
        <Button onClick={() => window.location.reload()}>Reload the page</Button>
        <Button variant="default" component="a" href="/">
          Go to the home page
        </Button>
      </Group>
    </Container>
  );
}
