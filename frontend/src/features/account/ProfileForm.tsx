import { Alert, Button, PasswordInput, Stack, TextInput } from "@mantine/core";
import { schemaResolver, useForm } from "@mantine/form";
import { notifications } from "@mantine/notifications";
import { isDemo } from "../../api/client";
import { useUpdateProfile } from "../../api/mutations";
import type { User } from "../../api/types";
import { QueryError } from "../../components/QueryError";
import { PASSWORD_MIN, USER_NAME_MAX } from "../../lib/limits";
import { profileSchema } from "../auth/schemas";

export function ProfileForm({ user }: { user: User }) {
  const update = useUpdateProfile();
  const form = useForm({
    initialValues: { fullName: user.fullName, email: user.email, password: "" },
    validate: schemaResolver(profileSchema, { sync: true }),
  });

  return (
    <form
      noValidate
      onSubmit={form.onSubmit((values) => {
        const { fullName, email, password } = profileSchema.parse(values);
        update.mutate(
          { fullName, email, password: password || undefined },
          {
            onSuccess: () => {
              notifications.show({ color: "forest", message: "Your profile has been saved." });
              form.setFieldValue("password", "");
              form.resetDirty();
            },
          },
        );
      })}
    >
      <Stack gap="md">
        {isDemo && (
          <Alert color="gray" p="xs">
            Demo mode: changes are stored only in this browser.
          </Alert>
        )}
        {update.isError && <QueryError error={update.error} title="Profile not saved" />}
        <TextInput
          label="Name"
          autoComplete="name"
          maxLength={USER_NAME_MAX}
          withAsterisk
          {...form.getInputProps("fullName")}
        />
        <TextInput
          label="Email"
          type="email"
          autoComplete="email"
          withAsterisk
          {...form.getInputProps("email")}
        />
        <PasswordInput
          label="New password"
          description={`Leave empty to keep your current password. At least ${PASSWORD_MIN} characters.`}
          autoComplete="new-password"
          {...form.getInputProps("password")}
        />
        <Button type="submit" loading={update.isPending} disabled={!form.isDirty()} w="fit-content">
          Save changes
        </Button>
      </Stack>
    </form>
  );
}
