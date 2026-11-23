import type {
  Api,
  Auction,
  AuctionImage,
  AuctionInput,
  Balance,
  Filters,
  Transaction,
  User,
} from "./types";
import { reservedAmount } from "../lib/pricing";
import { ApiError } from "./errors";
import { AUCTION_DESCRIPTION_MAX, AUCTION_NAME_MAX, IMAGE_MAX_BYTES } from "../lib/limits";

export const DEMO_STORAGE_KEY = "auction-house.demo.v3";
const DEMO_HASH = "837b914c5563a61016876a40cdf60c91398bff8b4dcfdf75019af184e4b82875";

interface Account extends User {
  salt: string;
  passwordHash: string;
  balance: Balance;
  transactions: Transaction[];
}
interface StoredBid {
  id: number;
  userId: number;
  amount: number;
  time: string;
}
interface Lot extends Omit<Auction, "isLeading"> {
  bids: StoredBid[];
}
interface State {
  version: 2;
  userId: number | null;
  users: Account[];
  lots: Lot[];
}
interface DemoOptions {
  storage?: Storage;
  now?: () => number;
}

let idSequence = 0;
/** Demo-only numeric id generator; unique across page reloads of the persisted state. */
function newId(): number {
  return Date.now() * 1000 + (idSequence++ % 1000);
}

/** Mirrors the live API's status codes so retry and error handling behave the same. */
function fail(message: string, status = 400): never {
  throw new ApiError(message, status);
}
function integer(value: number, label: string, minimum = 1): void {
  if (!Number.isSafeInteger(value) || value < minimum)
    fail(`${label} must be a whole HUF amount of at least ${minimum}.`);
}
function emailAddress(value: string): string {
  const email = value.trim().toLowerCase();
  if (email.length > 254 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email))
    fail("Enter a valid email address.");
  return email;
}
function displayName(value: string): string {
  const name = value.trim();
  if (!name || name.length > 100) fail("Name must contain 1–100 characters.");
  return name;
}
function passwordValid(password: string): void {
  if (password.length < 8 || password.length > 256)
    fail("Demo passwords must contain 8–256 characters. Do not reuse a real password.");
}
async function digest(password: string, salt: string): Promise<string> {
  if (!globalThis.crypto?.subtle)
    fail("Demo sign-in requires a secure browser context (HTTPS or localhost).");
  const bytes = await crypto.subtle.digest(
    "SHA-256",
    new TextEncoder().encode(`${salt}:${password}`),
  );
  return Array.from(new Uint8Array(bytes), (byte) => byte.toString(16).padStart(2, "0")).join("");
}
function userView(account: Account): User {
  return { id: account.id, fullName: account.fullName, email: account.email };
}
function reservation(amount: number): number {
  const total = reservedAmount(amount);
  integer(total, "Bid including buyer fee");
  return total;
}

