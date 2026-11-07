import { useEffect, useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { ArrowRight, Search, SlidersHorizontal, X } from "lucide-react";
import { api } from "./api";
import type { Filters } from "./types";
import { AuctionCard, Empty, LoadState, useLoad } from "./shared";

const categories = ["All finds", "Furniture", "Electronics", "Art & objects", "Books", "Outdoors"];
const pageSize = 6;

export function Browse() {
  const [params, setParams] = useSearchParams();
  const [advanced, setAdvanced] = useState(false);
  const [search, setSearch] = useState(params.get("q") || "");
  const [liveError, setLiveError] = useState(false);
  const filters: Filters = Object.fromEntries(params.entries());
  const key = params.toString();
  const result = useLoad(() => api.auctions(filters), [key]);
  const page = Math.max(1, Number(params.get("page")) || 1);
  const auctions = result.data || [];
  const pageCount = Math.max(1, Math.ceil(auctions.length / pageSize));
  const currentPage = Math.min(page, pageCount);
  useEffect(() => {
    setLiveError(false);
    return api.subscribe(
      null,
      filters,
      () => {
        setLiveError(false);
        result.reload();
      },
      () => setLiveError(true),
    );
  }, [key]);
  useEffect(() => setSearch(params.get("q") || ""), [key]);
  function update(name: string, value: string) {
    const next = new URLSearchParams(params);
    if (value) next.set(name, value);
    else next.delete(name);
    if (name !== "page") next.delete("page");
    setParams(next);
  }
  function applyFilters(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const next = new URLSearchParams(params);
    for (const [key, value] of data) {
      if (value) next.set(key, String(value));
      else next.delete(key);
    }
    next.delete("page");
    setParams(next);
  }
  return (
    <>
      <section className="hero">
        <div className="hero-copy">
          <p className="eyebrow">
            <span className="tiny-rule" /> THE NEXT CHAPTER STARTS HERE
          </p>
          <h1>
            Good things deserve
            <br />a second story.
          </h1>
          <p>
            Find something with character. Make it yours.
            <br className="desktop-break" /> A thoughtful place to buy and sell, one bid at a time.
          </p>
          <a className="button" href="#discover">
            Explore the auctions <ArrowRight size={17} />
          </a>
          <div className="hero-note">
            <span className="dot" /> Real-time bidding <span className="note-divider" /> Clear
            prices. No surprises.
          </div>
        </div>
        <div className="hero-art" aria-hidden="true">
          <div className="art-label">THE EVERYDAY, EXCEPTIONAL.</div>
          <div className="art-circle" />
          <svg viewBox="0 0 420 300" role="presentation">
            <ellipse cx="227" cy="266" rx="136" ry="15" fill="#c6bcaa" opacity=".45" />
            <path
              d="M142 246l-10 35m137-35l12 35"
              stroke="#674b35"
              strokeWidth="9"
              strokeLinecap="round"
            />
            <path d="M123 131q-3-34 25-35h109q25 0 22 35l-10 82H135z" fill="#b46b43" />
            <path d="M133 143q-2-29 20-29h96q20 0 18 29l-7 58H140z" fill="#c98256" />
            <path
              d="M112 202q-11-3-14 11l-2 26q0 12 16 12h172q13 0 11-13l-4-25q-3-12-15-10z"
              fill="#a65c38"
            />
            <path
              d="M105 196v36m180-36v36"
              stroke="#674b35"
              strokeWidth="13"
              strokeLinecap="round"
            />
            <path
              d="M320 260v-73m-22 8q-8-35 22-38q29 8 19 38z"
              fill="#69765b"
              stroke="#69765b"
              strokeWidth="6"
            />
            <path d="M299 230h43l-7 40h-29z" fill="#d0a67e" />
            <path d="M62 248h29v19H62z" fill="#244b3e" />
            <path d="M58 239h38v10H58z" fill="#b79b72" />
          </svg>
          <span className="art-caption">
            Objects with a past.
            <br />
            <em>Possibilities for the future.</em>
          </span>
          <span className="art-number">NO. 001 / FOUND & LOVED</span>
        </div>
      </section>
      <section id="discover" className="discover">
        <div className="section-heading">
          <div>
            <p className="eyebrow">THE MARKETPLACE</p>
            <h2>Find your next favourite</h2>
          </div>
          <Link to="/sell" className="inline-link">
            Have something to sell? <ArrowRight size={16} />
          </Link>
        </div>
        <form
          className="search-bar"
          onSubmit={(event) => {
            event.preventDefault();
            update("q", search);
          }}
        >
          <Search size={20} aria-hidden="true" />
          <label className="sr-only" htmlFor="search">
            Search auctions
          </label>
          <input
            id="search"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder="Search for a chair, a camera, a good story..."
          />
          <button className="button compact" type="submit">
            Search
          </button>
          <button
            type="button"
            className={`button secondary compact ${advanced ? "selected" : ""}`}
            onClick={() => setAdvanced(!advanced)}
            aria-expanded={advanced}
          >
            <SlidersHorizontal size={16} />
            Filters
          </button>
        </form>
        {advanced && (
          <form className="filter-panel" onSubmit={applyFilters} key={key}>
            <label>
              Minimum price (HUF)
              <input type="number" min="0" name="minPrice" defaultValue={filters.minPrice} />
            </label>
            <label>
              Maximum price (HUF)
              <input type="number" min="0" name="maxPrice" defaultValue={filters.maxPrice} />
            </label>
            <label>
              Status
              <select aria-label="Status" name="status" defaultValue={filters.status || ""}>
                <option value="">All statuses</option>
                <option value="active">Live</option>
                <option value="upcoming">Upcoming</option>
                <option value="closed">Closed</option>
                <option value="cancelled">Cancelled</option>
              </select>
            </label>
            <label>
              Tags, comma separated
              <input name="tags" defaultValue={filters.tags} placeholder="Furniture, vintage" />
            </label>
            <label>
              Match tags
              <select aria-label="Match tags" name="tagMode" defaultValue={filters.tagMode || "or"}>
                <option value="or">Any tag</option>
                <option value="and">Every tag</option>
              </select>
            </label>
            <label>
              Starts after
              <input type="datetime-local" name="startsFrom" defaultValue={filters.startsFrom} />
            </label>
            <label>
              Starts before
              <input type="datetime-local" name="startsTo" defaultValue={filters.startsTo} />
            </label>
            <label>
              Ends after
              <input type="datetime-local" name="endsFrom" defaultValue={filters.endsFrom} />
            </label>
            <label>
              Ends before
              <input type="datetime-local" name="endsTo" defaultValue={filters.endsTo} />
            </label>
            <div className="filter-actions">
              <button className="button compact" type="submit">
                Apply filters
              </button>
              <button className="text-button" type="button" onClick={() => setParams({})}>
                Clear all
              </button>
            </div>
          </form>
        )}
        <div className="category-tabs" aria-label="Auction categories">
          {categories.map((category, index) => (
            <button
              key={category}
              aria-pressed={(!filters.tags && index === 0) || filters.tags === category}
              className={
                (!filters.tags && index === 0) || filters.tags === category ? "active" : ""
              }
              onClick={() => update("tags", index === 0 ? "" : category)}
            >
              {category}
            </button>
          ))}
        </div>
        <div className="results-toolbar">
          <p>
            <strong>{auctions.length}</strong> {auctions.length === 1 ? "find" : "finds"} to make
            your own{" "}
            {key && (
              <button className="clear-filters" onClick={() => setParams({})}>
                Reset <X size={12} />
              </button>
            )}
          </p>
          <label>
            Sort by{" "}
            <select
              aria-label="Sort by"
              value={filters.sort || "ending"}
              onChange={(event) => update("sort", event.target.value)}
            >
              <option value="ending">Ending soonest</option>
              <option value="newest">Starting latest</option>
              <option value="price-asc">Price: low to high</option>
              <option value="price-desc">Price: high to low</option>
            </select>
          </label>
        </div>
        {liveError && (
          <p className="warning" role="status">
            Live updates are disconnected.{" "}
            <button className="text-button" onClick={result.reload}>
              Refresh listings
            </button>
          </p>
        )}
        <LoadState {...result} retry={result.reload}>
          {auctions.length ? (
            <>
              <div className="auction-grid">
                {auctions
                  .slice((currentPage - 1) * pageSize, currentPage * pageSize)
                  .map((auction) => (
                    <AuctionCard key={auction.id} auction={auction} />
                  ))}
              </div>
              <nav className="pagination" aria-label="Results pages">
                <button
                  className="button secondary compact"
                  disabled={currentPage === 1}
                  onClick={() => update("page", String(currentPage - 1))}
                >
                  Previous
                </button>
                <span>
                  Page {currentPage} of {pageCount}
                </span>
                <button
                  className="button secondary compact"
                  disabled={currentPage === pageCount}
                  onClick={() => update("page", String(currentPage + 1))}
                >
                  Next
                </button>
              </nav>
            </>
          ) : (
            <Empty title="No finds just yet">
              <p>Try a different search or a wider price range.</p>
              <button className="button secondary" onClick={() => setParams({})}>
                Clear filters
              </button>
            </Empty>
          )}
        </LoadState>
      </section>
      <section className="how-it-works">
        <div>
          <span className="step-number">01</span>
          <h3>Find your something</h3>
          <p>
            Explore the listings. Check the details.
            <br />
            Ask yourself where it would fit.
          </p>
        </div>
        <div>
          <span className="step-number">02</span>
          <h3>Place your bid</h3>
          <p>
            Add funds to your balance and bid.
            <br />
            You'll see the full cost up front.
          </p>
        </div>
        <div>
          <span className="step-number">03</span>
          <h3>A new chapter begins</h3>
          <p>
            The highest bid wins when time is up.
            <br />
            Good things, passed on.
          </p>
        </div>
      </section>
    </>
  );
}
