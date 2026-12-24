import { createRootRoute, createRoute, createRouter } from "@tanstack/react-router";
import { SampleGreetingScreen } from "@/features/sample";
import { RootLayout } from "./root-layout";

const rootRoute = createRootRoute({
  component: RootLayout,
});

const sampleGreetingRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/",
  component: SampleGreetingScreen,
});

const routeTree = rootRoute.addChildren([sampleGreetingRoute]);

/**
 * The app's router: a code-based TanStack Router route tree (decision record 0003) whose root renders the page's
 * `main` landmark and whose `/` route renders the sample greeting screen.
 */
export const router = createRouter({ routeTree });

declare module "@tanstack/react-router" {
  interface Register {
    router: typeof router;
  }
}
