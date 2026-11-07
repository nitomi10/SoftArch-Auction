import { useEffect, useState, type FormEvent } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, ArrowRight, Check, Clock, Image as ImageIcon, ShieldCheck } from "lucide-react";
import { api } from "./api";
import {
  AuctionCard,
  date,
  Empty,
  ErrorBox,
  LoadState,
  message,
  minimumBid,
  money,
  Status,
  Timing,
  useAccount,
  useLoad,
} from "./shared";
import type { Auction } from "./types";

export function AuctionDetail() {
  const { id = "" } = useParams();
  const navigate = useNavigate();
  const account = useAccount();
  const result = useLoad(async () => {
    const [auction, bids] = await Promise.all([api.auction(id), api.bids(id)]);
    const similar = (await api.auctions({ tags: auction.tags.join(","), tagMode: "or" }))
      .filter((item) => item.id !== id)
      .slice(0, 3);
    return { auction, bids, similar };
  }, [id, account.user?.id]);
  const [selectedImage, setSelectedImage] = useState(0);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [liveError, setLiveError] = useState(false);
  useEffect(() => {
    setSelectedImage(0);
    setLiveError(false);
    return api.subscribe(
      id,
      {},
      () => {
        result.reload();
        setLiveError(false);
        void account.refresh().catch((error) => setError(message(error)));
      },
      () => setLiveError(true),
    );
  }, [id]);

  async function sellerAction(action: "cancel" | "close" | "delete") {
    const prompt =
      action === "cancel"
        ? "Cancel this auction? Any locked bid will be returned to its bidder."
        : action === "close"
          ? "Close this auction now? The current highest bid will win. This cannot be undone."
          : "Permanently delete this upcoming auction?";
    if (!window.confirm(prompt)) return;
    setBusy(true);
    setError("");
    try {
      await api.action(id, action);
      await account.refresh();
      account.notify(
        action === "delete"
          ? "Auction deleted."
          : action === "cancel"
            ? "Auction cancelled. Locked funds have been released."
            : "Auction closed.",
      );
      if (action === "delete") navigate("/my-auctions");
      else result.reload();
    } catch (error) {
      setError(message(error));
    } finally {
      setBusy(false);
    }
  }
  return (
    <div className="page-content">
      <Link className="back-link" to="/">
        <ArrowLeft size={16} /> Back to discoveries
      </Link>
      <LoadState {...result} retry={result.reload}>
        {result.data &&
          (() => {
            const { auction, bids, similar } = result.data;
            const owner = account.user?.id === auction.sellerId;
            return (
              <>
                <div className="detail-grid">
                  <div className="detail-visual">
                    <div className="detail-image">
                      {auction.images[selectedImage] ? (
                        <img
                          src={auction.images[selectedImage].url}
                          alt={`${auction.name}, view ${selectedImage + 1}`}
                        />
                      ) : (
                        <ImageIcon size={64} />
                      )}
                    </div>
                    {auction.images.length > 1 && (
                      <div className="image-thumbnails" aria-label="Item photos">
                        {auction.images.map((image, index) => (
                          <button
                            key={image.id}
                            aria-label={`View photo ${index + 1}`}
                            aria-pressed={selectedImage === index}
                            onClick={() => setSelectedImage(index)}
                          >
                            <img src={image.url} alt="" />
                          </button>
                        ))}
                      </div>
                    )}
                    <div className="panel description-panel">
                      <h2>Every item has a story</h2>
                      <p className="preserve-lines">{auction.description}</p>
                      <div className="tags">
                        {auction.tags.map((tag) => (
                          <Link key={tag} to={`/?tags=${encodeURIComponent(tag)}`}>
                            {tag}
                          </Link>
                        ))}
                      </div>
                    </div>
                  </div>
                  <div className="detail-summary">
                    <Status auction={auction} />
                    <h1>{auction.name}</h1>
                    <p className="muted">
                      Offered by <strong>{auction.sellerName}</strong>
                      {owner && " (you)"}
                    </p>
                    <div className="bid-panel">
                      <div className="price-label">
                        {auction.bidCount ? "Current highest bid" : "Starting price"}
                      </div>
                      <div className="detail-price">{money(auction.currentPrice)}</div>
                      <p className="muted small">
                        {auction.bidCount} {auction.bidCount === 1 ? "bid" : "bids"} &middot;{" "}
                        {money(auction.bidIncrement)} minimum increment
                      </p>
                      <div className="detail-time">
                        <Clock size={17} />
                        <Timing auction={auction} />
                      </div>
                      {auction.isLeading && (
                        <p className="leading">
                          <Check size={17} />
                          {auction.status === "closed"
                            ? "You won this auction."
                            : auction.status === "active"
                              ? "You're the highest bidder."
                              : "Your bid was released."}
                        </p>
                      )}
                      {auction.status === "active" &&
                        !owner &&
                        (account.user ? (
                          <BidForm
                            auction={auction}
                            onSuccess={() => {
                              result.reload();
                            }}
                          />
                        ) : (
                          <Link
                            className="button full-width"
                            to="/login"
                            state={{ from: `/auctions/${id}` }}
                          >
                            Sign in to place a bid <ArrowRight size={17} />
                          </Link>
                        ))}
                      {auction.status === "upcoming" && (
                        <p className="notice">
                          Bidding opens on {date(auction.startsAt)}. Come back then to make your
                          offer.
                        </p>
                      )}
                      {(auction.status === "closed" || auction.status === "cancelled") && (
                        <p className="notice">
                          {auction.status === "cancelled"
                            ? "This auction was cancelled. No payment is due."
                            : auction.bidCount
                              ? "Bidding has ended. The highest bidder wins."
                              : "This auction ended without any bids."}
                        </p>
                      )}
                      {owner && (auction.status === "upcoming" || auction.status === "active") && (
                        <div className="owner-actions">
                          <p className="eyebrow">YOUR LISTING</p>
                          {auction.status === "upcoming" && (
                            <>
                              <Link
                                className="button secondary full-width"
                                to={`/auctions/${id}/edit`}
                              >
                                Edit auction
                              </Link>
                              <button
                                className="text-button danger"
                                disabled={busy}
                                onClick={() => sellerAction("delete")}
                              >
                                Delete upcoming auction
                              </button>
                            </>
                          )}
                          {auction.status === "active" && (
                            <>
                              <button
                                className="button full-width"
                                disabled={busy}
                                onClick={() => sellerAction("close")}
                              >
                                Close auction & settle bids
                              </button>
                              <button
                                className="text-button danger"
                                disabled={busy}
                                onClick={() => sellerAction("cancel")}
                              >
                                Cancel & refund bidder
                              </button>
                            </>
                          )}
                        </div>
                      )}
                      <ErrorBox error={error} />
                    </div>
                    <div className="trust-note">
                      <ShieldCheck size={21} />
                      <p>
                        Know what you're bidding.
                        <br />
                        <span className="muted">
                          Buyer fee: {Math.round(auction.commissionRate * 100)}%. The full amount is
                          shown before you confirm.
                        </span>
                      </p>
                    </div>
                    <div className="auction-facts">
                      <div>
                        <span>Starts</span>
                        <strong>{date(auction.startsAt)}</strong>
                      </div>
                      <div>
                        <span>Ends</span>
                        <strong>{date(auction.endsAt)}</strong>
                      </div>
                      <div>
                        <span>Starting price</span>
                        <strong>{money(auction.startingPrice)}</strong>
                      </div>
                    </div>
                  </div>
                </div>
                {liveError && (
                  <p className="warning" role="status">
                    Live updates are disconnected. The bid will still be checked by the server.{" "}
                    <button className="text-button" onClick={result.reload}>
                      Refresh details
                    </button>
                  </p>
                )}
                <section className="panel history-panel">
                  <div className="section-heading">
                    <h2>Bid history</h2>
                    <span className="muted small">Bidder identities stay private</span>
                  </div>
                  {bids.length ? (
                    <div className="table-scroll">
                      <table>
                        <thead>
                          <tr>
                            <th>Bidder</th>
                            <th>Time</th>
                            <th className="numeric">Amount</th>
                          </tr>
                        </thead>
                        <tbody>
                          {[...bids]
                            .sort((a, b) => Date.parse(b.time) - Date.parse(a.time))
                            .map((bid) => (
                              <tr key={bid.id}>
                                <td>{bid.isMine ? "You" : "Anonymous bidder"}</td>
                                <td>{date(bid.time)}</td>
                                <td className="numeric">{money(bid.amount)}</td>
                              </tr>
                            ))}
                        </tbody>
                      </table>
                    </div>
                  ) : (
                    <Empty title="The story starts with a bid">
                      <p>No bids have been placed yet.</p>
                    </Empty>
                  )}
                </section>
                {similar.length > 0 && (
                  <section className="similar-section">
                    <div className="section-heading">
                      <div>
                        <p className="eyebrow">KEEP LOOKING</p>
                        <h2>A few more things you might like</h2>
                      </div>
                      <Link className="inline-link" to="/">
                        All auctions <ArrowRight size={16} />
                      </Link>
                    </div>
                    <div className="auction-grid">
                      {similar.map((item) => (
                        <AuctionCard key={item.id} auction={item} />
                      ))}
                    </div>
                  </section>
                )}
              </>
            );
          })()}
      </LoadState>
    </div>
  );
}

