import { Link } from "react-router";
import { Avatar, Button, Menu, UnstyledButton } from "@mantine/core";
import { notifications } from "@mantine/notifications";
import { IconLogout, IconUserCircle, IconWallet } from "@tabler/icons-react";
import { useLogout } from "../api/mutations";
import { useBalance, useSession } from "../api/queries";
import { Money } from "../components/Money";
import { errorMessage } from "../lib/format";

export function AccountMenu() {
  const { user, isPending } = useSession();
  const balance = useBalance();
  const logout = useLogout();

  if (isPending) return null;
  if (!user)
    return (
      <Button component={Link} to="/login" variant="default">
        Sign in
      </Button>
    );

  const signOut = () =>
    logout
      .mutateAsync()
      .then(() => notifications.show({ message: "You have been signed out." }))
      .catch((error: unknown) =>
        notifications.show({ color: "red", message: errorMessage(error) }),
      );

  return (
    <>
      <Button
        component={Link}
        to="/finance"
        variant="light"
        leftSection={<IconWallet size={18} />}
        visibleFrom="md"
        aria-label="Available balance"
      >
        {balance.data ? <Money value={balance.data.available} /> : "Balance"}
      </Button>
      <Menu position="bottom-end" width={220}>
        <Menu.Target>
          <UnstyledButton aria-label={`Account menu for ${user.fullName}`}>
            <Avatar name={user.fullName} color="initials" />
          </UnstyledButton>
        </Menu.Target>
        <Menu.Dropdown>
          <Menu.Label>{user.email}</Menu.Label>
          <Menu.Item component={Link} to="/profile" leftSection={<IconUserCircle size={16} />}>
            Account settings
          </Menu.Item>
          <Menu.Item component={Link} to="/finance" leftSection={<IconWallet size={16} />}>
            My balance
          </Menu.Item>
          <Menu.Divider />
          <Menu.Item leftSection={<IconLogout size={16} />} onClick={signOut}>
            Sign out
          </Menu.Item>
        </Menu.Dropdown>
      </Menu>
    </>
  );
}
