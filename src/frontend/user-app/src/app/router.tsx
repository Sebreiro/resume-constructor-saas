import { createRootRoute, createRoute, createRouter } from "@tanstack/react-router";
import { StartScreen } from "@/features/start";
import { ErrorScreen, NotFoundScreen } from "./fallback-screens";
import { RootLayout } from "./root-layout";

const rootRoute = createRootRoute({
  component: RootLayout,
});

const indexRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/",
  component: StartScreen,
});

const routeTree = rootRoute.addChildren([indexRoute]);

/**
 * The app's router: a code-based TanStack Router route tree whose root renders the page header and the page's `main`
 * landmark. The `/` route renders the start screen, `StartScreen` of the `start` feature, inside the page box.
 * An address with no route renders `NotFoundScreen` and a screen that fails to render is replaced by `ErrorScreen`,
 * both with texts of the translation files, so the router's built-in English texts never reach the page.
 */
export const router = createRouter({
  routeTree,
  defaultNotFoundComponent: NotFoundScreen,
  defaultErrorComponent: ErrorScreen,
});

declare module "@tanstack/react-router" {
  interface Register {
    router: typeof router;
  }
}
