import type * as MswModule from "msw";
import type { HttpHandler, RequestHandler } from "msw";
import { mockedSession, responseOf } from "./account-mock-scenarios";
import type { AccountSessionMock, RefusingAnswer } from "./account-mock-scenarios";
import type * as LibraryMswModule from "./generated/mocks/library/library.msw";
import type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import { SaveProfileRequestDto } from "./generated/model/save-profile-request-dto.zod";

/**
 * For component tests only. What the route of the library answers a signed-in session.
 *
 * - `empty` answers a library with no profile, no contact and no job, whose id is the one of the account of the
 *   session: {@link mockEmptyLibrary} for the `signed-in` session, and the same with another id for the second account.
 * - A library answers that library. {@link mockFilledLibrary} is one with an item of every kind.
 * - `loading` holds the request until {@link releaseHeldLibraryRequests} runs or the mocks are reset, and then answers
 *   as `empty` does for the session of the moment the request arrived.
 * - The object form holds the request in the same way and then answers its library, for a test of an answer that
 *   arrives late.
 * - `failed`, `offline`, `invalid-response`, a problem code and a list of field errors answer as they do for an
 *   account call.
 */
export type LibraryMockAnswer =
  "empty" | "loading" | LibraryResponseDto | { readonly late: LibraryResponseDto } | RefusingAnswer;

/**
 * For component tests only. What a call that changes the library answers.
 *
 * - `ok` stores the change, so the next request for the library answers it.
 * - `loading` holds the call until {@link releaseHeldLibraryRequests} runs or the mocks are reset, and then answers as
 *   `ok` does.
 * - The object form holds the call in the same way and then refuses it, for a test of a refusal that arrives late.
 * - Every other answer refuses the call as the same answer of an account call does, and stores nothing.
 */
export type LibraryCallAnswer = "ok" | "loading" | { readonly late: RefusingAnswer } | RefusingAnswer;

/**
 * For component tests only. The calls of the library API a mock can answer, by the names of their operations.
 */
export type LibraryOperationName = "saveProfile";

/**
 * For component tests only. A call the app sent to the library API.
 */
export interface SentLibraryRequest {
  /** The operation. */
  readonly operation: LibraryOperationName;

  /** The JSON body. */
  readonly body: unknown;
}

/**
 * For component tests only. The state of the library API for a test. A member that is left out keeps what was in
 * place before.
 */
export interface LibraryMock {
  /** What the route of the library answers from now on. */
  readonly library?: LibraryMockAnswer;

  /** What each named call answers from now on; every call answers `ok` at the start. */
  readonly calls?: Readonly<Partial<Record<LibraryOperationName, LibraryCallAnswer>>>;
}

/**
 * For component tests only. The library of the `signed-in` session while nothing was added to it.
 */
export const mockEmptyLibrary: LibraryResponseDto = {
  libraryId: "01980000-0000-7000-8000-000000000001",
  profile: null,
  contacts: [],
  jobs: [],
};

/**
 * The id of the library of the second account, the `signed-in-as-another` session.
 */
const anotherLibraryId = "01980000-0000-7000-8000-000000000002";

/**
 * For component tests only. A library of the `signed-in` session with an item of every kind. The person, the company
 * and every address are invented.
 */
export const mockFilledLibrary: LibraryResponseDto = {
  libraryId: mockEmptyLibrary.libraryId,
  profile: { version: 1, fullName: "Ada Pérez", location: "Lisbon" },
  contacts: [
    { id: "01980000-0000-7000-8000-000000000011", version: 1, type: "Email", value: "ada@example.test", label: null },
    {
      id: "01980000-0000-7000-8000-000000000012",
      version: 1,
      type: "Other",
      value: "https://ada.example.test/talks",
      label: "Talks",
    },
  ],
  jobs: [
    {
      id: "01980000-0000-7000-8000-000000000021",
      version: 1,
      company: "Example Works",
      description: "A maker of everything",
      roles: [
        {
          id: "01980000-0000-7000-8000-000000000031",
          version: 1,
          title: "Senior engineer",
          start: "2021-03",
          end: null,
          location: "Lisbon",
          bullets: [
            {
              id: "01980000-0000-7000-8000-000000000041",
              version: 1,
              runs: [
                { text: "Cut the build time by ", bold: false, link: null },
                { text: "half", bold: true, link: null },
              ],
            },
          ],
        },
      ],
    },
  ],
};

