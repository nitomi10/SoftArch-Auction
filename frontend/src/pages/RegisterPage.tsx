import { Link, Navigate, useNavigate } from "react-router";
import { Alert, Anchor, Button, PasswordInput, Stack, TextInput } from "@mantine/core";
import { schemaResolver, useForm } from "@mantine/form";
import { notifications } from "@mantine/notifications";
import { isDemo } from "../api/client";
import { loginPath } from "../auth";
import { useRegister } from "../api/mutations";
import { useSession } from "../api/queries";
import { QueryError } from "../components/QueryError";
import { AuthLayout } from "../features/auth/AuthLayout";
import { registerSchema } from "../features/auth/schemas";
import { useRedirectTarget } from "../features/auth/useRedirectTarget";
import { PASSWORD_MIN, USER_NAME_MAX } from "../lib/limits";

export default function RegisterPage() {
  const navigate = useNavigate();
  const from = useRedirectTarget();
  const { user } = useSession();
  const register = useRegister();
  const form = useForm({
    initialValues: { fullName: "", email: "", password: "" },
    validate: schemaResolver(registerSchema, { sync: true }),
  });

  if (user && !register.isPending) return <Navigate to={from} replace />;

  return (
    <AuthLayout
      title="Create your account"
      description="Bid on items, sell your own and keep track of your balance."
      footer={
        <>
          Already have an account?{" "}
          <Anchor component={Link} to={loginPath(from)}>
            Sign in
          </Anchor>
        </>
      }
    >
      <form
        noValidate
        onSubmit={form.onSubmit((values) =>
          register.mutate(registerSchema.parse(values), {
            onSuccess: () => {
              notifications.show({
                color: "forest",
                message: "Your account is ready. Add funds to start bidding.",
              });
              void navigate(from, { replace: true });
            },
          }),
        )}
      >
        <Stack gap="md">
          {isDemo && (
            <Alert color="gray" p="xs">
              Demo mode: accounts are stored only in this browser.
            </Alert>
          )}
          {register.isError && (
            <QueryError error={register.error} title="Could not create the account" />
          )}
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
            label="Password"
            description={`At least ${PASSWORD_MIN} characters`}
            autoComplete="new-password"
            withAsterisk
            {...form.getInputProps("password")}
          />
          <Button type="submit" size="md" loading={register.isPending} fullWidth>
            Create account
          </Button>
        </Stack>
      </form>
    </AuthLayout>
  );
}
