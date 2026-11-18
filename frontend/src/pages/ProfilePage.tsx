import { Button, Paper, Stack, Title } from "@mantine/core";
import { notifications } from "@mantine/notifications";
import { IconLogout } from "@tabler/icons-react";
import { useLogout } from "../api/mutations";
import { useSession } from "../api/queries";
import { PageHeader } from "../components/PageHeader";
import { QueryError } from "../components/QueryError";
import { DeleteAccount } from "../features/account/DeleteAccount";
import { ProfileForm } from "../features/account/ProfileForm";

export default function ProfilePage() {
  const { user } = useSession();
  const logout = useLogout();
  // The route loader guarantees a user; this only narrows the type.
  if (!user) return null;

  return (
    <Stack gap="lg" maw={640}>
      <PageHeader
        title="Account settings"
        description="Update your details or sign out."
        actions={
          <Button
            variant="default"
            leftSection={<IconLogout size={18} />}
            loading={logout.isPending}
            onClick={() =>
              logout
                .mutateAsync()
                .then(() => notifications.show({ message: "You have been signed out." }))
                .catch(() => undefined)
            }
          >
            Sign out
          </Button>
        }
      />
      {logout.isError && <QueryError error={logout.error} title="Could not sign out" />}
      <Paper component="section" aria-labelledby="profile-title">
        <Title order={2} size="h4" id="profile-title" mb="md">
          Your details
        </Title>
        <ProfileForm key={user.id} user={user} />
      </Paper>
      <Paper
        component="section"
        aria-labelledby="danger-title"
        style={{ borderColor: "var(--mantine-color-red-outline)" }}
      >
        <Title order={2} size="h4" id="danger-title" mb="xs">
          Delete account
        </Title>
        <DeleteAccount />
      </Paper>
    </Stack>
  );
}
