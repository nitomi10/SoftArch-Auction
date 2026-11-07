import { useEffect, useState, type FormEvent } from "react";
import { Link, Navigate, useLocation, useNavigate, useSearchParams } from "react-router-dom";
import { ArrowDownLeft, ArrowRight, ArrowUpRight, Check, Plus, Wallet } from "lucide-react";
import { api, isDemo } from "./api";
import {
  AuctionCard,
  date,
  Empty,
  ErrorBox,
  LoadState,
  message,
  money,
  PageHeading,
  useAccount,
  useLoad,
} from "./shared";

export function Auth({ register = false }: { register?: boolean }) {
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const account = useAccount();
  const navigate = useNavigate();
  const location = useLocation();
  const from =
    typeof location.state?.from === "string" &&
    location.state.from.startsWith("/") &&
    !location.state.from.startsWith("//") &&
    !["/login", "/register"].includes(location.state.from)
      ? location.state.from
      : "/";
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true);
    setError("");
    const data = new FormData(event.currentTarget);
    try {
      if (register)
        await api.register(
          String(data.get("name")).trim(),
          String(data.get("email")).trim(),
          String(data.get("password")),
        );
      else await api.login(String(data.get("email")).trim(), String(data.get("password")));
      await account.refresh();
      account.notify(
        register ? "Your account is ready. Welcome to Auction House." : "Welcome back.",
      );
      navigate(from, { replace: true });
    } catch (error) {
      setError(message(error));
    } finally {
      setBusy(false);
    }
  }
  if (account.user) return <Navigate to={from} replace />;
  return (
    <div className="auth-layout">
      <div className="auth-copy">
        <p className="eyebrow">WELCOME TO AUCTION HOUSE</p>
        <h1>
          {register ? (
            <>
              Your next chapter
              <br />
              starts here.
            </>
          ) : (
            <>
              Good to have
              <br />
              you back.
            </>
          )}
        </h1>
        <p>
          Thoughtful finds. Honest details.
          <br />A simpler way to buy and sell.
        </p>
        <div className="auth-quote">
          “Not everything needs to be new.
          <br />
          Some things just need to be found.”
        </div>
      </div>
      <section className="panel auth-panel">
        <h2>{register ? "Create an account" : "Sign in"}</h2>
        <p className="muted">
          {register ? "Make yourself at home." : "Pick up where you left off."}
        </p>
        {isDemo && !register && (
          <div className="notice">
            <strong>Try the demo account</strong>
            <br />
            Email: demo@example.com
            <br />
            Password: demo1234
            <br />
            <span className="small">Demo accounts only. Do not enter a real password.</span>
          </div>
        )}
        {isDemo && register && (
          <p className="notice">
            This account stays in this browser. Use a made-up email and a password you don't use
            elsewhere.
          </p>
        )}
        <form onSubmit={submit} key={register ? "register" : "login"}>
          {register && (
            <label>
              Full name
              <input name="name" autoComplete="name" required maxLength={100} />
            </label>
          )}
          <label>
            Email address
            <input
              name="email"
              type="email"
              autoComplete="email"
              required
              defaultValue={!register && isDemo ? "demo@example.com" : ""}
            />
          </label>
          <label>
            Password
            <input
              name="password"
              type="password"
              autoComplete={register ? "new-password" : "current-password"}
              required
              minLength={register ? 8 : undefined}
              defaultValue={!register && isDemo ? "demo1234" : ""}
            />
            {register && <span className="field-help">At least 8 characters.</span>}
          </label>
          <ErrorBox error={error} />
          <button className="button full-width" type="submit" disabled={busy}>
            {busy ? "Please wait..." : register ? "Create account" : "Sign in"}
            <ArrowRight size={17} />
          </button>
        </form>
        <p className="auth-switch">
          {register ? "Already at home here?" : "New around here?"}{" "}
          <Link to={register ? "/login" : "/register"} state={{ from }}>
            {register ? "Sign in" : "Create an account"}
          </Link>
        </p>
      </section>
    </div>
  );
}

