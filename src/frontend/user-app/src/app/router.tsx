import { createRootRoute, createRoute, createRouter } from "@tanstack/react-router";
import { RootLayout } from "./root-layout";

const rootRoute = createRootRoute({
  component: RootLayout,
});

const indexRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/",
});

const routeTree = rootRoute.addChildren([indexRoute]);

/**
 * The app's router: a code-based TanStack Router route tree whose root renders the page's `main` landmark. The `/`
 * route is in the tree and has no component of its own yet, so it renders nothing and the root layout shows an empty
 * page box.
 */
export const router = createRouter({ routeTree });

declare module "@tanstack/react-router" {
  interface Register {
    router: typeof router;
  }
}