/**
 * The library mock the worker starts with and returns to at every reset: an empty library.
 */
export const defaultLibraryMock = { library: "empty" } as const satisfies LibraryMock;

/**
 * What the route of the library answers now. Its one handler reads it when a request arrives.
 */
let libraryNow: LibraryMockAnswer = defaultLibraryMock.library;

const defaultCallAnswers: Readonly<Record<LibraryOperationName, LibraryCallAnswer>> = { saveProfile: "ok" };

/**
 * What each call answers now. The handler of a call reads it when a request arrives.
 */
let callsNow = defaultCallAnswers;

let reads = 0;

const sentRequests: SentLibraryRequest[] = [];

const heldAnswers: (() => void)[] = [];

/**
 * For component tests only. Tells how many requests for the library the mock worker took since the last reset. A
 * request is counted when it arrives, so a held one is in the number too.
 *
 * @returns The number.
 */
export const libraryReads = (): number => reads;

/**
 * For component tests only. Lists the calls that change the library the mock worker took since the last reset, in the
 * order they arrived. A call is in the list before it gets its answer, so a held one is there too.
 *
 * @returns A copy of the list.
 */
export const sentLibraryRequests = (): readonly SentLibraryRequest[] => [...sentRequests];

/**
 * For component tests only. Answers every request for the library and every call that a mock holds, each with the
 * answer the mock named when the request arrived. The mock worker calls it when the mocks are reset and before it
 * stops.
 */
export const releaseHeldLibraryRequests = (): void => {
  heldAnswers.splice(0).forEach((release) => {
    release();
  });
};

/**
 * For component tests only. Answers every held request, makes the route answer an empty library and every call answer
 * success again, empties the list of the sent calls and counts the requests for the library from zero.
 */
export const resetLibraryMockState = (): void => {
  releaseHeldLibraryRequests();
  libraryNow = defaultLibraryMock.library;
  callsNow = defaultCallAnswers;
  sentRequests.length = 0;
  reads = 0;
};

const holdUntilReleased = (): Promise<void> =>
  new Promise((release) => {
    heldAnswers.push(release);
  });

const isLibrary = (answer: LibraryMockAnswer): answer is LibraryResponseDto =>
  typeof answer === "object" && "libraryId" in answer;

const isLate = <Late>(answer: Late): answer is Extract<Late, { readonly late: unknown }> =>
  typeof answer === "object" && answer !== null && "late" in answer;

const emptyLibraryOf = (session: AccountSessionMock): LibraryResponseDto =>
  session === "signed-in-as-another" ? { ...mockEmptyLibrary, libraryId: anotherLibraryId } : mockEmptyLibrary;

/**
 * Reads the library an answer stands for.
 *
 * @param answer - What the mock answers.
 * @param session - The session of the request.
 * @returns The library, or the answer itself when it is no success.
 */
const libraryOf = (answer: LibraryMockAnswer, session: AccountSessionMock): LibraryResponseDto | RefusingAnswer => {
  if (answer === "empty" || answer === "loading") {
    return emptyLibraryOf(session);
  }
  return isLate(answer) ? answer.late : answer;
};

/**
 * Stores a profile as the server does: the version grows by one, and the next request for the library answers the
 * profile. A mock that names a failure, a held answer or the library of another account for the route keeps it.
 *
 * @param body - The body of the accepted call.
 * @returns The stored profile, which is the answer of the call.
 */
