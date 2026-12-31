import type { SetupWorker } from "msw/browser";
import type { AccountMock, SentAccountRequest } from "./account-mock-scenarios";
import { createMockScenarioHandler, releaseHeldRequests } from "./mock-scenarios";
import type { MockScenarioName } from "./mock-scenarios";

let runningWorker: SetupWorker | undefined;

const fieldOf = (value: unknown, key: string): unknown =>
  typeof value === "object" && value !== null && key in value
    ? (value as Readonly<Record<string, unknown>>)[key]
    : undefined;

const isForeignOrApi = (url: URL, appOrigin: string): boolean =>
  url.origin !== appOrigin || url.pathname.startsWith("/api/");

/**
 * Tells whether a network frame that the handlers do not answer must fail. An HTTP frame carries a `request`: every
 * request to another origin and every request to the API path fails, and the test server's own module requests
 * (`/src/...`, `/@react-refresh`, `/@id/...`) pass through. MSW's built-in `"error"` strategy skips only requests
 * that look like static files, so it would fail the extension-less module paths; a callback is used instead, and it
 * throws because MSW's `defaults.error()` only prints the message. A WebSocket frame carries a `connection`: a
 * socket to the page's own host, such as the test runner's socket, passes through, and a socket to another host or
 * to the API path fails. A frame of any other shape fails.
 *
 * @param frameData - The `data` of the unhandled frame.
 * @returns `true` when the frame must fail.
 */
export const mustBeMocked = (frameData: unknown): boolean => {
  const request = fieldOf(frameData, "request");
  if (request instanceof Request) {
    return isForeignOrApi(new URL(request.url), globalThis.location.origin);
  }
  const socketUrl = fieldOf(fieldOf(fieldOf(frameData, "connection"), "client"), "url");
  const socketOrigin = globalThis.location.origin.replace(/^http/, "ws");
  return !(socketUrl instanceof URL) || isForeignOrApi(socketUrl, socketOrigin);
};

const workerOrThrow = (): SetupWorker => {
  if (runningWorker === undefined) {
    throw new Error("The mock worker is not running; call startMockWorker first.");
  }
  return runningWorker;
};

/**
 * For component tests only. Starts the MSW service worker with the `ready` scenario; it reads nothing from the
 * page's address, and a test picks another scenario with {@link applyMockScenario}. An API request or a request to
 * another origin that no handler answers fails, so no component test reaches a real backend. The app's entry never
 * calls this: the dev server and the production build load no mock code, and MSW and the generated mocks are loaded
 * with dynamic imports only. The worker script is `/mockServiceWorker.js`, which only the component test project
 * serves.
 *
 * @returns A promise that settles when the worker is active.
 */
export const startMockWorker = async (): Promise<void> => {
  const [{ setupWorker }, readyHandler] = await Promise.all([
    import("msw/browser"),
    createMockScenarioHandler("ready"),
  ]);
  const worker = setupWorker(readyHandler);
  await worker.start({
    quiet: true,
    onUnhandledFrame: ({ frame, defaults }) => {
      if (mustBeMocked(frame.data)) {
        defaults.error();
        throw new Error("MSW: a request that must be mocked has no handler.");
      }
    },
  });
  runningWorker = worker;
};

/**
 * For component tests only. Makes the running mock worker answer with one scenario until
 * {@link resetMockScenarios} runs.
 *
 * @param name - The scenario: `ready`, `not-ready`, `loading` or `failed`.
 * @returns A promise that settles when the scenario is in place.
 */
export const applyMockScenario = async (name: MockScenarioName): Promise<void> => {
  const worker = workerOrThrow();
  worker.use(await createMockScenarioHandler(name));
};

/**
 * For component tests only. Puts an account mock in place. Not built yet: it does nothing.
 *
 * @returns A settled promise.
 */
export const applyAccountMock: (mock: AccountMock) => Promise<void> = () => Promise.resolve();

/**
 * For component tests only. Lists the account calls the app sent. Not built yet: the list is empty.
 *
 * @returns An empty list.
 */
export const sentAccountRequests = (): readonly SentAccountRequest[] => [];

/**
 * For component tests only. Drops every applied scenario, so the running mock worker answers with the `ready`
 * scenario again, and answers every request that the `loading` scenario still holds.
 */
export const resetMockScenarios = (): void => {
  workerOrThrow().resetHandlers();
  releaseHeldRequests();
};

/**
 * For component tests only. Stops the running mock worker, so the page's requests go to the network again, and
 * forgets it, so {@link startMockWorker} can start a new one. It first answers every request that the `loading`
 * scenario holds: the stop of the MSW worker waits for every request the worker took, so a held request would keep
 * it waiting.
 *
 * @returns A promise that settles when the worker has stopped.
 */
export const stopMockWorker = async (): Promise<void> => {
  const worker = workerOrThrow();
  runningWorker = undefined;
  releaseHeldRequests();
  await worker.stop();
};
