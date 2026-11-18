import { afterEach, beforeEach, describe, expect, it, vi } from "vite-plus/test";
import { createDemoApi, DEMO_STORAGE_KEY } from "../src/api/demo";
import type { Api, AuctionInput } from "../src/api/types";
import { buyerFee, COMMISSION_RATE } from "../src/lib/pricing";

class MemoryStorage implements Storage {
  private values = new Map<string, string>();
  failWrites = false;
  get length() {
    return this.values.size;
  }
  clear() {
    this.values.clear();
  }
  getItem(key: string) {
    return this.values.get(key) ?? null;
  }
  key(index: number) {
    return [...this.values.keys()][index] ?? null;
  }
  removeItem(key: string) {
    this.values.delete(key);
  }
  setItem(key: string, value: string) {
    if (this.failWrites) throw new Error("QuotaExceededError");
    this.values.set(key, value);
  }
}

let storage: MemoryStorage;
let now: number;
let api: Api;
const demoLogin = () => api.login("demo@example.com", "demo1234");
const input = (overrides: Partial<AuctionInput> = {}): AuctionInput => ({
  name: "Test reading chair",
  description: "Solid wood, carefully maintained.",
  startingPrice: 1000,
  bidIncrement: 100,
  startsAt: new Date(now + 1000).toISOString(),
  endsAt: new Date(now + 11000).toISOString(),
  tags: ["Furniture"],
  ...overrides,
});
async function activeLot() {
  await demoLogin();
  const lot = await api.create(input());
  now += 1001;
  return lot.id;
}
async function buyer(email = "buyer@example.com", funds = 4000) {
  const user = await api.register("Test buyer", email, "test-pass-123");
  if (funds) await api.transfer("deposits", funds);
  return user;
}

