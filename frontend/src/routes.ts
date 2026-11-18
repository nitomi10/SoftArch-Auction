import type { ComponentType } from "react";
import { createBrowserRouter, type RouteObject } from "react-router";
import { AppLayout } from "./layouts/AppLayout";
import { requireAuth } from "./auth";
import { PageLoader } from "./components/PageLoader";
import NotFoundPage from "./pages/NotFoundPage";
import { RouteErrorPage } from "./pages/RouteErrorPage";

/** Code-split each page so its code loads only when visited. */
const page = (load: () => Promise<{ default: ComponentType }>) => async () => ({
  Component: (await load()).default,
});

const editor = page(() => import("./pages/AuctionEditorPage"));

export const routes: RouteObject[] = [
  {
    Component: AppLayout,
    ErrorBoundary: RouteErrorPage,
    HydrateFallback: PageLoader,
    children: [
      { index: true, lazy: page(() => import("./pages/BrowsePage")) },
      { path: "auctions/:id", lazy: page(() => import("./pages/AuctionDetailPage")) },
      { path: "login", lazy: page(() => import("./pages/LoginPage")) },
      { path: "register", lazy: page(() => import("./pages/RegisterPage")) },
      {
        loader: requireAuth,
        children: [
          { path: "sell", lazy: editor },
          { path: "auctions/:id/edit", lazy: editor },
          { path: "my-auctions", lazy: page(() => import("./pages/MyAuctionsPage")) },
          { path: "finance", lazy: page(() => import("./pages/BalancePage")) },
          { path: "profile", lazy: page(() => import("./pages/ProfilePage")) },
        ],
      },
      // Static: the error boundary renders it too.
      { path: "*", Component: NotFoundPage },
    ],
  },
];

export const router = createBrowserRouter(routes);
