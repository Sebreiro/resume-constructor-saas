import { onlineManager } from "@tanstack/react-query";
import type { SetupWorker } from "msw/browser";
import {
  createAccountMockHandlers,
  defaultAccountMock,
  recordedAccountRequests,
  releaseHeldAccountRequests,
  resetAccountMockState,
} from "./account-mock-scenarios";
import type { AccountMock, SentAccountRequest } from "./account-mock-scenarios";
import {
  createLibraryMockHandlers,
  defaultLibraryMock,
  releaseHeldLibraryRequests,
  resetLibraryMockState,
} from "./library-mock-scenarios";
import type { LibraryMock } from "./library-mock-scenarios";
import { createMockScenarioHandler, releaseHeldRequests } from "./mock-scenarios";
import type { MockScenarioName } from "./mock-scenarios";
import {
  createResumesMockHandlers,
  defaultResumesMock,
  releaseHeldResumeRequests,
  resetResumesMockState,
} from "./resume-mock-scenarios";
import type { ResumesMock } from "./resume-mock-scenarios";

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
 * For component tests only. Starts the MSW service worker with four defaults: the `ready` scenario of the status
 * route; the default account mock, in which the session is signed out, no Google sign-up is pending, the account has a
 * password and no Google account, and every account call answers success; the default library mock, which answers a
 * signed-in session an empty library; and the default mock of the resumes, which answers such a session an empty list.
 * It reads nothing from the page's address; a test picks another scenario with {@link applyMockScenario}, another state
 * of the account API with {@link applyAccountMock}, another library with {@link applyLibraryMock} and other resumes
 * with {@link applyResumesMock}. An API request or a request to another origin that no handler answers fails, so no
 * component test reaches a real backend. The app's entry never calls this: the dev server and the production build
 * load no mock code, and MSW and the generated mocks are loaded with dynamic imports only. The worker script is
 * `/mockServiceWorker.js`, which only the component test project serves.
 *
 * @returns A promise that settles when the worker is active.
 */
export const startMockWorker = async (): Promise<void> => {
  const [{ setupWorker }, readyHandler, accountHandlers, libraryHandlers, resumeHandlers] = await Promise.all([
    import("msw/browser"),
    createMockScenarioHandler("ready"),
    createAccountMockHandlers(defaultAccountMock),
    createLibraryMockHandlers(defaultLibraryMock),
    createResumesMockHandlers(defaultResumesMock),
  ]);
  const worker = setupWorker(readyHandler, ...accountHandlers, ...libraryHandlers, ...resumeHandlers);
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
 * For component tests only. Makes the running mock worker answer the account API as the mock says, until
 * {@link resetMockScenarios} runs. The mock names the answer of the session route (`signed-in`,
 * `signed-in-as-another`, `signed-out`, `loading` or `failed`), of the route of the pending Google sign-up, of the
 * route of the ways in, and of any of the account calls (`ok`, `loading`, `failed`, `offline`, `invalid-response`, a
 * problem code with an optional retry time, or a list of field errors). A second mock replaces the first for the
 * routes and the calls it names and keeps the rest. The three routes follow the calls as they do on the server: an
 * accepted sign-in or Google sign-up makes a signed-out session route answer signed in, and an accepted sign-out or
 * password reset makes a signed-in one answer signed out; an accepted Google sign-up ends the pending one; and an
 * accepted change of a way in changes the ways in. So a test sets no such answer between the mount of a page and a
 * press on it.
 *
 * @param mock - The state of the account API.
 * @returns A promise that settles when the mock is in place.
 */
export const applyAccountMock = async (mock: AccountMock): Promise<void> => {
  const worker = workerOrThrow();
  worker.use(...(await createAccountMockHandlers(mock)));
};

/**
 * For component tests only. Makes the running mock worker answer the library API as the mock says, until
 * {@link resetMockScenarios} runs. The mock names what the route of the library answers a signed-in session: `empty`, a
 * library, a held request, or a failure. A signed-out session gets the 401 of the server whatever the mock names.
 *
 * @param mock - The state of the library API.
 * @returns A promise that settles when the mock is in place.
 */
export const applyLibraryMock = async (mock: LibraryMock): Promise<void> => {
  const worker = workerOrThrow();
  worker.use(...(await createLibraryMockHandlers(mock)));
};

/**
 * For component tests only. Makes the running mock worker answer the API of the resumes as the mock says, until
 * {@link resetMockScenarios} runs. The mock names the resumes the server holds and what each route answers. An accepted
 * change is in the next answer. A signed-out session gets the 401 of the server whatever the mock names.
 *
 * @param mock - The state of the API of the resumes.
 * @returns A promise that settles when the mock is in place.
 */
export const applyResumesMock = async (mock: ResumesMock): Promise<void> => {
  const worker = workerOrThrow();
  worker.use(...(await createResumesMockHandlers(mock)));
};

/**
 * For component tests only. Lets the held requests go on and ends the connection in the same moment: the server stored
 * the change, and the read after it finds no connection. A test that calls it says at its end that the browser has a
 * connection again.
 *
 * @returns A promise that settles when the answers are on their way.
 */
export const endConnectionWithTheAnswer = async (): Promise<void> => {
  await applyLibraryMock({ library: "offline" });
  onlineManager.setOnline(false);
  releaseHeldLibraryRequests();
};

/**
 * For component tests only. Lists the account calls the app sent to the mock worker since the last
 * {@link resetMockScenarios}, each with its operation name and its JSON body, in the order they arrived. A call is
 * in the list as soon as the worker took it, before its answer. The requests for the session, for the pending Google
 * sign-up and for the ways in are not in the list.
 *
 * @returns The sent calls.
 */
export const sentAccountRequests = (): readonly SentAccountRequest[] => recordedAccountRequests();

/**
 * For component tests only. Drops every applied scenario and every applied mock, so the running mock worker answers
 * with its four defaults again, as {@link startMockWorker} says. It answers every request that a mock still holds,
 * empties the lists of the sent calls and counts the requests for the library and for the resumes from zero.
 */
export const resetMockScenarios = (): void => {
  workerOrThrow().resetHandlers();
  releaseHeldRequests();
  resetLibraryMockState();
  resetResumesMockState();
  resetAccountMockState();
};

/**
 * For component tests only. Stops the running mock worker, so the page's requests go to the network again, and
 * forgets it, so {@link startMockWorker} can start a new one. It first answers every request that a mock holds: the
 * stop of the MSW worker waits for every request the worker took, so a held request would keep it waiting.
 *
 * @returns A promise that settles when the worker has stopped.
 */
export const stopMockWorker = async (): Promise<void> => {
  const worker = workerOrThrow();
  runningWorker = undefined;
  releaseHeldRequests();
  releaseHeldAccountRequests();
  releaseHeldLibraryRequests();
  releaseHeldResumeRequests();
  await worker.stop();
};
