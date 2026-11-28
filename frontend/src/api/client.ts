import type { Api, Filters } from "./types";
import { createDemoApi } from "./demo";
import { ApiError } from "./errors";

export { ApiError };

const env = (import.meta as ImportMeta & { env?: Record<string, string | undefined> }).env;
export const isDemo = env?.VITE_API_MODE !== "live";

function query(filters: Filters): string {
  const params = new URLSearchParams();
  const keys: (keyof Filters)[] = [
    "q",
    "minPrice",
    "maxPrice",
    "status",
    "tags",
    "tagMode",
    "startsAfter",
    "endsBefore",
    "sort",
  ];
  for (const key of keys) {
    let value = filters[key];
    if (value === undefined || value === "") continue;
    if (key === "tags") {
      // The API takes repeated parameters: tags=a&tags=b.
      for (const tag of value
        .split(",")
        .map((item) => item.trim())
        .filter(Boolean))
        params.append(key, tag);
      continue;
    }
    if (key === "startsAfter" || key === "endsBefore") {
      const time = Date.parse(value);
      if (!Number.isFinite(time)) throw new ApiError(`Invalid date filter: ${key}.`, 0);
      value = new Date(time).toISOString();
    }
    params.set(key, value);
  }
  const value = params.toString();
  return value ? `?${value}` : "";
}

export function createLiveApi(base = "/api"): Api {
  const root = base.replace(/\/+$/, "");
  const auctionPath = (id: number) => `/auctions/${id}`;

  async function request<T>(url: string, method = "GET", body?: unknown): Promise<T> {
    let response: Response;
    try {
      response = await fetch(`${root}${url}`, {
        method,
        credentials: "include",
        headers:
          body instanceof FormData
            ? undefined
            : body === undefined
              ? undefined
              : { "Content-Type": "application/json" },
        body:
          body === undefined ? undefined : body instanceof FormData ? body : JSON.stringify(body),
      });
    } catch {
      throw new ApiError("Unable to reach the server. Check your connection and try again.", 0);
    }
    if (response.status === 204) return undefined as T;
    const text = await response.text();
    let data: unknown;
    try {
      data = text ? JSON.parse(text) : undefined;
    } catch {
      if (response.ok)
        throw new ApiError("The server returned an invalid JSON response.", response.status);
    }
    if (!response.ok) {
      const problem = data && typeof data === "object" ? (data as Record<string, unknown>) : {};
      const messages = [problem.detail, problem.title, problem.message].filter(
        (value): value is string => typeof value === "string" && value.length > 0,
      );
      if (problem.errors && typeof problem.errors === "object") {
        messages.push(
          ...Object.values(problem.errors).flatMap((value) =>
            Array.isArray(value)
              ? value.filter((item): item is string => typeof item === "string")
              : typeof value === "string"
                ? [value]
                : [],
          ),
        );
      }
      throw new ApiError(
        [...new Set(messages)].join(" ") ||
          text ||
          `Request failed (${response.status} ${response.statusText}).`,
        response.status,
      );
    }
    return data as T;
  }

  return {
    async me() {
      try {
        return await request("/users/me");
      } catch (error) {
        if (error instanceof ApiError && error.status === 401) return null;
        throw error;
      }
    },
    login: (email, password) => request("/auth/login", "POST", { email, password }),
    register: (fullName, email, password) =>
      request("/auth/register", "POST", { fullName, email, password }),
    logout: () => request("/auth/logout", "POST"),
    updateProfile: (input) => request("/users/me", "PUT", input),
    deleteProfile: () => request("/users/me", "DELETE"),
    balance: () => request("/users/me/balance"),
    transfer: (type, amount) => request(`/users/me/balance/${type}`, "POST", { amount }),
    transactions: () => request("/users/me/transactions"),
    auctions: async (filters = {}) => request(`/auctions${query(filters)}`),
    auction: (id) => request(auctionPath(id)),
    myAuctions: () => request("/users/me/auctions"),
    myBids: () => request("/users/me/bids"),
    bids: (id) => request(`${auctionPath(id)}/bids`),
    bid: (id, amount) => request(`${auctionPath(id)}/bids`, "POST", { amount }),
    create: (input) => request("/auctions", "POST", input),
    update: (id, input) => request(auctionPath(id), "PUT", input),
    action: (id, action) =>
      action === "delete"
        ? request(auctionPath(id), "DELETE")
        : request(`${auctionPath(id)}/${action}`, "POST"),
    upload: (id, file) => {
      const body = new FormData();
      body.append("file", file);
      return request(`${auctionPath(id)}/images`, "POST", body);
    },
    removeImage: (id, imageId) => request(`${auctionPath(id)}/images/${imageId}`, "DELETE"),
    suggest: (files) => {
      const body = new FormData();
      files.forEach((file) => body.append("files", file));
      return request("/auctions/ai-suggestions", "POST", body);
    },
    aiStatus: () => request("/ai/status"),
    subscribe(id, filters, onChange, onError) {
      const url = `${root}${id === null ? `/auctions/events${query(filters)}` : `${auctionPath(id)}/events`}`;
      let events: EventSource;
      try {
        events = new EventSource(url, { withCredentials: true });
      } catch (error: unknown) {
        console.log(
          `An error arose while subscribing to "${url}": ${JSON.stringify(error, null, 2)}`,
        );
        onError();
        return () => {};
      }
      const names = [
        "auction.created",
        "auction.updated",
        "auction.deleted",
        "bid.placed",
        "auction.closed",
        "auction.cancelled",
      ];
      const change = () => onChange();
      const error = function (this: EventSource, error: Event) {
        console.log(
          `An error arose receiving an SSE event: ${JSON.stringify(error, null, 2)} (event source: ${JSON.stringify(this, null, 2)})`,
        );
        // An EventSource emits "error" before retrying transient failures. Only surface
        // the disconnected state when the browser has stopped retrying the stream.
        if (this.readyState === EventSource.CLOSED) onError();
      };
      names.forEach((name) => events.addEventListener(name, change));
      events.addEventListener("error", error);
      return () => {
        names.forEach((name) => events.removeEventListener(name, change));
        events.removeEventListener("error", error);
        events.close();
      };
    },
  };
}

export const api: Api = isDemo ? createDemoApi() : createLiveApi(env?.VITE_API_BASE_URL || "/api");
