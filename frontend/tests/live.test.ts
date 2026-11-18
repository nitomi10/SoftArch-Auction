import { afterAll, beforeAll, describe, expect, it, vi } from "vite-plus/test";
import { ApiError, createLiveApi } from "../src/api/client";
import type { Api, AuctionInput } from "../src/api/types";

/**
 * Smoke test against a running backend, driven through the frontend's own `Api` abstraction.
 * Opt-in: `VITE_API_BASE_URL=https://localhost:7084/api vp test run tests/live.test.ts`
 *
 * Handlers may fail with 5xx while they are unimplemented; what must hold is that
 * every path exists and every request is well-formed, i.e. routing and model binding accept it.
 * Missing routes (404/405), malformed requests (400/415) and unreachable servers (status 0) fail.
 */
const baseUrl: string | undefined = import.meta.env.VITE_API_BASE_URL;
const REJECTED = [0, 400, 404, 405, 415];

// Node's fetch has no cookie jar; keep the session cookie so protected endpoints get past authorization.
const jar = new Map<string, string>();
const realFetch = globalThis.fetch;
const fetchWithCookies: typeof fetch = async (input, init) => {
  const headers = new Headers(init?.headers);
  if (jar.size)
    headers.set("cookie", [...jar].map(([name, value]) => `${name}=${value}`).join("; "));
  const response = await realFetch(input, { ...init, headers });
  for (const cookie of response.headers.getSetCookie()) {
    const [pair] = cookie.split(";");
    const separator = pair.indexOf("=");
    jar.set(pair.slice(0, separator), pair.slice(separator + 1));
  }
  return response;
};

const input: AuctionInput = {
  title: "Walnut chair",
  description: "Solid walnut.",
  startingPrice: 1000,
  bidIncrement: 100,
  startsAt: "2030-01-01T10:00:00.000Z",
  endsAt: "2030-01-02T10:00:00.000Z",
  tags: ["Furniture"],
};
const png = () =>
  new File([new Uint8Array([0x89, 0x50, 0x4e, 0x47])], "photo.png", { type: "image/png" });
const email = `smoke-${Date.now()}@example.com`;
const password = "Correct-Horse-9-Battery";

async function statusOf(call: () => Promise<unknown>): Promise<number> {
  try {
    await call();
    return 200;
  } catch (error) {
    if (error instanceof ApiError) return error.status;
    throw error;
  }
}

describe.skipIf(!baseUrl)("live backend smoke test", { timeout: 60_000 }, () => {
  let api: Api;

  beforeAll(async () => {
    vi.stubGlobal("fetch", fetchWithCookies);
    api = createLiveApi(baseUrl!);
    // Without a working account every protected endpoint answers 401 before model binding runs.
    const status = await statusOf(() => api.register("Smoke Test", email, password));
    if (status !== 200)
      console.warn(
        `Could not sign in (${status}); request bodies are only checked on public endpoints.`,
      );
  });
  afterAll(() => vi.unstubAllGlobals());

  const calls: [string, () => Promise<unknown>][] = [
    ["me", () => api.me()],
    ["login", () => api.login(email, password)],
    ["balance", () => api.balance()],
    ["deposit", () => api.transfer("deposits", 1000)],
    ["withdrawal", () => api.transfer("withdrawals", 1000)],
    ["transactions", () => api.transactions()],
    ["list", () => api.auctions()],
    [
      "list with every filter",
      () =>
        api.auctions({
          q: "chair",
          minPrice: "1000",
          maxPrice: "50000",
          status: "active",
          tags: "Furniture,Books",
          tagMode: "or",
          startsFrom: "2030-01-01T00:00",
          startsTo: "2030-02-01T00:00",
          endsFrom: "2030-01-01T00:00",
          endsTo: "2030-02-01T00:00",
          sort: "price-asc",
        }),
    ],
    ["detail", () => api.auction(1)],
    ["my auctions", () => api.myAuctions()],
    ["my bids", () => api.myBids()],
    ["bid history", () => api.bids(1)],
    ["bid", () => api.bid(1, 1100)],
    ["create", () => api.create(input)],
    ["update", () => api.update(1, input)],
    ["upload", () => api.upload(1, png())],
    ["remove image", () => api.removeImage(1, 1)],
    ["suggestions", () => api.suggest([png(), png()])],
    ["cancel", () => api.action(1, "cancel")],
    ["close", () => api.action(1, "close")],
    ["delete", () => api.action(1, "delete")],
    ["update profile", () => api.updateProfile({ fullName: "Smoke Test", email, password })],
    ["logout", () => api.logout()],
    ["delete profile", () => api.deleteProfile()],
  ];

  it.each(calls)(
    "%s reaches an existing endpoint with a well-formed request",
    async (_name, call) => {
      expect(REJECTED).not.toContain(await statusOf(call));
    },
  );

  it.each([
    ["list", null],
    ["detail", 1],
  ])("%s event stream endpoint exists and accepts the query", async (_name, id) => {
    const urls: string[] = [];
    vi.stubGlobal(
      "EventSource",
      class extends EventTarget {
        close() {}
        constructor(url: string) {
          super();
          urls.push(url);
        }
      },
    );
    api.subscribe(
      id,
      { status: "active", sort: "ending" },
      () => {},
      () => {},
    );
    expect(urls).toHaveLength(1);
    const response = await fetchWithCookies(urls[0], {
      headers: { accept: "text/event-stream" },
      signal: AbortSignal.timeout(5000),
    });
    void response.body?.cancel();
    expect(REJECTED).not.toContain(response.status);
  });
});
