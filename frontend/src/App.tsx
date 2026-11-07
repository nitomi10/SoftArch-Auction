import { useEffect, useRef, useState, type ReactNode } from "react";
import { Link, NavLink, Navigate, Route, Routes, useLocation } from "react-router-dom";
import { ArrowRight, Gavel, Menu, Plus, Wallet, X } from "lucide-react";
import { api, isDemo } from "./api";
import type { Balance, User } from "./types";
import { AppContext, ErrorBox, message, money } from "./shared";
import { Browse } from "./Browse";
import { AuctionDetail } from "./AuctionDetail";
import { Editor } from "./Editor";
import { Auth, Finance, MyAuctions, Profile } from "./AccountPages";

export function App() {
  const [user, setUser] = useState<User | null>(null);
  const [balance, setBalance] = useState<Balance | null>(null);
  const [ready, setReady] = useState(false);
  const [error, setError] = useState("");
  const [toast, setToast] = useState("");
  const [menu, setMenu] = useState(false);
  const toastTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const location = useLocation();

  async function refresh() {
    const current = await api.me();
    const funds = current ? await api.balance() : null;
    setUser(current);
    setBalance(funds);
  }
  useEffect(() => {
    void refresh()
      .catch((error) => setError(message(error)))
      .finally(() => setReady(true));
    return () => {
      if (toastTimer.current) clearTimeout(toastTimer.current);
    };
  }, []);
  useEffect(() => {
    setMenu(false);
    window.scrollTo(0, 0);
  }, [location.pathname]);
  function notify(text: string) {
    setToast(text);
    if (toastTimer.current) clearTimeout(toastTimer.current);
    toastTimer.current = setTimeout(() => setToast(""), 6000);
  }
  async function logout() {
    try {
      await api.logout();
      await refresh();
      notify("You have been signed out.");
    } catch (error) {
      notify(message(error));
    }
  }
  const protect = (page: ReactNode) =>
    !ready ? (
      <p role="status">Loading your account...</p>
    ) : user ? (
      page
    ) : (
      <Navigate to="/login" state={{ from: location.pathname }} replace />
    );

  return (
    <AppContext.Provider value={{ user, balance, refresh, notify, signOut: logout }}>
      <a className="skip-link" href="#main">
        Skip to content
      </a>
      {isDemo && (
        <div className="demo-banner">
          <span>DEMO MODE</span> Explore freely. Listings and balances are saved in this browser,
          not on a server.
        </div>
      )}
      <header className="site-header">
        <div className="header-inner">
          <Link className="brand" to="/" aria-label="Auction House home">
            <span className="brand-mark">
              <Gavel size={23} strokeWidth={1.6} />
            </span>
            <span>
              Auction<span className="brand-light">House</span>
              <small>GOOD THINGS. NEW CHAPTERS.</small>
            </span>
          </Link>
          <button
            className="menu-toggle icon-button"
            aria-label="Toggle navigation"
            aria-expanded={menu}
            onClick={() => setMenu(!menu)}
          >
            {menu ? <X /> : <Menu />}
          </button>
          <nav className={menu ? "main-nav open" : "main-nav"} aria-label="Main navigation">
            <NavLink to="/" end>
              Discover
            </NavLink>
            <NavLink to="/my-auctions">My auctions</NavLink>
            <NavLink to="/finance">My balance</NavLink>
          </nav>
          <div className="header-account">
            {user ? (
              <>
                <Link className="balance-link" to="/finance">
                  <Wallet size={17} />
                  {balance ? money(balance.available) : "Balance"}
                </Link>
                <Link
                  className="avatar"
                  to="/profile"
                  aria-label={`Account settings for ${user.name}`}
                >
                  {user.name.slice(0, 1).toUpperCase()}
                </Link>
                <button className="text-button signout" onClick={logout}>
                  Sign out
                </button>
              </>
            ) : (
              <Link className="login-link" to="/login">
                Sign in <ArrowRight size={16} />
              </Link>
            )}
            <Link className="button compact sell-link" to="/sell">
              <Plus size={17} />
              Sell an item
            </Link>
          </div>
        </div>
      </header>
      <main id="main" className="container" tabIndex={-1}>
        {error && (
          <div className="startup-error">
            <ErrorBox error={error} />
            <button
              className="button secondary"
              onClick={() => {
                setError("");
                void refresh().catch((error) => setError(message(error)));
              }}
            >
              Reconnect
            </button>
          </div>
        )}
        <Routes>
          <Route path="/" element={<Browse />} />
          <Route path="/auctions/:id" element={<AuctionDetail />} />
          <Route path="/sell" element={protect(<Editor />)} />
          <Route path="/auctions/:id/edit" element={protect(<Editor />)} />
          <Route path="/my-auctions" element={protect(<MyAuctions />)} />
          <Route path="/finance" element={protect(<Finance />)} />
          <Route path="/profile" element={protect(<Profile />)} />
          <Route path="/login" element={<Auth />} />
          <Route path="/register" element={<Auth register />} />
          <Route
            path="*"
            element={
              <div className="empty">
                <h1>Page not found</h1>
                <p>This page may have moved, but there's still plenty to discover.</p>
                <Link className="button" to="/">
                  Browse auctions
                </Link>
              </div>
            }
          />
        </Routes>
      </main>
      <footer className="site-footer">
        <div className="container footer-inner">
          <Link className="footer-brand" to="/">
            Auction House<span>A little less new. A lot more character.</span>
          </Link>
          <p>
            All prices in Hungarian forint (HUF).
            <br />
            Simple auctions. No real payment processing.
          </p>
          <Link to="/sell">
            Give something a new home <ArrowRight size={16} />
          </Link>
        </div>
      </footer>
      {toast && (
        <div className="toast" role="status">
          {toast}
          <button
            className="icon-button"
            aria-label="Dismiss notification"
            onClick={() => setToast("")}
          >
            <X size={16} />
          </button>
        </div>
      )}
    </AppContext.Provider>
  );
}
