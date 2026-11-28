import { afterEach, beforeEach, describe, expect, it, vi } from "vite-plus/test";
import { ApiError, createLiveApi } from "../src/api/client";
import type { Api, AuctionInput, Filters } from "../src/api/types";

const auction: AuctionInput = {
  title: "Walnut chair",
  description: "Solid walnut.",
  startingPrice: 1000,
  bidIncrement: 100,
  startsAt: "2026-11-01T10:00:00.000Z",
  endsAt: "2026-11-02T10:00:00.000Z",
  tags: ["Furniture"],
};
const fetchMock = vi.fn<typeof fetch>();
let api: Api;

beforeEach(() => {
  fetchMock.mockReset();
  fetchMock.mockImplementation(async () => new Response(null, { status: 204 }));
  vi.stubGlobal("fetch", fetchMock);
  api = createLiveApi("/service/");
});
afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe("live fetch contract", () => {
  const cases: {
    name: string;
    invoke: (api: Api) => Promise<unknown>;
    path: string;
    method: string;
    body?: unknown;
  }[] = [
    { name: "me", invoke: (api) => api.me(), path: "/users/me", method: "GET" },
    {
      name: "login",
      invoke: (api) => api.login("demo@example.com", "demo1234"),
      path: "/auth/login",
      method: "POST",
      body: { email: "demo@example.com", password: "demo1234" },
    },
    {
      name: "register",
      invoke: (api) => api.register("Alex", "demo@example.com", "demo1234"),
      path: "/auth/register",
      method: "POST",
      body: { fullName: "Alex", email: "demo@example.com", password: "demo1234" },
    },
    { name: "logout", invoke: (api) => api.logout(), path: "/auth/logout", method: "POST" },
    {
      name: "profile update",
      invoke: (api) => api.updateProfile({ fullName: "Alex", email: "alex@example.com" }),
      path: "/users/me",
      method: "PUT",
      body: { fullName: "Alex", email: "alex@example.com" },
    },
    {
      name: "profile deletion",
      invoke: (api) => api.deleteProfile(),
      path: "/users/me",
      method: "DELETE",
    },
    { name: "balance", invoke: (api) => api.balance(), path: "/users/me/balance", method: "GET" },
    {
      name: "deposit",
      invoke: (api) => api.transfer("deposits", 1500),
      path: "/users/me/balance/deposits",
      method: "POST",
      body: { amount: 1500 },
    },
    {
      name: "withdrawal",
      invoke: (api) => api.transfer("withdrawals", 500),
      path: "/users/me/balance/withdrawals",
      method: "POST",
      body: { amount: 500 },
    },
    {
      name: "transactions",
      invoke: (api) => api.transactions(),
      path: "/users/me/transactions",
      method: "GET",
    },
    { name: "list", invoke: (api) => api.auctions(), path: "/auctions", method: "GET" },
    { name: "detail", invoke: (api) => api.auction(12), path: "/auctions/12", method: "GET" },
    {
      name: "my auctions",
      invoke: (api) => api.myAuctions(),
      path: "/users/me/auctions",
      method: "GET",
    },
    { name: "my bids", invoke: (api) => api.myBids(), path: "/users/me/bids", method: "GET" },
    {
      name: "bid history",
      invoke: (api) => api.bids(12),
      path: "/auctions/12/bids",
      method: "GET",
    },
    {
      name: "bid",
      invoke: (api) => api.bid(12, 1100),
      path: "/auctions/12/bids",
      method: "POST",
      body: { amount: 1100 },
    },
    {
      name: "create",
      invoke: (api) => api.create(auction),
      path: "/auctions",
      method: "POST",
      body: auction,
    },
    {
      name: "update",
      invoke: (api) => api.update(12, auction),
      path: "/auctions/12",
      method: "PUT",
      body: auction,
    },
    {
      name: "delete",
      invoke: (api) => api.action(12, "delete"),
      path: "/auctions/12",
      method: "DELETE",
    },
    {
      name: "cancel",
      invoke: (api) => api.action(12, "cancel"),
      path: "/auctions/12/cancel",
      method: "POST",
    },
    {
      name: "close",
      invoke: (api) => api.action(12, "close"),
      path: "/auctions/12/close",
      method: "POST",
    },
    {
      name: "remove image",
      invoke: (api) => api.removeImage(12, 34),
      path: "/auctions/12/images/34",
      method: "DELETE",
    },
  ];

  it.each(cases)(
    "uses the documented $name endpoint, includes cookies and accepts 204",
    async ({ invoke, path, method, body }) => {
      await expect(invoke(api)).resolves.toBeUndefined();
      expect(fetchMock).toHaveBeenCalledExactlyOnceWith(`/service${path}`, {
        method,
        credentials: "include",
        headers: body === undefined ? undefined : { "Content-Type": "application/json" },
        body: body === undefined ? undefined : JSON.stringify(body),
      });
    },
  );

  it("returns bare arrays without a pagination wrapper", async () => {
    fetchMock.mockImplementation(async () => new Response("[]"));
    expect(await api.auctions()).toEqual([]);
    expect(await api.transactions()).toEqual([]);
    expect(await api.myAuctions()).toEqual([]);
    expect(await api.myBids()).toEqual([]);
    expect(await api.bids(1)).toEqual([]);
  });

  it("serializes every supported filter, converts local dates to instants and omits frontend page", async () => {
    const filters = {
      q: "oak & linen",
      minPrice: "1000",
      maxPrice: "50000",
      status: "active",
      tags: "Furniture, Books",
      tagMode: "any",
      sort: "priceAsc",
      startsAfter: "2026-11-01T09:30",
      endsBefore: "2026-11-03T10:30:00Z",
      page: "2",
      unknown: "ignored",
    };
    await api.auctions(filters);
    const url = new URL(fetchMock.mock.calls[0][0] as string, "https://example.test");
    for (const key of ["q", "minPrice", "maxPrice", "status", "tagMode", "sort"] as const) {
      expect(url.searchParams.get(key)).toBe(filters[key]);
    }
    expect(url.searchParams.getAll("tags")).toEqual(["Furniture", "Books"]);
    for (const key of ["startsAfter", "endsBefore"] as const) {
      expect(url.searchParams.get(key)).toBe(new Date(filters[key]).toISOString());
    }
    expect(url.searchParams.has("page")).toBe(false);
    expect(url.searchParams.has("unknown")).toBe(false);
    await api.auctions({ q: "", minPrice: "", sort: undefined });
    expect(fetchMock.mock.calls.at(-1)?.[0]).toBe("/service/auctions");
  });

  it.each(["ending", "newest", "priceAsc", "priceDesc"])(
    "preserves the UI sort value %s",
    async (sort) => {
      await api.auctions({ sort });
      expect(fetchMock.mock.calls[0][0]).toBe(`/service/auctions?sort=${sort}`);
    },
  );

  it("rejects invalid date filters before making a request", async () => {
    await expect(api.auctions({ startsAfter: "invalid" })).rejects.toThrow("Invalid date filter");
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it("posts images under file and suggestions under repeated files fields, without a manual multipart boundary", async () => {
    const first = new File(["first"], "first.png", { type: "image/png" });
    const second = new File(["second"], "second.png", { type: "image/png" });
    await api.upload(12, first);
    const upload = fetchMock.mock.calls[0];
    expect(upload[0]).toBe("/service/auctions/12/images");
    expect(upload[1]).toMatchObject({ method: "POST", credentials: "include", headers: undefined });
    expect((upload[1]?.body as FormData | undefined)?.get("file")).toBe(first);
    await api.suggest([first, second]);
    const suggestions = fetchMock.mock.calls[1];
    expect(suggestions[0]).toBe("/service/auctions/ai-suggestions");
    expect(suggestions[1]?.headers).toBeUndefined();
    expect((suggestions[1]?.body as FormData | undefined)?.getAll("files")).toEqual([
      first,
      second,
    ]);
  });
});

describe("live error handling", () => {
  it("returns null only for me 401", async () => {
    fetchMock.mockImplementation(async () => new Response('{"title":"Sign in"}', { status: 401 }));
    expect(await api.me()).toBeNull();
    await expect(api.balance()).rejects.toMatchObject({ status: 401, message: "Sign in" });
    fetchMock.mockImplementation(
      async () => new Response('{"title":"Not found"}', { status: 404 }),
    );
    await expect(api.me()).rejects.toMatchObject({ status: 404, message: "Not found" });
  });

  it("surfaces ProblemDetails and validation errors without dropping the HTTP status", async () => {
    fetchMock.mockImplementation(
      async () =>
        new Response(
          JSON.stringify({
            title: "Validation failed",
            detail: "Insufficient funds.",
            errors: { amount: ["Choose a lower bid."], account: "Deposit demo funds." },
          }),
          { status: 409 },
        ),
    );
    await expect(api.bid(1, 40000)).rejects.toMatchObject({
      status: 409,
      message: "Insufficient funds. Validation failed Choose a lower bid. Deposit demo funds.",
    });
  });

  it("reports plain text errors, malformed success JSON, empty failures and network errors", async () => {
    fetchMock.mockImplementation(async () => new Response("Gateway unavailable", { status: 502 }));
    await expect(api.auctions()).rejects.toThrow("Gateway unavailable");
    fetchMock.mockImplementation(async () => new Response("not JSON"));
    await expect(api.auctions()).rejects.toBeInstanceOf(ApiError);
    fetchMock.mockImplementation(async () => new Response(null, { status: 403 }));
    await expect(api.auctions()).rejects.toThrow("403");
    fetchMock.mockRejectedValue(new Error("offline"));
    await expect(api.auctions()).rejects.toMatchObject({
      status: 0,
      message: "Unable to reach the server. Check your connection and try again.",
    });
  });
});

describe("named server-sent events", () => {
  class FakeEventSource extends EventTarget {
    static latest: FakeEventSource;
    static readonly CLOSED = 2;
    close = vi.fn();
    readyState = FakeEventSource.CLOSED;
    url: string;
    options: EventSourceInit;

    constructor(url: string, options: EventSourceInit) {
      super();
      this.url = url;
      this.options = options;
      FakeEventSource.latest = this;
    }
  }
  const names = [
    "auction.created",
    "auction.updated",
    "auction.deleted",
    "bid.placed",
    "auction.closed",
    "auction.cancelled",
  ];

  it("uses list filters and cookies, receives all named events, and removes all listeners on cleanup", () => {
    vi.stubGlobal("EventSource", FakeEventSource);
    const changed = vi.fn();
    const failed = vi.fn();
    const filters = {
      status: "active",
      sort: "ending",
      startsAfter: "2026-11-01T09:30",
      page: "2",
    } as Filters;
    const stop = api.subscribe(null, filters, changed, failed);
    const events = FakeEventSource.latest;
    const url = new URL(events.url, "https://example.test");
    expect(url.pathname).toBe("/service/auctions/events");
    expect(url.searchParams.get("startsAfter")).toBe(new Date("2026-11-01T09:30").toISOString());
    expect(url.searchParams.get("sort")).toBe("ending");
    expect(url.searchParams.has("page")).toBe(false);
    expect(events.options.withCredentials).toBe(true);
    names.forEach((name) => events.dispatchEvent(new Event(name)));
    events.dispatchEvent(new Event("error"));
    expect(changed).toHaveBeenCalledTimes(names.length);
    expect(failed).toHaveBeenCalledOnce();
    stop();
    expect(events.close).toHaveBeenCalledOnce();
    names.forEach((name) => events.dispatchEvent(new Event(name)));
    events.dispatchEvent(new Event("error"));
    expect(changed).toHaveBeenCalledTimes(names.length);
    expect(failed).toHaveBeenCalledOnce();
  });

  it("does not report a disconnect while EventSource is retrying a transient error", () => {
    vi.stubGlobal("EventSource", FakeEventSource);
    const failed = vi.fn();
    const stop = api.subscribe(null, {}, vi.fn(), failed);
    const events = FakeEventSource.latest;

    events.readyState = 0; // EventSource.CONNECTING: the browser will reconnect automatically.
    events.dispatchEvent(new Event("error"));

    expect(failed).not.toHaveBeenCalled();
    stop();
  });

  it("builds the detail stream URL and omits unrelated list filters", () => {
    vi.stubGlobal("EventSource", FakeEventSource);
    const stop = api.subscribe(12, { q: "not sent" }, vi.fn(), vi.fn());
    expect(FakeEventSource.latest.url).toBe("/service/auctions/12/events");
    stop();
  });

  it("reports EventSource construction errors and returns a safe cleanup function", () => {
    vi.stubGlobal(
      "EventSource",
      class {
        constructor() {
          throw new Error("Unsupported");
        }
      },
    );
    const failed = vi.fn();
    const stop = api.subscribe(null, {}, vi.fn(), failed);
    expect(failed).toHaveBeenCalledOnce();
    expect(stop).not.toThrow();
  });
});
