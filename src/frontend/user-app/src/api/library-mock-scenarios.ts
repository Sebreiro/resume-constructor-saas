import type { RequestHandler } from "msw";
import { mockedSession, responseOf } from "./account-mock-scenarios";
import type { AccountSessionMock, RefusingAnswer } from "./account-mock-scenarios";
import type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";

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
 * For component tests only. The state of the library API for a test. A member that is left out keeps what was in
 * place before.
 */
export interface LibraryMock {
  /** What the route of the library answers from now on. */
  readonly library?: LibraryMockAnswer;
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

let reads = 0;

const heldAnswers: (() => void)[] = [];

/**
 * For component tests only. Tells how many requests for the library the mock worker took since the last reset. A
 * request is counted when it arrives, so a held one is in the number too.
 *
 * @returns The number.
 */
export const libraryReads = (): number => reads;

/**
 * For component tests only. Answers every request for the library that a mock holds, each with the answer the mock
 * named when the request arrived. The mock worker calls it when the mocks are reset and before it stops.
 */
export const releaseHeldLibraryRequests = (): void => {
  heldAnswers.splice(0).forEach((release) => {
    release();
  });
};

/**
 * For component tests only. Answers every held request for the library, makes the route answer an empty library again
 * and counts the requests from zero.
 */
export const resetLibraryMockState = (): void => {
  releaseHeldLibraryRequests();
  libraryNow = defaultLibraryMock.library;
  reads = 0;
};

const isLibrary = (answer: LibraryMockAnswer): answer is LibraryResponseDto =>
  typeof answer === "object" && "libraryId" in answer;

const isLate = (answer: LibraryMockAnswer): answer is { readonly late: LibraryResponseDto } =>
  typeof answer === "object" && "late" in answer;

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
 * For component tests only. Puts a library mock in place and builds its MSW handler. The handler reads the answer and
 * the session of the account mock when a request arrives, so it follows a later sign-in or sign-out. A signed-out
 * session gets the refusal of the server, a 401 with the code `NotSignedIn`, whatever the mock names, so a page that
 * asks for the library of a visitor is seen. MSW and the generated mocks are loaded with dynamic imports, so the
 * production bundle carries no mock code.
 *
 * @param mock - The state of the library API.
 * @returns The handler of the route.
 */
export const createLibraryMockHandlers = async (mock: LibraryMock): Promise<readonly RequestHandler[]> => {
  const [{ getGetLibraryMockHandler }, { HttpResponse, http }] = await Promise.all([
    import("./generated/mocks/library/library.msw"),
    import("msw"),
  ]);
  libraryNow = mock.library ?? libraryNow;
  const handler = http.get(getGetLibraryMockHandler().info.path, async () => {
    reads += 1;
    const session = mockedSession();
    const answer = libraryNow;
    if (session === "signed-out") {
      return responseOf({ HttpResponse }, "NotSignedIn");
    }
    if (answer === "loading" || isLate(answer)) {
      await new Promise<void>((release) => {
        heldAnswers.push(release);
      });
    }
    const library = libraryOf(answer, session);
    return isLibrary(library) ? HttpResponse.json(library, { status: 200 }) : responseOf({ HttpResponse }, library);
  });
  return [handler];
};
