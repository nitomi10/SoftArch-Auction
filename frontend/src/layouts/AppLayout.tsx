import { Link, NavLink, Outlet, ScrollRestoration, useLocation } from "react-router";
import {
  Alert,
  AppShell,
  Burger,
  Button,
  Container,
  Group,
  NavLink as MantineNavLink,
  Stack,
  Text,
} from "@mantine/core";
import { useDisclosure } from "@mantine/hooks";
import { IconFlask, IconGavel, IconPlus } from "@tabler/icons-react";
import { isDemo } from "../api/client";
import { useSession } from "../api/queries";
import { ColorSchemeToggle } from "../components/ColorSchemeToggle";
import { QueryError } from "../components/QueryError";
import { AccountMenu } from "./AccountMenu";
import classes from "./AppLayout.module.css";

const navigation = [
  { to: "/", label: "Discover" },
  { to: "/my-auctions", label: "My auctions" },
  { to: "/finance", label: "My balance" },
];

export function AppLayout() {
  const [menuOpened, menu] = useDisclosure(false);
  const session = useSession();
  const { pathname } = useLocation();

  return (
    <AppShell
      header={{ height: 64 }}
      navbar={{ width: 280, breakpoint: "sm", collapsed: { desktop: true, mobile: !menuOpened } }}
      padding={0}
    >
      <a href="#main" className={classes.skipLink}>
        Skip to content
      </a>
      <ScrollRestoration />

      <AppShell.Header>
        <Container h="100%">
          <Group h="100%" justify="space-between" wrap="nowrap">
            <Group gap="lg" wrap="nowrap">
              <Burger
                opened={menuOpened}
                onClick={menu.toggle}
                hiddenFrom="sm"
                size="sm"
                aria-label="Toggle navigation"
                aria-expanded={menuOpened}
                aria-controls="mobile-navigation"
              />
              <Link to="/" className={classes.brand} aria-label="Auction House home">
                <IconGavel aria-hidden />
                Auction House
              </Link>
              <Group component="nav" gap={4} visibleFrom="sm" aria-label="Main navigation">
                {navigation.map((item) => (
                  <NavLink key={item.to} to={item.to} end className={classes.navLink}>
                    {item.label}
                  </NavLink>
                ))}
              </Group>
            </Group>
            <Group gap="sm" wrap="nowrap">
              <ColorSchemeToggle />
              <AccountMenu />
              <Button
                component={Link}
                to="/sell"
                leftSection={<IconPlus size={18} />}
                visibleFrom="xs"
              >
                Sell an item
              </Button>
            </Group>
          </Group>
        </Container>
      </AppShell.Header>

      <AppShell.Navbar
        id="mobile-navigation"
        p="md"
        component="nav"
        aria-label="Main navigation"
        hiddenFrom="sm"
        inert={!menuOpened}
      >
        {[...navigation, { to: "/sell", label: "Sell an item" }].map((item) => (
          <MantineNavLink
            key={item.to}
            component={Link}
            to={item.to}
            label={item.label}
            active={pathname === item.to}
            onClick={menu.close}
          />
        ))}
      </AppShell.Navbar>

      <AppShell.Main id="main" tabIndex={-1} className={classes.main}>
        <Container w="100%" py="xl">
          <Stack gap="md" mb={isDemo || session.isError ? "lg" : 0}>
            {isDemo && (
              <Alert variant="light" color="yellow" icon={<IconFlask />} p="xs">
                Demo mode: listings and balances are saved in this browser, not on a server.
              </Alert>
            )}
            {session.isError && (
              <QueryError
                title="Could not reach Auction House"
                error={session.error}
                onRetry={() => void session.refetch()}
              />
            )}
          </Stack>
          <Outlet />
        </Container>

        <footer className={classes.footer}>
          <Container py="lg">
            <Group justify="space-between" gap="md">
              <Text size="sm" fw={600}>
                Auction House
              </Text>
              <Text size="sm" c="dimmed">
                All prices in Hungarian forint (HUF). No real payment processing.
              </Text>
            </Group>
          </Container>
        </footer>
      </AppShell.Main>
    </AppShell>
  );
}
