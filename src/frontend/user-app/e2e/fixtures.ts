import { expect, test as base } from "@playwright/test";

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
 * such request was made. The MSW worker runs on the app's origin, so the mocked API calls pass the guard; nothing
 * may reach a real backend or a third party. `context.route` does not see a request the MSW service worker answers;
 * the worker fails a foreign request itself through its unhandled-frame callback, so the abort is proven on a page
 * with service workers blocked.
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
 * Playwright's `expect`, exported here so a spec imports `test` and `expect` from one place.
 */
export { expect };
