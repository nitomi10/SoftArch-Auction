import { Link, Navigate, useNavigate } from "react-router";
import { Alert, Anchor, Button, PasswordInput, Stack, TextInput } from "@mantine/core";
import { schemaResolver, useForm } from "@mantine/form";
import { notifications } from "@mantine/notifications";
import { isDemo } from "../api/client";
import { loginPath } from "../auth";
import { useLogin } from "../api/mutations";
import { useSession } from "../api/queries";
import { QueryError } from "../components/QueryError";
import { AuthLayout } from "../features/auth/AuthLayout";
import { loginSchema } from "../features/auth/schemas";
import { useRedirectTarget } from "../features/auth/useRedirectTarget";

export default function LoginPage() {
  const navigate = useNavigate();
  const from = useRedirectTarget();
  const { user } = useSession();
  const login = useLogin();
  const form = useForm({
    initialValues: isDemo
      ? { email: "demo@example.com", password: "demo1234" }
      : { email: "", password: "" },
    validate: schemaResolver(loginSchema, { sync: true }),
  });

  if (user && !login.isPending) return <Navigate to={from} replace />;

  return (
    <AuthLayout
      title="Welcome back"
      description="Sign in to bid, sell and manage your balance."
      footer={
        <>
          New here?{" "}
          <Anchor component={Link} to={loginPath(from, "/register")}>
            Create an account
          </Anchor>
        </>
      }
    >
      <form
        noValidate
        onSubmit={form.onSubmit((values) =>
          login.mutate(values, {
            onSuccess: () => {
              notifications.show({ color: "forest", message: "Welcome back." });
              void navigate(from, { replace: true });
            },
          }),
        )}
      >
        <Stack gap="md">
          {isDemo && (
            <Alert color="gray" p="xs">
              Demo mode: the sample account is filled in for you.
            </Alert>
          )}
          {login.isError && <QueryError error={login.error} title="Could not sign in" />}
          <TextInput
            label="Email"
            type="email"
            autoComplete="email"
            withAsterisk
            {...form.getInputProps("email")}
          />
          <PasswordInput
            label="Password"
            autoComplete="current-password"
            withAsterisk
            {...form.getInputProps("password")}
          />
          <Button type="submit" size="md" loading={login.isPending} fullWidth>
            Sign in
          </Button>
        </Stack>
      </form>
    </AuthLayout>
  );
}
