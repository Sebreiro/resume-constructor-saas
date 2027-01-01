import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
  RouterProvider,
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
} from "@tanstack/react-router";
import type { ReactElement } from "react";
import { render } from "vitest-browser-react";
import { I18nProvider } from "@/shared/i18n";

/**
 * The paths of the app's pages, as the app's router has them. A feature may not import the app shell, so the harness
 * keeps its own list.
 */
const appPaths = [
  "/",
  "/terms",
  "/privacy",
  "/sign-up",
  "/sign-up/google",
  "/sign-in",
  "/forgot-password",
  "/reset-password",
  "/verify-email",
  "/account",
] as const;

/**
 * For component tests only. Where {@link renderScreen} opens the screen.
 */
export interface RenderScreenOptions {
  /** The address the router opens: the path of the screen, with the fragment of a link when the test needs one. */
  readonly path: string;
}

const pathOf = (address: string): string => new URL(address, window.location.origin).pathname;

/**
 * For component tests only. Renders a screen of the feature as the app shows it, without the app shell: inside a
 * memory router, the translation provider and a query client of its own, which does not retry, as the app's does not.
 * The router has the screen at the path of the given address, and every other path of the app as a marker: one
 * paragraph whose text is that path. So a link or a redirect of the screen works, and a test sees where the app
 * moved by the marker on the page and by the router's location. The address may carry the fragment of a link; the
 * router keeps it. Every call makes a new router and a new query client, so no test sees the state of another.
 *
 * @param element - The screen.
 * @param options - The address the router opens.
 * @returns The render result, the router and the query client.
 */
export const renderScreen = async (element: ReactElement, { path }: RenderScreenOptions) => {
  const screenPath = pathOf(path);
  const rootRoute = createRootRoute();
  const routes = [...new Set([screenPath, ...appPaths])].map((routePath) =>
    createRoute({
      getParentRoute: () => rootRoute,
      path: routePath,
      component: () => (routePath === screenPath ? element : <p>{routePath}</p>),
    }),
  );
  const router = createRouter({
    routeTree: rootRoute.addChildren(routes),
    history: createMemoryHistory({ initialEntries: [path] }),
  });
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const screen = await render(
    <QueryClientProvider client={queryClient}>
      <I18nProvider>
        <RouterProvider router={router} />
      </I18nProvider>
    </QueryClientProvider>,
  );

  return { screen, router, queryClient };
};
