import type { Api, Filters } from "./types";
import { createDemoApi } from "./demo";

const env = (import.meta as ImportMeta & { env?: Record<string, string | undefined> }).env;
export const isDemo = env?.VITE_API_MODE !== "live";

export class ApiError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

function query(filters: Filters): string {
  const params = new URLSearchParams();
  const keys: (keyof Filters)[] = [
    "q",
    "minPrice",
    "maxPrice",
    "status",
    "tags",
    "tagMode",
    "startsFrom",
    "startsTo",
    "endsFrom",
    "endsTo",
    "sort",
  ];
  for (const key of keys) {
    let value = filters[key];
    if (value === undefined || value === "") continue;
    if (["startsFrom", "startsTo", "endsFrom", "endsTo"].includes(key)) {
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
  const path = (id: string) => `/auctions/${encodeURIComponent(id)}`;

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
    register: (name, email, password) =>
      request("/auth/register", "POST", { name, email, password }),
    logout: () => request("/auth/logout", "POST"),
    updateProfile: (input) => request("/users/me", "PUT", input),
    deleteProfile: () => request("/users/me", "DELETE"),
    balance: () => request("/users/me/balance"),
    transfer: (type, amount) => request(`/users/me/balance/${type}`, "POST", { amount }),
    transactions: () => request("/users/me/transactions"),
    auctions: async (filters = {}) => request(`/auctions${query(filters)}`),
    auction: (id) => request(path(id)),
    myAuctions: () => request("/users/me/auctions"),
    myBids: () => request("/users/me/bids"),
    bids: (id) => request(`${path(id)}/bids`),
    bid: (id, amount) => request(`${path(id)}/bids`, "POST", { amount }),
    create: (input) => request("/auctions", "POST", input),
    update: (id, input) => request(path(id), "PUT", input),
    action: (id, action) =>
      action === "delete" ? request(path(id), "DELETE") : request(`${path(id)}/${action}`, "POST"),
    upload: (id, file) => {
      const body = new FormData();
      body.append("file", file);
      return request(`${path(id)}/images`, "POST", body);
    },
    removeImage: (id, imageId) =>
      request(`${path(id)}/images/${encodeURIComponent(imageId)}`, "DELETE"),
    suggest: (files) => {
      const body = new FormData();
      files.forEach((file) => body.append("files", file));
      return request("/auctions/ai-suggestions", "POST", body);
    },
    subscribe(id, filters, onChange, onError) {
      let events: EventSource;
      try {
        events = new EventSource(
          `${root}${id === null ? `/auctions/events${query(filters)}` : `${path(id)}/events`}`,
          { withCredentials: true },
        );
      } catch {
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
      const error = () => onError();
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