export function MyAuctions() {
  const [params, setParams] = useSearchParams();
  const tab = params.get("tab") === "bids" ? "bids" : "selling";
  const result = useLoad(() => (tab === "selling" ? api.myAuctions() : api.myBids()), [tab]);
  return (
    <div className="page-content">
      <div className="heading-with-action">
        <PageHeading eyebrow="YOUR LITTLE CORNER" title="My auctions">
          <p className="muted">The things you're passing on. The things you're hoping to find.</p>
        </PageHeading>
        <Link to="/sell" className="button">
          <Plus size={17} />
          Create an auction
        </Link>
      </div>
      <div className="category-tabs account-tabs">
        <button
          aria-pressed={tab === "selling"}
          className={tab === "selling" ? "active" : ""}
          onClick={() => setParams({ tab: "selling" })}
        >
          I'm selling
        </button>
        <button
          aria-pressed={tab === "bids"}
          className={tab === "bids" ? "active" : ""}
          onClick={() => setParams({ tab: "bids" })}
        >
          I've bid on
        </button>
      </div>
      <LoadState {...result} retry={result.reload}>
        {result.data?.length ? (
          <div className="auction-grid">
            {result.data.map((auction) => (
              <div key={auction.id}>
                {tab === "bids" && (
                  <div className={`bid-standing ${auction.isLeading ? "leading" : ""}`}>
                    {auction.isLeading ? (
                      <>
                        <Check size={16} />
                        {auction.status === "closed"
                          ? "You won"
                          : auction.status === "cancelled"
                            ? "Cancelled · funds released"
                            : "You're leading"}
                      </>
                    ) : auction.status === "active" ? (
                      "You've been outbid"
                    ) : (
                      "Bidding ended"
                    )}
                  </div>
                )}
                <AuctionCard auction={auction} />
              </div>
            ))}
          </div>
        ) : (
          <Empty title={tab === "selling" ? "Room for a new story" : "Your first find is waiting"}>
            <p>
              {tab === "selling"
                ? "List something you no longer need and let someone else love it."
                : "Explore the marketplace and place your first bid."}
            </p>
            <Link className="button" to={tab === "selling" ? "/sell" : "/"}>
              {tab === "selling" ? "Create an auction" : "Discover auctions"}
            </Link>
          </Empty>
        )}
      </LoadState>
    </div>
  );
}