function BidForm({ auction, onSuccess }: { auction: Auction; onSuccess: () => void }) {
  const { balance, refresh, notify } = useAccount();
  const minimum = minimumBid(auction);
  const [amount, setAmount] = useState(String(minimum));
  const [review, setReview] = useState(false);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const value = Number(amount);
  const fee = Math.ceil(value * auction.commissionRate);
  const total = value + fee;
  const previousHold = auction.isLeading
    ? auction.currentPrice + Math.ceil(auction.currentPrice * auction.commissionRate)
    : 0;
  const canAfford = balance && total <= balance.available + previousHold;
  useEffect(() => {
    setAmount(String(minimum));
    setReview(false);
  }, [auction.id, minimum]);
  async function submit(event: FormEvent) {
    event.preventDefault();
    setError("");
    if (!Number.isSafeInteger(value) || value < minimum) {
      setError(`Your bid must be a whole number of at least ${money(minimum)}.`);
      return;
    }
    if (!canAfford) {
      setError("Insufficient available balance. Add funds before bidding.");
      return;
    }
    if (!review) {
      setReview(true);
      return;
    }
    setBusy(true);
    try {
      await api.bid(auction.id, value);
      await refresh();
      notify("Bid placed. Your bid and buyer fee are now reserved.");
      setReview(false);
      onSuccess();
    } catch (error) {
      setError(message(error));
      onSuccess();
    } finally {
      setBusy(false);
    }
  }
  return (
    <form className="bid-form" onSubmit={submit}>
      <label htmlFor="bid-amount">Your bid (HUF)</label>
      <input
        id="bid-amount"
        type="number"
        min={minimum}
        step="1"
        required
        value={amount}
        onChange={(event) => {
          setAmount(event.target.value);
          setReview(false);
        }}
      />
      <p className="small muted">Minimum bid: {money(minimum)}</p>
      <div className="cost-breakdown">
        <div>
          <span>Buyer fee ({auction.commissionRate * 100}%)</span>
          <span>{money(Number.isFinite(fee) ? fee : 0)}</span>
        </div>
        <div>
          <strong>Total reserved</strong>
          <strong>{money(Number.isFinite(total) ? total : 0)}</strong>
        </div>
        <div>
          <span>Available balance</span>
          <span>{balance ? money(balance.available) : "Loading..."}</span>
        </div>
      </div>
      {review && (
        <p className="notice" role="status">
          Confirm your bid of <strong>{money(value)}</strong>. A total of{" "}
          <strong>{money(total)}</strong> will be reserved until you are outbid or the auction ends.
          {previousHold > 0 && " Your existing reservation will be replaced."}
        </p>
      )}
      <ErrorBox error={error} />
      {balance && !canAfford && (
        <p className="small">
          <Link to="/finance">Add funds to your balance</Link> to cover this bid and its fee.
        </p>
      )}
      <button className="button full-width" disabled={busy || !balance} type="submit">
        {busy ? "Placing bid..." : review ? "Confirm bid" : "Review your bid"}
        <ArrowRight size={17} />
      </button>
      {review && (
        <button className="text-button" type="button" onClick={() => setReview(false)}>
          Go back
        </button>
      )}
    </form>
  );
}
