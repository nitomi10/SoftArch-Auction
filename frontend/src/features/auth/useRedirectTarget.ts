import { useSearchParams } from "react-router";
import { safeRedirect } from "../../lib/format";

/** Where to go after signing in: the internal page in `?from=`, otherwise home. */
export function useRedirectTarget() {
  const [params] = useSearchParams();
  return safeRedirect(params.get("from"));
}