function illustration(category: string, index: number): string {
  const colors = ["#d7c3a5", "#b8c2bd", "#cfaaa0", "#c4bb9e", "#abc0ad"];
  const art: Record<string, string> = {
    Furniture:
      '<path d="M92 80h80v78H92z" fill="#986e4e"/><path d="M85 145h96v16H85zM94 158v37m78-37v37" stroke="#573e2f" stroke-width="8"/><path d="M103 88h58v46h-58z" fill="#b68e64"/>',
    Electronics:
      '<rect x="94" y="58" width="79" height="140" rx="8" fill="#424f4e"/><circle cx="133" cy="145" r="32" fill="#263330"/><circle cx="133" cy="145" r="21" fill="#6d7972"/><circle cx="133" cy="87" r="12" fill="#b1b8aa"/>',
    "Art & objects":
      '<path d="M91 53h86v142H91z" fill="#846442"/><path d="M99 61h70v126H99z" fill="#ede3d2"/><circle cx="142" cy="99" r="22" fill="#be7258"/><path d="m99 163 28-53 42 61v16H99" fill="#73866e"/>',
    Books:
      '<path d="m83 83 92-10 5 113-92 10z" fill="#7f8e71"/><path d="m92 77 91 5-6 114-91-6z" fill="#ebddbd"/><path d="m93 74 87 5-6 110-87-5z" fill="#a96c52"/><path d="m107 99 52 3m-53 9 44 3" stroke="#e8d2a7" stroke-width="3"/>',
    Outdoors:
      '<path d="m65 178 66-105 70 105z" fill="#71856c"/><path d="m131 73 11 105h59z" fill="#526b55"/><path d="m115 178 16-70 25 70z" fill="#e1cfaa"/><path d="M60 181h148" stroke="#46604c" stroke-width="4"/>',
  };
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="640" height="480" viewBox="0 0 266 220"><rect width="266" height="220" fill="${colors[index % colors.length]}"/><ellipse cx="134" cy="191" rx="77" ry="9" fill="#302b21" opacity=".12"/>${art[category] || art.Furniture}</svg>`;
  return `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`;
}

function seed(now: number): State {
  const users: Account[] = [
    {
      id: 1,
      fullName: "Alex Morgan",
      email: "demo@example.com",
      salt: "auction-demo",
      passwordHash: DEMO_HASH,
      balance: { available: 180000, locked: 0 },
      transactions: [],
    },
    {
      id: 2,
      fullName: "Mira Studio",
      email: "studio@example.test",
      salt: "",
      passwordHash: "",
      balance: { available: 400000, locked: 0 },
      transactions: [],
    },
    {
      id: 3,
      fullName: "Dániel Varga",
      email: "collector@example.test",
      salt: "",
      passwordHash: "",
      balance: { available: 483200, locked: 16800 },
      transactions: [],
    },
  ];
  const hour = 3600000;
  const sellerIds: Record<string, number> = {
    "demo-user": 1,
    "studio-user": 2,
    "collector-user": 3,
  };
  const definitions: [string, string, string, string, number, number, number, number, string][] = [
    [
      "chair",
      "Walnut lounge chair",
      "A beautifully proportioned vintage chair in solid walnut, with a warm patina and newly woven seat.",
      "Furniture",
      15000,
      1000,
      -12,
      8,
      "studio-user",
    ],
    [
      "speaker",
      "Studio bookshelf speaker",
      "A carefully kept compact speaker with a rich, balanced sound. Fully tested and ready for a new listening corner.",
      "Electronics",
      24000,
      2000,
      -6,
      20,
      "demo-user",
    ],
    [
      "print",
      "Evening light — framed print",
      "A quiet geometric composition in terracotta and sage, presented in a natural oak frame.",
      "Art & objects",
      12000,
      1000,
      -3,
      32,
      "studio-user",
    ],
    [
      "books",
      "Collected design classics",
      "Five thoughtful volumes on architecture, typography and everyday design. Light signs of reading, complete and clean.",
      "Books",
      6000,
      500,
      -24,
      5,
      "collector-user",
    ],
    [
      "tent",
      "Weekend canvas tent",
      "A durable two-person tent for slower weekends outdoors. All poles, pegs and the original carry bag included.",
      "Outdoors",
      18000,
      1000,
      -5,
      48,
      "studio-user",
    ],
    [
      "lamp",
      "Sculptural reading lamp",
      "A gently curved table lamp with an adjustable shade and soft, warm light. A simple companion for your favourite book.",
      "Furniture",
      14000,
      1000,
      24,
      72,
      "demo-user",
    ],
    [
      "camera",
      "Pocket digital camera",
      "A compact everyday camera with charger and wrist strap. Tested, working and ready for your next walk.",
      "Electronics",
      22000,
      2000,
      8,
      56,
      "collector-user",
    ],
    [
      "vase",
      "Hand-thrown ceramic study",
      "A one-off ceramic piece with an earthy glaze and subtle hand-finished details.",
      "Art & objects",
      8000,
      500,
      -72,
      -24,
      "studio-user",
    ],
    [
      "field-guide",
      "Illustrated botanical field guide",
      "An illustrated guide to local plants with beautifully detailed plates and a clothbound cover.",
      "Books",
      4500,
      500,
      -96,
      -48,
      "collector-user",
    ],
  ];
  const lots: Lot[] = definitions.map(
    ([, title, description, tag, startingPrice, bidIncrement, start, end, seller], index) => ({
      id: index + 1,
      sellerId: sellerIds[seller],
      sellerName: users.find((user) => user.id === sellerIds[seller])!.fullName,
      title,
      description,
      startingPrice,
      bidIncrement,
      currentPrice: startingPrice,
      startsAt: new Date(now + start * hour).toISOString(),
      endsAt: new Date(now + end * hour).toISOString(),
      status: end < 0 ? "closed" : start > 0 ? "upcoming" : "active",
      tags: [tag],
      images: [{ id: index + 1, url: illustration(tag, index) }],
      bidCount: 0,
      bids: [],
    }),
  );
  lots[0].bids.push({
    id: 1,
    userId: 3,
    amount: 16000,
    time: new Date(now - hour).toISOString(),
  });
  lots[0].bidCount = 1;
  lots[0].currentPrice = 16000;
  return { version: 2, userId: null, users, lots };
}

export function createDemoApi(options: DemoOptions = {}): Api {
  const clock = options.now || Date.now;
  const subscribers = new Set<{ change: () => void; error: () => void }>();
  let observed: string | null | undefined;
  const storage = () => {
    try {
      return (
        options.storage || globalThis.localStorage || fail("Browser storage is not available.", 500)
      );
    } catch {
      return fail("Demo storage is unavailable. Enable browser storage to use the demo.", 500);
    }
  };
  function notify(): void {
    subscribers.forEach((listener) => {
      try {
        listener.change();
      } catch {
        listener.error();
      }
    });
  }
  function persist(state: State): void {
    try {
      const serialized = JSON.stringify(state);
      storage().setItem(DEMO_STORAGE_KEY, serialized);
      observed = serialized;
    } catch {
      fail(
        "Unable to save the demo. Browser storage may be full or disabled; no changes were saved.",
      );
    }
  }
  function account(state: State): Account {
    return (
      state.users.find((user) => user.id === state.userId) ||
      fail("Please sign in to continue.", 401)
    );
  }
  function lotById(state: State, id: number): Lot {
    return state.lots.find((lot) => lot.id === id) || fail("Auction not found.", 404);
  }
  function owned(state: State, lot: Lot): Account {
    const user = account(state);
    if (lot.sellerId !== user.id) fail("Only the seller can change this auction.", 403);
    return user;
  }
  function editable(state: State, lot: Lot): void {
    owned(state, lot);
    if (lot.status !== "upcoming" || Date.parse(lot.startsAt) <= clock())
      fail("Auctions can only be edited or deleted before they start.", 409);
  }
  function entry(user: Account, amount: number, description: string, time: number): void {
    user.transactions.unshift({
      id: newId(),
      amount,
      description,
      time: new Date(time).toISOString(),
    });
  }
  function finish(state: State, lot: Lot, cancel: boolean, time: number): void {
    const leader = lot.bids.at(-1);
    if (leader) {
      const buyer = state.users.find((user) => user.id === leader.userId)!;
      const reserved = reservation(leader.amount);
      buyer.balance.locked -= reserved;
      if (cancel) {
        buyer.balance.available += reserved;
        entry(buyer, reserved, `Reservation released (cancelled): ${lot.title}`, time);
      } else {
        const seller = state.users.find((user) => user.id === lot.sellerId)!;
        const fee = reserved - leader.amount;
        seller.balance.available += leader.amount;
        entry(buyer, reserved, `Reservation applied to purchase: ${lot.title}`, time);
        entry(buyer, -leader.amount, `Won: ${lot.title}`, time);
        if (fee) entry(buyer, -fee, `Buyer fee: ${lot.title}`, time);
        entry(seller, leader.amount, `Sale: ${lot.title}`, time);
      }
    }
    lot.status = cancel ? "cancelled" : "closed";
  }
  function advance(state: State): boolean {
    const now = clock();
    let changed = false;
    for (const lot of state.lots) {
      if ((lot.status === "active" || lot.status === "upcoming") && Date.parse(lot.endsAt) <= now) {
        finish(state, lot, false, Date.parse(lot.endsAt));
        changed = true;
      } else if (lot.status === "upcoming" && Date.parse(lot.startsAt) <= now) {
        lot.status = "active";
        changed = true;
      }
    }
    return changed;
  }
  function read(): State {
    let raw: string | null;
    try {
      raw = storage().getItem(DEMO_STORAGE_KEY);
    } catch {
      return fail("Unable to read demo storage. Enable browser storage to continue.", 500);
    }
    const externalChange = observed !== undefined && raw !== observed;
    if (!raw) {
      const state = seed(clock());
      persist(state);
      if (externalChange) notify();
      return state;
    }
    let state: State;
    try {
      state = JSON.parse(raw) as State;
      if (state.version !== 2 || !Array.isArray(state.users) || !Array.isArray(state.lots))
        throw new Error();
      for (const user of state.users) {
        if (
          !user.balance ||
          !Array.isArray(user.transactions) ||
          !Number.isSafeInteger(user.balance.available) ||
          !Number.isSafeInteger(user.balance.locked)
        )
          throw new Error();
      }
      for (const lot of state.lots) {
        if (!Array.isArray(lot.bids) || !Array.isArray(lot.images) || !Array.isArray(lot.tags))
          throw new Error();
      }
    } catch {
      return fail(
        "Saved demo data is invalid or incompatible. Clear this site’s demo storage to start again.",
      );
    }
    observed = raw;
    if (advance(state)) {
      persist(state);
      notify();
    } else if (externalChange) notify();
    return state;
  }
  function change<T>(operation: (state: State) => T): T {
    const state = read();
    const result = operation(state);
    persist(state);
    notify();
    return result;
  }
  function view(state: State, lot: Lot): Auction {
    const { bids: _bids, ...auction } = lot;
    return { ...auction, isLeading: !!state.userId && lot.bids.at(-1)?.userId === state.userId };
  }
  function inputValid(input: AuctionInput): AuctionInput {
    const title = input.title.trim();
    const description = input.description.trim();
    if (!title || title.length > AUCTION_NAME_MAX)
      fail(`Auction title must contain 1–${AUCTION_NAME_MAX} characters.`);
    if (!description || description.length > AUCTION_DESCRIPTION_MAX)
      fail("Description must contain 1–5,000 characters.");
    integer(input.startingPrice, "Starting price", 0);
    integer(input.bidIncrement, "Bid increment");
    if (!Number.isSafeInteger(input.startingPrice + input.bidIncrement))
      fail("Starting price plus increment is too large.");
    const starts = Date.parse(input.startsAt);
    const ends = Date.parse(input.endsAt);
    if (!Number.isFinite(starts) || !Number.isFinite(ends) || starts <= clock() || ends <= starts)
      fail("Choose a future start and an end after the start.");
    if (
      !Array.isArray(input.tags) ||
      input.tags.length > 10 ||
      input.tags.some((tag) => typeof tag !== "string" || !tag.trim() || tag.trim().length > 40)
    )
      fail("Use up to 10 tags of 1–40 characters.");
    return {
      title,
      description,
      startingPrice: input.startingPrice,
      bidIncrement: input.bidIncrement,
      startsAt: new Date(starts).toISOString(),
      endsAt: new Date(ends).toISOString(),
      tags: [...new Set(input.tags.map((tag) => tag.trim()))],
    };
  }
  function filterLots(state: State, filters: Filters): Auction[] {
    const q = filters.q?.trim().toLocaleLowerCase();
    const tags =
      filters.tags
        ?.split(",")
        .map((tag) => tag.trim().toLocaleLowerCase())
        .filter(Boolean) || [];
    const lots = state.lots.filter((lot) => {
      if (
        q &&
        !`${lot.title} ${lot.description} ${lot.tags.join(" ")}`.toLocaleLowerCase().includes(q)
      )
        return false;
      if (filters.status && lot.status !== filters.status) return false;
      if (filters.minPrice && lot.currentPrice < Number(filters.minPrice)) return false;
      if (filters.maxPrice && lot.currentPrice > Number(filters.maxPrice)) return false;
      if (filters.startsAfter && Date.parse(lot.startsAt) < Date.parse(filters.startsAfter))
        return false;
      if (filters.endsBefore && Date.parse(lot.endsAt) > Date.parse(filters.endsBefore))
        return false;
      const matches = (tag: string) => lot.tags.some((value) => value.toLocaleLowerCase() === tag);
      return !tags.length || (filters.tagMode === "all" ? tags.every(matches) : tags.some(matches));
    });
    switch (filters.sort) {
      case "priceAsc":
        lots.sort((a, b) => a.currentPrice - b.currentPrice);
        break;
      case "priceDesc":
        lots.sort((a, b) => b.currentPrice - a.currentPrice);
        break;
      case "newest":
        lots.sort((a, b) => Date.parse(b.startsAt) - Date.parse(a.startsAt));
        break;
      default: {
        const rank = (lot: Lot) =>
          lot.status === "active" ? 0 : lot.status === "upcoming" ? 1 : 2;
        lots.sort(
          (a, b) =>
            rank(a) - rank(b) ||
            (a.status === "upcoming"
              ? Date.parse(a.startsAt) - Date.parse(b.startsAt)
              : a.status === "active"
                ? Date.parse(a.endsAt) - Date.parse(b.endsAt)
                : Date.parse(b.endsAt) - Date.parse(a.endsAt)),
        );
      }
    }
    return lots.map((lot) => view(state, lot));
  }
  async function png(file: File): Promise<Uint8Array> {
    if (file.type !== "image/png" || file.size <= 0 || file.size > IMAGE_MAX_BYTES)
      fail("Images must be PNG files no larger than 5 MB.");
    const bytes = new Uint8Array(await file.arrayBuffer());
    if (![137, 80, 78, 71, 13, 10, 26, 10].every((byte, index) => bytes[index] === byte))
      fail("The selected file is not a valid PNG image.");
    return bytes;
  }

  return {
    async me() {
      const state = read();
      const user = state.users.find((value) => value.id === state.userId);
      return user ? userView(user) : null;
    },
    async login(email, password) {
      const normalized = emailAddress(email);
      const candidate = read().users.find((user) => user.email === normalized);
      if (
        !candidate ||
        !candidate.passwordHash ||
        (await digest(password, candidate.salt)) !== candidate.passwordHash
      )
        fail("Incorrect demo email or password.", 401);
      return change((state) => {
        const current = state.users.find(
          (user) => user.id === candidate.id && user.passwordHash === candidate.passwordHash,
        );
        if (!current) fail("This demo account changed. Please sign in again.");
        state.userId = current.id;
        return userView(current);
      });
    },
    async register(fullName, email, password) {
      const normalizedFullName = displayName(fullName);
      const normalizedEmail = emailAddress(email);
      passwordValid(password);
      const salt = crypto.randomUUID();
      const passwordHash = await digest(password, salt);
      return change((state) => {
        if (state.users.some((user) => user.email === normalizedEmail))
          fail("A demo account with this email already exists.", 409);
        const user: Account = {
          id: newId(),
          fullName: normalizedFullName,
          email: normalizedEmail,
          salt,
          passwordHash,
          balance: { available: 0, locked: 0 },
          transactions: [],
        };
        state.users.push(user);
        state.userId = user.id;
        return userView(user);
      });
    },
    async logout() {
      change((state) => {
        state.userId = null;
      });
    },
    async updateProfile(input) {
      const candidate = account(read());
      const fullName = displayName(input.fullName);
      const email = emailAddress(input.email);
      let passwordHash: string | undefined;
      if (input.password) {
        passwordValid(input.password);
        passwordHash = await digest(input.password, candidate.salt);
      }
      return change((state) => {
        const user = account(state);
        if (user.id !== candidate.id) fail("Your demo session changed. Please try again.");
        if (state.users.some((other) => other.id !== user.id && other.email === email))
          fail("A demo account with this email already exists.", 409);
        Object.assign(user, { fullName: fullName, email }, passwordHash ? { passwordHash } : {});
        state.lots
          .filter((lot) => lot.sellerId === user.id)
          .forEach((lot) => {
            lot.sellerName = fullName;
          });
        return userView(user);
      });
    },
    async deleteProfile() {
      change((state) => {
        const user = account(state);
        if (
          state.lots.some(
            (lot) => lot.status === "active" && lot.bids.some((bid) => bid.userId === user.id),
          )
        )
          fail(
            "Your account cannot be deleted while you have bids on active auctions, even if you have been outbid.",
          );
        for (const lot of state.lots.filter((value) => value.sellerId === user.id)) {
          if (lot.status === "active") finish(state, lot, true, clock());
          lot.sellerName = "Deleted account";
        }
        state.lots = state.lots.filter(
          (lot) => lot.sellerId !== user.id || lot.status !== "upcoming",
        );
        state.lots
          .filter((lot) => lot.sellerId === user.id)
          .forEach((lot) => {
            lot.sellerId = null;
          });
        state.users = state.users.filter((value) => value.id !== user.id);
        state.userId = null;
      });
    },
    async balance() {
      return { ...account(read()).balance };
    },
    async transfer(type, amount) {
      integer(amount, "Amount");
      if (type !== "deposits" && type !== "withdrawals") fail("Unknown transfer type.");
      change((state) => {
        const user = account(state);
        if (type === "withdrawals" && amount > user.balance.available)
          fail("Withdrawal exceeds your available balance.");
        const next = user.balance.available + (type === "deposits" ? amount : -amount);
        if (!Number.isSafeInteger(next + user.balance.locked))
          fail("The resulting balance is too large.");
        user.balance.available = next;
        entry(
          user,
          type === "deposits" ? amount : -amount,
          type === "deposits" ? "Demo deposit" : "Demo withdrawal",
          clock(),
        );
      });
    },
    async transactions() {
      return account(read()).transactions;
    },
    async auctions(filters = {}) {
      const state = read();
      return filterLots(state, filters);
    },
    async auction(id) {
      const state = read();
      return view(state, lotById(state, id));
    },
    async myAuctions() {
      const state = read();
      const user = account(state);
      return state.lots.filter((lot) => lot.sellerId === user.id).map((lot) => view(state, lot));
    },
    async myBids() {
      const state = read();
      const user = account(state);
      return state.lots
        .filter((lot) => lot.bids.some((bid) => bid.userId === user.id))
        .map((lot) => view(state, lot));
    },
    async bids(id) {
      const state = read();
      return [...lotById(state, id).bids].reverse().map(({ id: bidId, amount, time, userId }) => ({
        id: bidId,
        amount,
        time,
        isMine: userId === state.userId,
      }));
    },
    async bid(id, amount) {
      integer(amount, "Bid");
      change((state) => {
        const user = account(state);
        const lot = lotById(state, id);
        if (lot.sellerId === user.id) fail("You cannot bid on your own auction.");
        if (lot.status !== "active") fail("Bidding is only available on active auctions.");
        if (amount < lot.currentPrice + lot.bidIncrement)
          fail(`The minimum bid is ${lot.currentPrice + lot.bidIncrement} HUF.`);
        const total = reservation(amount);
        const previous = lot.bids.at(-1);
        const releasable = previous?.userId === user.id ? reservation(previous.amount) : 0;
        if (total > user.balance.available + releasable)
          fail(
            "Insufficient available funds for the bid and buyer fee. Add demo funds before bidding.",
          );
        if (previous) {
          const previousUser = state.users.find((value) => value.id === previous.userId)!;
          const previousTotal = reservation(previous.amount);
          previousUser.balance.available += previousTotal;
          previousUser.balance.locked -= previousTotal;
          entry(
            previousUser,
            previousTotal,
            `Reservation released (${previousUser.id === user.id ? "bid raised" : "outbid"}): ${lot.title}`,
            clock(),
          );
        }
        user.balance.available -= total;
        user.balance.locked += total;
        entry(user, -total, `Reserved bid and buyer fee: ${lot.title}`, clock());
        lot.bids.push({
          id: newId(),
          userId: user.id,
          amount,
          time: new Date(clock()).toISOString(),
        });
        lot.bidCount = lot.bids.length;
        lot.currentPrice = amount;
      });
    },
    async create(input) {
      const valid = inputValid(input);
      return change((state) => {
        const user = account(state);
        const lot: Lot = {
          ...valid,
          id: newId(),
          sellerId: user.id,
          sellerName: user.fullName,
          currentPrice: valid.startingPrice,
          status: "upcoming",
          bidCount: 0,
          bids: [],
          images: [],
        };
        state.lots.unshift(lot);
        return view(state, lot);
      });
    },
    async update(id, input) {
      const valid = inputValid(input);
      return change((state) => {
        const lot = lotById(state, id);
        editable(state, lot);
        Object.assign(lot, valid, { currentPrice: valid.startingPrice });
        return view(state, lot);
      });
    },
    async action(id, action) {
      change((state) => {
        const lot = lotById(state, id);
        owned(state, lot);
        if (action === "delete") {
          editable(state, lot);
          state.lots = state.lots.filter((value) => value.id !== id);
        } else {
          if (action !== "cancel" && action !== "close") fail("Unknown auction action.");
          if (lot.status !== "active") fail("Only active auctions can be closed or cancelled.");
          finish(state, lot, action === "cancel", clock());
          lot.endsAt = new Date(clock()).toISOString();
        }
      });
    },
    async upload(id, file) {
      const candidate = read();
      const user = account(candidate);
      editable(candidate, lotById(candidate, id));
      const bytes = await png(file);
      let binary = "";
      for (let offset = 0; offset < bytes.length; offset += 8192)
        binary += String.fromCharCode(...bytes.subarray(offset, offset + 8192));
      const image: AuctionImage = {
        id: newId(),
        url: `data:image/png;base64,${btoa(binary)}`,
      };
      return change((state) => {
        if (account(state).id !== user.id) fail("Your demo session changed. Please try again.");
        const lot = lotById(state, id);
        editable(state, lot);
        lot.images.push(image);
        return image;
      });
    },
    async removeImage(id, imageId) {
      change((state) => {
        const lot = lotById(state, id);
        editable(state, lot);
        if (!lot.images.some((image) => image.id === imageId)) fail("Image not found.", 404);
        lot.images = lot.images.filter((image) => image.id !== imageId);
      });
    },
    async suggest(files) {
      account(read());
      await Promise.all(files.map(png));
      const subject =
        files[0]?.name
          .replace(/\.png$/i, "")
          .replace(/[_-]+/g, " ")
          .trim()
          .slice(0, 80) || "A thoughtfully collected object";
      return {
        title: subject.charAt(0).toUpperCase() + subject.slice(1),
        description: `Demo suggestion (not AI-generated): ${subject}. Add the item's condition, dimensions and collection details before publishing.`,
        tags: [],
      };
    },
    async aiStatus() {
      account(read());
      return { available: true };
    },
    subscribe(_id, _filters, onChange, onError) {
      const listener = { change: onChange, error: onError };
      subscribers.add(listener);
      const refresh = () => {
        try {
          read();
        } catch {
          onError();
        }
      };
      refresh();
      const handleStorage = (event: StorageEvent) => {
        if (event.key === DEMO_STORAGE_KEY || event.key === null) refresh();
      };
      if (typeof window !== "undefined") window.addEventListener("storage", handleStorage);
      const timer = setInterval(refresh, 1000);
      return () => {
        clearInterval(timer);
        subscribers.delete(listener);
        if (typeof window !== "undefined") window.removeEventListener("storage", handleStorage);
      };
    },
  };
}