const storeProfile = (body: unknown) => {
  const { libraryId, fullName, location, version } = SaveProfileRequestDto.parse(body);
  const profile = { version: (version ?? 0) + 1, fullName: fullName ?? "", location: location ?? null };
  const library = libraryNow === "empty" ? emptyLibraryOf(mockedSession()) : libraryNow;
  libraryNow = isLibrary(library) && library.libraryId === libraryId ? { ...library, profile } : libraryNow;
  return profile;
};

/**
 * What an accepted call stores, by its operation. Each function takes the body of the call and gives its answer.
 */
const acceptedCalls: Readonly<Record<LibraryOperationName, (body: unknown) => object>> = {
  saveProfile: storeProfile,
};

/**
 * What the handlers are built with: the functions of MSW and the generated library mocks.
 */
interface LibraryMockTools {
  readonly http: typeof MswModule.http;
  readonly HttpResponse: typeof MswModule.HttpResponse;
  readonly generated: typeof LibraryMswModule;
}

/**
 * Builds the handler of the route of the library. It reads the answer and the session when a request arrives.
 */
const readHandler = ({ http, HttpResponse, generated }: LibraryMockTools): RequestHandler =>
  http.get(generated.getGetLibraryMockHandler().info.path, async () => {
    reads += 1;
    const session = mockedSession();
    const answer = libraryNow;
    if (session === "signed-out") {
      return responseOf({ HttpResponse }, "NotSignedIn");
    }
    if (answer === "loading" || isLate(answer)) {
      await holdUntilReleased();
    }
    const library = libraryOf(answer, session);
    return isLibrary(library) ? HttpResponse.json(library, { status: 200 }) : responseOf({ HttpResponse }, library);
  });

/**
 * Builds the handler of one call. The call is written down before it is answered, and its answer is the one the mock
 * named when it arrived. A signed-out session gets the refusal of the server.
 *
 * @param tools - MSW and the generated library mocks.
 * @param operation - The call.
 * @param route - The handler of the generated mocks, for the method and the path of the call.
 * @returns The handler.
 */
const callHandler = (
  { http, HttpResponse }: LibraryMockTools,
  operation: LibraryOperationName,
  { info: { method, path } }: HttpHandler,
): RequestHandler =>
  (method === "PUT" ? http.put : http.post)(path, async ({ request }) => {
    const body: unknown = await request.json();
    const answer = mockedSession() === "signed-out" ? "NotSignedIn" : callsNow[operation];
    sentRequests.push({ operation, body });
    if (answer === "loading" || isLate(answer)) {
      await holdUntilReleased();
    }
    return answer === "ok" || answer === "loading"
      ? HttpResponse.json(acceptedCalls[operation](body), { status: 200 })
      : responseOf({ HttpResponse }, isLate(answer) ? answer.late : answer);
  });

/**
 * For component tests only. Puts a library mock in place and builds its MSW handlers: the one of the library and one
 * for each call that changes it. A handler reads the answer and the session of the account mock when a request arrives,
 * so it follows a later sign-in or sign-out. A signed-out session gets the refusal of the server, a 401 with the code
 * `NotSignedIn`, whatever the mock names, so a page that asks for the library of a visitor is seen. MSW and the
 * generated mocks are loaded with dynamic imports, so the production bundle carries no mock code.
 *
 * @param mock - The state of the library API.
 * @returns The handlers of the routes.
 */
export const createLibraryMockHandlers = async (mock: LibraryMock): Promise<readonly RequestHandler[]> => {
  const [generated, { HttpResponse, http }] = await Promise.all([
    import("./generated/mocks/library/library.msw"),
    import("msw"),
  ]);
  const tools: LibraryMockTools = { http, HttpResponse, generated };
  libraryNow = mock.library ?? libraryNow;
  callsNow = { ...callsNow, ...mock.calls };
  return [readHandler(tools), callHandler(tools, "saveProfile", generated.getSaveProfileMockHandler())];
};
