import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
  RouterProvider,
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
} from "@tanstack/react-router";
import type { ReactElement } from "react";
import { expect, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { render } from "vitest-browser-react";
import { LeaveForProviderContext, requestDefaults } from "@/api";
import type { LeaveForProvider } from "@/api";
import { I18nProvider } from "@/shared/i18n";

/**
 * The paths of the app's pages, as the app's router has them. A shared module may not import the app shell, so the
 * harness keeps its own list.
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
  "/library",
  "/resumes",
  "/resumes/$resumeId",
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
 * For component tests only. Renders a screen of a feature as the app shows it, without the app shell: inside a
 * memory router, the translation provider and a query client of its own, which has the defaults of the app's client.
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
  const queryClient = new QueryClient({ defaultOptions: requestDefaults });
  const screen = await render(
    <QueryClientProvider client={queryClient}>
      <I18nProvider>
        <RouterProvider router={router} />
      </I18nProvider>
    </QueryClientProvider>,
  );

  return { screen, router, queryClient };
};

/**
 * For component tests only. Renders a screen as {@link renderScreen} does, with a stand-in for the function that
 * leaves for the sign-in provider, so no test unloads the test page. A test reads the addresses the screen left for
 * from the calls of the stand-in.
 *
 * @param element - The screen.
 * @param options - The address the router opens.
 * @returns What {@link renderScreen} returns, and the stand-in.
 */
export const renderScreenOfTrip = async (element: ReactElement, options: RenderScreenOptions) => {
  const leave = vi.fn<LeaveForProvider>();
  const rendered = await renderScreen(
    <LeaveForProviderContext value={leave}>{element}</LeaveForProviderContext>,
    options,
  );

  return { ...rendered, leave };
};

/**
 * For component tests only. Presses a button with the keyboard, for a case whose point is the focus after it. Safari
 * gives a button that is pressed with the pointer no focus. Nothing is lost by that: the next Tab goes on from the
 * pressed button.
 *
 * @param button - The button.
 * @returns A promise that settles when the key was pressed.
 */
export const pressByKey = async (button: Locator): Promise<void> => {
  button.element().focus();
  await userEvent.keyboard("{Enter}");
};

/**
 * For component tests only. Presses "Try again" under a failed request that has a trace id line, with a next request
 * that stays open, and expects that the button does not move: while the request runs the status element holds the
 * checking text, the old problem is gone, and the trace id line is still between the two, outside the status element.
 *
 * @param retry - The button "Try again", on the page with the failure above it.
 * @param checking - The text of the status element while the request runs.
 * @returns A promise that settles when the button was pressed and the page was read.
 */
export const expectRetryStaysInPlace = async (retry: Locator, checking: string): Promise<void> => {
  const topOfRetry = (): number => retry.element().getBoundingClientRect().top;
  const traceLine = page.getByText(/Trace ID:/u);
  await expect.element(traceLine).toBeVisible();
  const atRest = { top: topOfRetry(), traceText: traceLine.element().textContent };

  await pressByKey(retry);

  const status = page.getByRole("status").filter({ hasText: checking });
  await expect.element(status).toBeVisible();
  await expect.element(retry).toHaveAttribute("aria-disabled", "true");
  expect(page.getByRole("alert").elements()).toHaveLength(0);
  expect({ top: topOfRetry(), traceText: traceLine.element().textContent }).toEqual(atRest);
  expect(status.element().contains(traceLine.element())).toBe(false);
};

/**
 * For component tests only. Waits as long as something that must not happen would take, before a test looks for it: a
 * request that should not be sent reaches the mock worker in that time, and an answer that should not be shown
 * reaches the page.
 *
 * @returns A promise that settles after that time.
 */
export const waitForArrival = () => new Promise<void>((resolve) => void setTimeout(resolve, 100));