beforeEach(() => {
  storage = new MemoryStorage();
  now = Date.parse("2026-10-30T12:00:00Z");
  api = createDemoApi({ storage, now: () => now });
});
afterEach(() => {
  vi.useRealTimers();
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe("persistent demo and authentication", () => {
  it("starts as a guest with nine illustrated HUF auctions and useful filters", async () => {
    expect(await api.me()).toBeNull();
    const lots = await api.auctions();
    expect(lots).toHaveLength(9);
    expect(new Set(lots.map((lot) => lot.status))).toEqual(
      new Set(["active", "upcoming", "closed"]),
    );
    expect(lots.every((lot) => lot.images[0].url.startsWith("data:image/svg+xml"))).toBe(true);
    expect(lots.every((lot) => Number.isInteger(lot.currentPrice) && !lot.isLeading)).toBe(true);
    expect(await api.auctions({ q: "walnut", status: "active" })).toHaveLength(1);
    expect(await api.auctions({ tags: "Furniture,Books", tagMode: "and" })).toHaveLength(0);
    expect(await api.auctions({ tags: "Furniture,Books", tagMode: "or" })).toHaveLength(4);
    expect(await api.auctions({ minPrice: "20000", maxPrice: "25000" })).toHaveLength(2);
    const ascending = await api.auctions({ sort: "price-asc" });
    expect(ascending.map((lot) => lot.currentPrice)).toEqual(
      [...ascending.map((lot) => lot.currentPrice)].sort((a, b) => a - b),
    );
    await demoLogin();
    expect((await api.myAuctions()).map((lot) => lot.status)).toEqual(
      expect.arrayContaining(["active", "upcoming"]),
    );
  });

  it("persists sessions, hashes demo-only credentials, updates profiles, and rejects duplicates", async () => {
    await expect(api.balance()).rejects.toMatchObject({ name: "ApiError", status: 401 });
    await expect(api.login("demo@example.com", "wrong")).rejects.toThrow("Incorrect");
    const user = await api.register("  New person ", " NEW@example.com ", "not-a-real-password");
    expect(user.email).toBe("new@example.com");
    expect(user.name).toBe("New person");
    expect(storage.getItem(DEMO_STORAGE_KEY)).not.toContain("not-a-real-password");
    const otherApi = createDemoApi({ storage, now: () => now });
    expect(await otherApi.me()).toEqual(user);
    await expect(api.register("Duplicate", "new@example.com", "another-password")).rejects.toThrow(
      "already exists",
    );
    await expect(api.updateProfile({ name: "Person", email: "demo@example.com" })).rejects.toThrow(
      "already exists",
    );
    await api.updateProfile({
      name: "Updated",
      email: "updated@example.com",
      password: "new-demo-password",
    });
    await api.logout();
    await expect(api.login("new@example.com", "not-a-real-password")).rejects.toThrow("Incorrect");
    await expect(api.login("updated@example.com", "not-a-real-password")).rejects.toThrow(
      "Incorrect",
    );
    expect((await api.login("updated@example.com", "new-demo-password")).name).toBe("Updated");
  });

  it("sorts ending listings by live urgency, then upcoming starts, then recent ended lots", async () => {
    const expected = [
      "books",
      "chair",
      "speaker",
      "print",
      "tent",
      "camera",
      "lamp",
      "vase",
      "field-guide",
    ];
    expect((await api.auctions()).map((lot) => lot.id)).toEqual(expected);
    expect((await api.auctions({ sort: "ending" })).map((lot) => lot.id)).toEqual(expected);
    const newest = await api.auctions({ sort: "newest" });
    expect(newest.map((lot) => Date.parse(lot.startsAt))).toEqual(
      newest.map((lot) => Date.parse(lot.startsAt)).sort((a, b) => b - a),
    );
    const descending = await api.auctions({ sort: "price-desc" });
    expect(descending.map((lot) => lot.currentPrice)).toEqual(
      descending.map((lot) => lot.currentPrice).sort((a, b) => b - a),
    );
    await demoLogin();
    await api.action("speaker", "cancel");
    const afterCancellation = await api.auctions({ sort: "ending" });
    expect(afterCancellation.slice(0, 4).every((lot) => lot.status === "active")).toBe(true);
    expect(afterCancellation.slice(4, 6).every((lot) => lot.status === "upcoming")).toBe(true);
    expect(afterCancellation[6].id).toBe("speaker");
  });

  it("guards private operations and validates registration", async () => {
    for (const operation of [
      () => api.balance(),
      () => api.transactions(),
      () => api.myAuctions(),
      () => api.myBids(),
      () => api.transfer("deposits", 100),
      () => api.bid("chair", 17000),
      () => api.create(input()),
      () => api.deleteProfile(),
      () => api.suggest([]),
    ])
      await expect(operation()).rejects.toThrow("sign in");
    await expect(api.register("", "valid@example.com", "long-password")).rejects.toThrow("Name");
    await expect(api.register("Person", "invalid", "long-password")).rejects.toThrow("email");
    await expect(api.register("Person", "valid@example.com", "short")).rejects.toThrow("password");
  });

  it("surfaces storage failures without partially applying a mutation", async () => {
    await demoLogin();
    const before = storage.getItem(DEMO_STORAGE_KEY);
    storage.failWrites = true;
    await expect(api.transfer("deposits", 500)).rejects.toThrow("no changes were saved");
    expect(storage.getItem(DEMO_STORAGE_KEY)).toBe(before);
    storage.failWrites = false;
    expect(await api.balance()).toEqual({ available: 180000, locked: 0 });
    storage.setItem(DEMO_STORAGE_KEY, "{broken");
    await expect(api.auctions()).rejects.toThrow("invalid or incompatible");
    expect(storage.getItem(DEMO_STORAGE_KEY)).toBe("{broken");
  });

  it("uses the v2 reservation schema without overwriting legacy v1 data", async () => {
    const legacy = '{"version":1,"legacy":"preserve"}';
    storage.setItem("auction-house.demo.v1", legacy);
    await api.me();
    expect(DEMO_STORAGE_KEY).toBe("auction-house.demo.v2");
    expect(JSON.parse(storage.getItem(DEMO_STORAGE_KEY)!).version).toBe(2);
    expect(storage.getItem("auction-house.demo.v1")).toBe(legacy);
  });
});

describe("auctions, bids and settlement", () => {
  it("edits and deletes only upcoming owned auctions and validates atomically", async () => {
    await demoLogin();
    const lot = await api.create(input());
    const updated = await api.update(lot.id, input({ name: "Updated chair", startingPrice: 2000 }));
    expect(updated.currentPrice).toBe(2000);
    const before = storage.getItem(DEMO_STORAGE_KEY);
    await expect(api.update(lot.id, input({ bidIncrement: 0 }))).rejects.toThrow("Bid increment");
    await expect(api.update(lot.id, input({ endsAt: input().startsAt }))).rejects.toThrow(
      "future start",
    );
    expect(storage.getItem(DEMO_STORAGE_KEY)).toBe(before);
    await buyer();
    await expect(api.update(lot.id, input())).rejects.toThrow("Only the seller");
    await expect(api.action(lot.id, "delete")).rejects.toThrow("Only the seller");
    await expect(api.bid(lot.id, 2100)).rejects.toThrow("active");
    await demoLogin();
    await api.action(lot.id, "delete");
    await expect(api.auction(lot.id)).rejects.toThrow("not found");
    await expect(api.update("speaker", input())).rejects.toThrow("before they start");
    await expect(api.action("speaker", "delete")).rejects.toThrow("before they start");
    await expect(api.bid("speaker", 26000)).rejects.toThrow("own auction");
  });

  it("requires starting price plus increment and holds only the latest leading bid", async () => {
    const id = await activeLot();
    await buyer("first@example.com");
    await expect(api.bid(id, 1000)).rejects.toThrow("minimum bid is 1100");
    await expect(api.bid(id, 1100.5)).rejects.toThrow("whole HUF");
    await expect(api.bid(id, 5000)).rejects.toThrow("Insufficient");
    await api.bid(id, 1100);
    expect(await api.balance()).toEqual({ available: 2845, locked: 1155 });
    await api.bid(id, 1200);
    expect(await api.balance()).toEqual({ available: 2740, locked: 1260 });
    expect((await api.auction(id)).isLeading).toBe(true);
    await buyer("second@example.com");
    await api.bid(id, 1300);
    expect(await api.balance()).toEqual({ available: 2635, locked: 1365 });
    const history = await api.bids(id);
    expect(history[0]).toMatchObject({ amount: 1300, isMine: true });
    expect(Object.keys(history[0]).sort()).toEqual(["amount", "id", "isMine", "time"]);
    await api.login("first@example.com", "test-pass-123");
    expect(await api.balance()).toEqual({ available: 4000, locked: 0 });
    expect((await api.myBids()).find((lot) => lot.id === id)?.isLeading).toBe(false);
    await expect(api.deleteProfile()).rejects.toThrow("even if you have been outbid");
  });

  it("allows a leader to raise using the existing hold, not just available funds", async () => {
    const id = await activeLot();
    await buyer("buyer@example.com", 1365);
    await api.bid(id, 1100);
    await api.bid(id, 1300);
    expect(await api.balance()).toEqual({ available: 0, locked: 1365 });
    const before = storage.getItem(DEMO_STORAGE_KEY);
    await expect(api.bid(id, 1400)).rejects.toThrow("Insufficient");
    expect(storage.getItem(DEMO_STORAGE_KEY)).toBe(before);
  });

  it.each([
    { amount: 6500, fee: 325, reserved: 6825 },
    { amount: 6501, fee: 326, reserved: 6827 },
  ])(
    "reserves the advertised 5% buyer fee with ceiling rounding for $amount HUF",
    async ({ amount, fee, reserved }) => {
      await demoLogin();
      expect(COMMISSION_RATE).toBe(0.05);
      expect(buyerFee(amount)).toBe(fee);
      await api.bid("books", amount);
      expect(await api.balance()).toEqual({ available: 180000 - reserved, locked: reserved });
      const transactions = await api.transactions();
      expect(transactions).toHaveLength(1);
      expect(transactions[0]).toMatchObject({
        amount: -reserved,
        description: expect.stringContaining("Reserved bid and buyer fee"),
      });
      const saved = JSON.parse(storage.getItem(DEMO_STORAGE_KEY)!);
      const user = saved.users.find((value: { id: string }) => value.id === "demo-user");
      expect(user.balance.locked).toBe(reserved);
      expect(user.transactions[0].amount).toBe(-reserved);
    },
  );

  it("requires funds for both the hammer price and fee, and refunds the complete hold when outbid", async () => {
    const id = await activeLot();
    await buyer("limited@example.com", 1100);
    const before = storage.getItem(DEMO_STORAGE_KEY);
    await expect(api.bid(id, 1100)).rejects.toThrow("bid and buyer fee");
    expect(storage.getItem(DEMO_STORAGE_KEY)).toBe(before);
    await demoLogin();
    await api.bid("books", 6501);
    await buyer("next@example.com", 10000);
    await api.bid("books", 7001);
    expect(await api.balance()).toEqual({ available: 2648, locked: 7352 });
    await demoLogin();
    expect(await api.balance()).toEqual({ available: 180000, locked: 0 });
    expect((await api.transactions()).map((entry) => entry.amount)).toEqual([6827, -6827]);
  });

  it("settles an early close once, charges the buyer a ceiling-rounded 5% fee, and credits the full hammer price to the seller", async () => {
    const id = await activeLot();
    await buyer();
    await api.bid(id, 1101);
    await demoLogin();
    await api.action(id, "close");
    expect((await api.auction(id)).status).toBe("closed");
    expect(await api.balance()).toEqual({ available: 181101, locked: 0 });
    const sales = await api.transactions();
    expect(sales.map((entry) => entry.amount)).toEqual([1101]);
    await expect(api.action(id, "close")).rejects.toThrow("Only active");
    await api.login("buyer@example.com", "test-pass-123");
    expect(await api.balance()).toEqual({ available: 2843, locked: 0 });
    expect((await api.transactions()).map((entry) => entry.amount)).toEqual([
      -56, -1101, 1157, -1157, 4000,
    ]);
    await expect(api.bid(id, 1201)).rejects.toThrow("active");
    await api.deleteProfile();
    expect(await api.me()).toBeNull();
  });

  it("cancels without charging fees and refunds the leader", async () => {
    const id = await activeLot();
    await buyer();
    await api.bid(id, 1100);
    await expect(api.action(id, "cancel")).rejects.toThrow("Only the seller");
    await demoLogin();
    await api.action(id, "cancel");
    expect((await api.auction(id)).status).toBe("cancelled");
    expect(await api.balance()).toEqual({ available: 180000, locked: 0 });
    expect(await api.transactions()).toEqual([]);
    await api.login("buyer@example.com", "test-pass-123");
    expect(await api.balance()).toEqual({ available: 4000, locked: 0 });
    expect((await api.transactions()).map((entry) => entry.amount)).toEqual([1155, -1155, 4000]);
    await api.deleteProfile();
    expect(await api.me()).toBeNull();
  });

  it("settles naturally on reads, exactly once, including after a persisted reload", async () => {
    const id = await activeLot();
    await buyer();
    await api.bid(id, 1100);
    now += 11000;
    api = createDemoApi({ storage, now: () => now });
    expect((await api.auction(id)).status).toBe("closed");
    expect(await api.balance()).toEqual({ available: 2845, locked: 0 });
    await demoLogin();
    expect(await api.balance()).toEqual({ available: 181100, locked: 0 });
    await api.auctions();
    expect(await api.balance()).toEqual({ available: 181100, locked: 0 });
    expect(await api.transactions()).toHaveLength(1);
  });

  it("closes auctions without bids and skips directly from upcoming to closed after time passes", async () => {
    await demoLogin();
    const lot = await api.create(input());
    now += 12000;
    expect((await api.auction(lot.id)).status).toBe("closed");
    expect(await api.balance()).toEqual({ available: 180000, locked: 0 });
    await api.action("speaker", "close");
    expect((await api.auction("speaker")).status).toBe("closed");
    expect(await api.transactions()).toEqual([]);
  });

  it("deleting a seller removes upcoming lots and cancels active lots with refunds", async () => {
    const id = await activeLot();
    await buyer();
    await api.bid(id, 1100);
    await demoLogin();
    await api.deleteProfile();
    expect(await api.me()).toBeNull();
    expect(await api.auction(id)).toMatchObject({
      status: "cancelled",
      sellerName: "Deleted account",
    });
    await expect(api.auction("lamp")).rejects.toThrow("not found");
    await api.login("buyer@example.com", "test-pass-123");
    expect(await api.balance()).toEqual({ available: 4000, locked: 0 });
  });
});

describe("balance, images and live demo updates", () => {
  it("withdraws only unlocked whole HUF and records transfers", async () => {
    const id = await activeLot();
    await buyer();
    await api.bid(id, 1100);
    for (const amount of [0, -1, 1.5, NaN, Infinity, Number.MAX_SAFE_INTEGER + 1]) {
      await expect(api.transfer("deposits", amount)).rejects.toThrow("whole HUF");
    }
    await expect(api.transfer("withdrawals", 3000)).rejects.toThrow("available balance");
    await api.transfer("withdrawals", 2845);
    expect(await api.balance()).toEqual({ available: 0, locked: 1155 });
    expect((await api.transactions()).map((entry) => entry.amount)).toEqual([-2845, -1155, 4000]);
  });

  it("uploads local PNGs only before the start and provides explicit deterministic demo suggestions", async () => {
    await demoLogin();
    const lot = await api.create(input());
    const png = new File(
      [
        Uint8Array.from(
          atob(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII=",
          ),
          (char) => char.charCodeAt(0),
        ),
      ],
      "oak-chair.png",
      { type: "image/png" },
    );
    const image = await api.upload(lot.id, png);
    expect(image.url).toMatch(/^data:image\/png;base64,/);
    expect((await api.auction(lot.id)).images).toEqual([image]);
    expect(await api.suggest([png])).toEqual(await api.suggest([png]));
    expect((await api.suggest([png])).description).toContain("not AI-generated");
    await expect(
      api.upload(lot.id, new File(["bad"], "bad.png", { type: "image/png" })),
    ).rejects.toThrow("valid PNG");
    await expect(
      api.upload(lot.id, new File(["jpeg"], "photo.jpg", { type: "image/jpeg" })),
    ).rejects.toThrow("PNG files");
    await expect(
      api.upload(
        lot.id,
        new File([new Uint8Array(5 * 1024 * 1024 + 1)], "big.png", { type: "image/png" }),
      ),
    ).rejects.toThrow("5 MB");
    await api.removeImage(lot.id, image.id);
    expect((await api.auction(lot.id)).images).toEqual([]);
    now += 1001;
    await expect(api.upload(lot.id, png)).rejects.toThrow("before they start");
    await expect(api.removeImage(lot.id, image.id)).rejects.toThrow("before they start");
  });

  it("notifies subscribers on time transitions and storage events, handles failures, and cleans up", async () => {
    vi.useFakeTimers();
    const windowEvents = new EventTarget();
    vi.stubGlobal("window", windowEvents);
    const id = await activeLot();
    await buyer();
    await api.bid(id, 1100);
    const changed = vi.fn();
    const failed = vi.fn();
    const unsubscribe = api.subscribe(id, {}, changed, failed);
    await vi.advanceTimersByTimeAsync(2000);
    expect(changed).not.toHaveBeenCalled();
    now += 11000;
    await vi.advanceTimersByTimeAsync(1000);
    expect(changed).toHaveBeenCalledOnce();
    expect((await api.auction(id)).status).toBe("closed");
    await vi.advanceTimersByTimeAsync(2000);
    expect(changed).toHaveBeenCalledOnce();
    const event = new Event("storage");
    Object.defineProperty(event, "key", { value: DEMO_STORAGE_KEY });
    const calls = changed.mock.calls.length;
    await createDemoApi({ storage, now: () => now }).transfer("deposits", 100);
    windowEvents.dispatchEvent(event);
    expect(changed).toHaveBeenCalledTimes(calls + 1);
    windowEvents.dispatchEvent(event);
    expect(changed).toHaveBeenCalledTimes(calls + 1);
    storage.setItem(DEMO_STORAGE_KEY, "invalid");
    await vi.advanceTimersByTimeAsync(1000);
    expect(failed).toHaveBeenCalledOnce();
    unsubscribe();
    changed.mockClear();
    failed.mockClear();
    await vi.advanceTimersByTimeAsync(3000);
    windowEvents.dispatchEvent(event);
    expect(changed).not.toHaveBeenCalled();
    expect(failed).not.toHaveBeenCalled();
  });
});
