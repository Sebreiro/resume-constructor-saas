import { expect, test as base } from "@playwright/test";
import type { Browser, BrowserContext, BrowserContextOptions } from "@playwright/test";

const originOf = (baseUrl: string | undefined): string => {
  if (baseUrl === undefined) {
    throw new Error("The Playwright config sets no baseURL, so the app's origin is unknown.");
  }
  return new URL(baseUrl).origin;
};

/**
 * The fixtures the guard adds to Playwright's `test`.
 */
export interface GuardFixtures {
  /** Every request of the test's browser context to an origin other than the app's `baseURL`, in order. */
  readonly foreignRequests: readonly string[];
}

/**
 * Playwright's `test` with a guarded page: every request to an origin other than the app's `baseURL` is recorded in
 * `foreignRequests` and aborted through `context.route`, and a test that uses `page` fails after its body when any
 * such request was made. An API call goes to the real backend through the app's own origin: the dev server forwards
 * the path prefix `/api/` to the backend that the browser tests start, so the call passes the guard. No mock worker
 * runs in the page and no API call is answered by a mock. Nothing may reach a third party, and the page never calls
 * the backend at the backend's own address.
 */
export const test = base.extend<GuardFixtures>({
  foreignRequests: async ({ context, baseURL }, use) => {
    const appOrigin = originOf(baseURL);
    const foreignRequests: string[] = [];
    context.on("request", (request) => {
      if (new URL(request.url()).origin !== appOrigin) {
        foreignRequests.push(request.url());
      }
    });
    await context.route(
      (url) => url.origin !== appOrigin,
      (route) => route.abort(),
    );
    await use(foreignRequests);
  },
  page: async ({ page, foreignRequests }, use) => {
    await use(page);
    expect(foreignRequests, "requests to an origin other than the app's").toEqual([]);
  },
});

/**
 * Opens a second browser context for a test.
 *
 * @param browser - The browser of the test.
 * @param options - The options of the new context, such as a saved storage state.
 * @returns The new context; the caller closes it.
 */
export const openGuardedContext: (browser: Browser, options?: BrowserContextOptions) => Promise<BrowserContext> = (
  browser,
) => browser.newContext({ baseURL: originOf(base.info().project.use.baseURL) });

/**
 * Playwright's `expect`, exported here so a spec imports `test` and `expect` from one place.
 */
export { expect };