export function Finance() {
  const { balance, refresh, notify } = useAccount();
  const result = useLoad(async () => {
    const [transactions] = await Promise.all([api.transactions(), refresh()]);
    return transactions;
  }, []);
  const [type, setType] = useState<"deposits" | "withdrawals">("deposits");
  const [amount, setAmount] = useState("10000");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function submit(event: FormEvent) {
    event.preventDefault();
    setError("");
    const value = Number(amount);
    if (!Number.isSafeInteger(value) || value <= 0) {
      setError("Enter a positive, whole amount in HUF.");
      return;
    }
    if (type === "withdrawals" && balance && value > balance.available) {
      setError("You can only withdraw from your available balance.");
      return;
    }
    setBusy(true);
    try {
      await api.transfer(type, value);
      await refresh();
      result.reload();
      notify(
        `${money(value)} ${type === "deposits" ? "added to" : "withdrawn from"} your balance.`,
      );
    } catch (error) {
      setError(message(error));
    } finally {
      setBusy(false);
    }
  }
  return (
    <div className="page-content">
      <PageHeading eyebrow="KEEP THINGS SIMPLE" title="Your balance">
        <p className="muted">Everything you need to bid, in one place.</p>
      </PageHeading>
      <div className="finance-layout">
        <div>
          <div className="balance-cards">
            <section className="balance-card available">
              <Wallet size={23} />
              <span>Available to use</span>
              <strong>{balance ? money(balance.available) : "Loading..."}</strong>
              <p>Ready for your next find.</p>
            </section>
            <section className="balance-card locked">
              <span className="lock-symbol" aria-hidden="true">
                ↗
              </span>
              <span>Reserved for bids</span>
              <strong>{balance ? money(balance.locked) : "Loading..."}</strong>
              <p>Released if you are outbid or an auction is cancelled.</p>
            </section>
          </div>
          <div className="notice">
            <strong>How reservations work</strong>
            <p>
              When you bid, the bid amount and buyer fee move from available to reserved. If you
              win, that reservation pays for your purchase. If you're outbid, it returns to your
              available balance.
            </p>
          </div>
        </div>
        <section className="panel transfer-panel">
          <h2>Manage your funds</h2>
          <p className="muted small">
            No cards or bank details needed. Deposits and withdrawals simply change your balance.
          </p>
          <div className="segmented-control">
            <button
              type="button"
              className={type === "deposits" ? "active" : ""}
              onClick={() => {
                setType("deposits");
                setError("");
              }}
            >
              Add funds
            </button>
            <button
              type="button"
              className={type === "withdrawals" ? "active" : ""}
              onClick={() => {
                setType("withdrawals");
                setError("");
              }}
            >
              Withdraw
            </button>
          </div>
          <form onSubmit={submit}>
            <label>
              Amount (HUF)
              <input
                type="number"
                required
                min="1"
                max="1000000000"
                step="1"
                value={amount}
                onChange={(event) => setAmount(event.target.value)}
              />
            </label>
            <ErrorBox error={error} />
            <button className="button full-width" disabled={busy} type="submit">
              {busy
                ? "Updating balance..."
                : type === "deposits"
                  ? "Add to balance"
                  : "Withdraw funds"}
              {type === "deposits" ? <ArrowDownLeft size={17} /> : <ArrowUpRight size={17} />}
            </button>
          </form>
        </section>
      </div>
      <section className="panel history-panel">
        <div className="section-heading">
          <h2>Balance activity</h2>
          <button className="text-button" onClick={result.reload}>
            Refresh
          </button>
        </div>
        <LoadState {...result} retry={result.reload}>
          {result.data?.length ? (
            <div className="table-scroll">
              <table>
                <thead>
                  <tr>
                    <th>Activity</th>
                    <th>Date</th>
                    <th className="numeric">Amount</th>
                  </tr>
                </thead>
                <tbody>
                  {result.data.map((transaction) => (
                    <tr key={transaction.id}>
                      <td>{transaction.description}</td>
                      <td>{date(transaction.time)}</td>
                      <td className={`numeric ${transaction.amount > 0 ? "positive" : ""}`}>
                        {transaction.amount > 0 ? "+" : ""}
                        {money(transaction.amount)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <Empty title="A clean slate">
              <p>Your deposits, withdrawals, bid reservations, and settlements will appear here.</p>
            </Empty>
          )}
        </LoadState>
      </section>
    </div>
  );
}

export function Profile() {
  const { user, refresh, notify, signOut } = useAccount();
  const [name, setName] = useState(user?.name || "");
  const [email, setEmail] = useState(user?.email || "");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [deleteError, setDeleteError] = useState("");
  const [busy, setBusy] = useState(false);
  const navigate = useNavigate();
  useEffect(() => {
    setName(user?.name || "");
    setEmail(user?.email || "");
  }, [user?.name, user?.email]);
  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError("");
    if (!name.trim()) {
      setError("Please enter your name.");
      setBusy(false);
      return;
    }
    try {
      await api.updateProfile({
        name: name.trim(),
        email: email.trim(),
        ...(password ? { password } : {}),
      });
      await refresh();
      setPassword("");
      notify("Your account details have been saved.");
    } catch (error) {
      setError(message(error));
    } finally {
      setBusy(false);
    }
  }
  async function remove() {
    if (
      !window.confirm(
        "Delete your account permanently? Your upcoming auctions will be deleted and your active auctions cancelled. This cannot be undone.",
      )
    )
      return;
    setBusy(true);
    setDeleteError("");
    try {
      await api.deleteProfile();
      await refresh();
      notify("Your account has been deleted.");
      navigate("/");
    } catch (error) {
      setDeleteError(message(error));
    } finally {
      setBusy(false);
    }
  }
  return (
    <div className="page-content narrow-page">
      <PageHeading eyebrow="MAKE YOURSELF AT HOME" title="Account settings">
        <p className="muted">Keep your details up to date.</p>
        <button className="text-button" type="button" onClick={signOut}>
          Sign out of your account
        </button>
      </PageHeading>
      <section className="panel">
        <h2>Your details</h2>
        <form onSubmit={save}>
          <label>
            Full name
            <input
              required
              autoComplete="name"
              value={name}
              onChange={(event) => setName(event.target.value)}
              maxLength={100}
            />
          </label>
          <label>
            Email address
            <input
              required
              type="email"
              autoComplete="email"
              value={email}
              onChange={(event) => setEmail(event.target.value)}
            />
          </label>
          <label>
            New password
            <input
              type="password"
              autoComplete="new-password"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              minLength={8}
            />
            <span className="field-help">
              Leave blank to keep your current password. Otherwise use at least 8 characters.
            </span>
          </label>
          {isDemo && (
            <p className="notice small">Demo only: don't use real personal details or passwords.</p>
          )}
          <ErrorBox error={error} />
          <button className="button" disabled={busy}>
            {busy ? "Saving..." : "Save changes"}
          </button>
        </form>
      </section>
      <section className="panel danger-panel">
        <h2>Close your account</h2>
        <p>
          You cannot delete your account while an auction you've bid on is still active, even if
          you've been outbid. Deletion cancels your active listings and refunds their bidders.
        </p>
        <ErrorBox error={deleteError} />
        <button className="button danger-outline" disabled={busy} onClick={remove}>
          Delete my account
        </button>
      </section>
    </div>
  );
}
