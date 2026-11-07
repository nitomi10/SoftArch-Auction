import {
  createContext,
  useContext,
  useEffect,
  useRef,
  useState,
  type DependencyList,
  type ReactNode,
} from "react";
import { Link } from "react-router-dom";
import { ArrowUpRight, Image as ImageIcon } from "lucide-react";
import type { Auction, Balance, User } from "./types";

export const money = (value: number) =>
  new Intl.NumberFormat("en-HU", {
    style: "currency",
    currency: "HUF",
    maximumFractionDigits: 0,
  }).format(value);
export const date = (value: string) =>
  new Intl.DateTimeFormat("en-GB", { dateStyle: "medium", timeStyle: "short" }).format(
    new Date(value),
  );
export const message = (error: unknown) =>
  error instanceof Error ? error.message : "Something went wrong. Please try again.";
export const minimumBid = (auction: Auction) => auction.currentPrice + auction.bidIncrement;
export const AppContext = createContext<{
  user: User | null;
  balance: Balance | null;
  refresh: () => Promise<void>;
  notify: (text: string) => void;
  signOut: () => Promise<void>;
}>({
  user: null,
  balance: null,
  refresh: async () => {},
  notify: () => {},
  signOut: async () => {},
});
export const useAccount = () => useContext(AppContext);

export function useLoad<T>(loader: () => Promise<T>, dependencies: DependencyList) {
  const [data, setData] = useState<T>();
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [version, setVersion] = useState(0);
  const loaderRef = useRef(loader);
  loaderRef.current = loader;
  useEffect(() => {
    let active = true;
    setLoading(true);
    setError("");
    void loaderRef
      .current()
      .then((value) => {
        if (active) setData(value);
      })
      .catch((error) => {
        if (active) setError(message(error));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [...dependencies, version]);
  return { data, error, loading, reload: () => setVersion((value) => value + 1) };
}

export function ErrorBox({ error }: { error: string }) {
  return error ? (
    <div className="error-box" role="alert">
      {error}
    </div>
  ) : null;
}

export function LoadState({
  loading,
  error,
  retry,
  children,
}: {
  loading: boolean;
  error: string;
  retry: () => void;
  children: ReactNode;
}) {
  if (error)
    return (
      <div>
        <ErrorBox error={error} />
        <button className="button secondary" onClick={retry}>
          Try again
        </button>
      </div>
    );
  if (loading)
    return (
      <p className="loading" role="status">
        Loading, please wait...
      </p>
    );
  return <>{children}</>;
}

export function Empty({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="empty">
      <ImageIcon size={28} />
      <h3>{title}</h3>
      <div className="muted">{children}</div>
    </div>
  );
}

export function Status({ auction }: { auction: Auction }) {
  return (
    <span className={`status ${auction.status}`}>
      <span aria-hidden="true" />
      {auction.status === "active"
        ? "Live auction"
        : auction.status === "upcoming"
          ? "Coming soon"
          : auction.status === "cancelled"
            ? "Cancelled"
            : "Closed"}
    </span>
  );
}

export function Timing({ auction }: { auction: Auction }) {
  if (auction.status === "cancelled") return <>Auction cancelled</>;
  const upcoming = auction.status === "upcoming";
  return (
    <>
      {upcoming ? "Starts" : auction.status === "closed" ? "Ended" : "Ends"}{" "}
      <time dateTime={upcoming ? auction.startsAt : auction.endsAt}>
        {date(upcoming ? auction.startsAt : auction.endsAt)}
      </time>
    </>
  );
}

export function AuctionCard({ auction }: { auction: Auction }) {
  return (
    <article className="auction-card">
      <Link
        to={`/auctions/${auction.id}`}
        className="card-image"
        aria-label={`View ${auction.name}`}
      >
        {auction.images[0] ? (
          <img src={auction.images[0].url} alt={auction.name} loading="lazy" />
        ) : (
          <ImageIcon size={48} />
        )}
        <Status auction={auction} />
      </Link>
      <div className="card-body">
        <span className="eyebrow">{auction.tags[0] || "Unique finds"}</span>
        <h3>
          <Link to={`/auctions/${auction.id}`}>{auction.name}</Link>
        </h3>
        <p className="card-description">{auction.description}</p>
        <p className="seller">Offered by {auction.sellerName}</p>
        <div className="card-price">
          <div>
            <span className="muted small">
              {auction.bidCount ? "Current bid" : "Starting price"}
            </span>
            <strong>{money(auction.currentPrice)}</strong>
          </div>
          <span className="muted small">
            {auction.bidCount} {auction.bidCount === 1 ? "bid" : "bids"}{" "}
            <ArrowUpRight size={16} aria-hidden="true" />
          </span>
        </div>
        <div className="card-time">
          <Timing auction={auction} />
        </div>
      </div>
    </article>
  );
}

export function PageHeading({
  eyebrow,
  title,
  children,
}: {
  eyebrow?: string;
  title: string;
  children?: ReactNode;
}) {
  return (
    <div className="page-heading">
      <div>
        {eyebrow && <p className="eyebrow">{eyebrow}</p>}
        <h1>{title}</h1>
        {children}
      </div>
    </div>
  );
}
