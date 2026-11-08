import { redirect, type LoaderFunctionArgs } from "react-router";
import { sessionQuery } from "./api/queries";
import { queryClient } from "./queryClient";

/** Link to sign-in that returns to `path` afterwards. */
export const loginPath = (path: string, page: "/login" | "/register" = "/login") =>
  path === "/" ? page : `${page}?${new URLSearchParams({ from: path })}`;

/**
 * Loader for protected routes. Loaders run on navigation only, so signing out
 * on a protected page does not race the redirect home with a redirect to sign-in.
 */
export async function requireAuth({ request }: LoaderFunctionArgs) {
  // If the server is unreachable, let the page render; the layout shows the error.
  const user = await queryClient.ensureQueryData(sessionQuery).catch(() => undefined);
  if (user === null) {
    const url = new URL(request.url);
    throw redirect(loginPath(url.pathname + url.search));
  }
  return null;
}
