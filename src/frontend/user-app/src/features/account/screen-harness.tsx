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
 * For component tests only. Where {@link renderScreen} opens the screen.
 */
export interface RenderScreenOptions {
  /** The address the router opens: the path of the screen, with the fragment of a link when the test needs one. */
  readonly path: string;
}

const pathOf = (address: string): string => new URL(address, window.location.origin).pathname;

/**
 * For component tests only. Not built yet: the router knows the path of the screen and no other path of the app.
 *
 * @param element - The screen.
 * @param options - The address the router opens.
 * @returns The render result, the router and the query client.
 */
export const renderScreen = async (element: ReactElement, { path }: RenderScreenOptions) => {
  const rootRoute = createRootRoute();
  const screenRoute = createRoute({ getParentRoute: () => rootRoute, path: pathOf(path), component: () => element });
  const router = createRouter({
    routeTree: rootRoute.addChildren([screenRoute]),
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
