import { expect, test as base } from "@playwright/test";
import type { Browser, BrowserContext, BrowserContextOptions, TestInfo } from "@playwright/test";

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
  /**
   * Every request to an origin other than the app's `baseURL`, in order: the requests of the test's browser context
   * and of every context the test opened with {@link openGuardedContext}.
   */
  readonly foreignRequests: readonly string[];
}

/**
 * The guard of one test: the app's origin, and the list every guarded context of the test records into.
 */
interface Guard {
  readonly appOrigin: string;
  readonly foreignRequests: string[];
}

/**
 * The guard of each running test that uses the `foreignRequests` fixture, by the test it belongs to.
 */
const guards = new WeakMap<TestInfo, Guard>();

/**
 * Installs the guard on a browser context: every request of the context to an origin other than the app's is
 * recorded in the list of the guard and aborted. It is the one place that routes a context, for the test's own
 * context and for every other context a test opens.
 *
 * @param context - The browser context to guard.
 * @param guard - The guard of the test the context belongs to.
 */
const installGuard = async (context: BrowserContext, guard: Guard): Promise<void> => {
  context.on("request", (request) => {
    if (new URL(request.url()).origin !== guard.appOrigin) {
      guard.foreignRequests.push(request.url());
    }
  });
  await context.route(
    (url) => url.origin !== guard.appOrigin,
    (route) => route.abort(),
  );
};

/**
 * Playwright's `test` with a guarded page: every request to an origin other than the app's `baseURL` is recorded in
 * `foreignRequests` and aborted through `context.route`, and a test that uses `page` fails after its body when any
 * such request was made, by its own context or by a context it opened with {@link openGuardedContext}. An API call
 * goes to the real backend through the app's own origin: the server of the built app forwards the path prefix
 * `/api/` to the backend that the browser tests start, so the call passes the guard. It forwards the prefix
 * `/dev/google-stand-in/` too, so the page of the local stand-in for Google sign-in opens on the app's own origin;
 * the guard still allows that one origin only. No mock worker runs in the page and no API call is answered by a
 * mock. Nothing may reach a third party, and the page never calls the backend at the backend's own address.
 */
export const test = base.extend<GuardFixtures>({
  foreignRequests: async ({ context, baseURL }, use, testInfo) => {
    const guard: Guard = { appOrigin: originOf(baseURL), foreignRequests: [] };
    guards.set(testInfo, guard);
    await installGuard(context, guard);
    await use(guard.foreignRequests);
    guards.delete(testInfo);
  },
  page: async ({ page, foreignRequests }, use) => {
    await use(page);
    expect(foreignRequests, "requests to an origin other than the app's").toEqual([]);
  },
});

/**
 * Opens one more browser context for the running test, guarded as the test's own context is: a request of it to an
 * origin other than the app's is aborted and recorded in the `foreignRequests` of the test, so a test that uses
 * `page` fails for it. It is the only way a test opens another context, for a second browser or for the same browser
 * opened again from a saved storage state. The context gets the app's origin as its `baseURL`, so a page of it opens
 * `/` as a page of the first context does; it takes nothing else from the project's settings, so a test passes what
 * it needs in the options. The test must use `page` or `foreignRequests` of the guarded `test`: without one of them
 * the test has no guard, and the call is refused.
 *
 * @param browser - The browser of the test.
 * @param options - The options of the new context, such as the storage state another context saved.
 * @returns The new context; the caller closes it.
 * @throws When the running test uses neither `page` nor `foreignRequests`.
 */
export const openGuardedContext = async (
  browser: Browser,
  options: BrowserContextOptions = {},
): Promise<BrowserContext> => {
  const guard = guards.get(base.info());
  if (guard === undefined) {
    throw new Error(
      "openGuardedContext needs the guard of the test: the test must use `page` or `foreignRequests` of the guarded " +
        "`test` of e2e/fixtures.ts.",
    );
  }
  const context = await browser.newContext({ baseURL: guard.appOrigin, ...options });
  await installGuard(context, guard);
  return context;
};

/**
 * Playwright's `expect`, exported here so a spec imports `test` and `expect` from one place.
 */
export { expect };
