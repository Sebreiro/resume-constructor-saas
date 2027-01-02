import type * as MswModule from "msw";
import type { HttpHandler, PathParams, RequestHandler } from "msw";
import { mockedSession, responseOf } from "./account-mock-scenarios";
import type { RefusingAnswer } from "./account-mock-scenarios";
import type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import type * as LibraryMswModule from "./generated/mocks/library/library.msw";
import { isOverfull, libraryMockCalls, libraryMockKindNames, saveMockedProfile } from "./library-mock-item-answers";
import type { LibraryOperationName, SentLibraryRequest } from "./library-mock-item-answers";
import type { LibraryCall, LibraryCallEnd } from "./library-mock-kind";
import {
  firstLibraryAnswer,
  isLate,
  isLibrary,
  libraryAnswerNow,
  libraryOf,
  setLibraryAnswer,
  storedLibrary,
} from "./library-mock-store";
import type { LibraryMockAnswer } from "./library-mock-store";

export { mockCreatedAt, mockEmptyLibrary, mockFilledLibrary } from "./library-mock-fixtures";
export type { LibraryOperationName, SentLibraryRequest } from "./library-mock-item-answers";
export type { LibraryMockAnswer } from "./library-mock-store";

/**
 * For component tests only. What a call that changes the library answers.
 *
 * - `ok` stores the change, so the next request for the library answers it. What does not fit the stored library is
 *   refused as the server refuses it: an item or a parent that is not there, another version than the stored one, an
 *   order that is not the one of the whole list, a list or a library that is full, and a value that is missing or too
 *   long. The deletion of the only role of a job is not refused: a test names `LastRole` itself.
 * - `loading` holds the call until {@link releaseHeldLibraryRequests} runs or the mocks are reset, and then answers as
 *   `ok` does.
 * - The object form holds the call in the same way and then refuses it, for a test of a refusal that arrives late.
 * - Every other answer refuses the call as the same answer of an account call does, and stores nothing.
 */
export type LibraryCallAnswer = "ok" | "loading" | { readonly late: RefusingAnswer } | RefusingAnswer;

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
 * The library mock the worker starts with and returns to at every reset: an empty library.
 */
export const defaultLibraryMock = { library: firstLibraryAnswer } as const satisfies LibraryMock;

type CallAnswers = NonNullable<LibraryMock["calls"]>;

/**
 * What each call answers now; a call that is not named answers `ok`. The handler of a call reads it when a request
 * arrives.
 */
let callsNow: CallAnswers = {};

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
  setLibraryAnswer(firstLibraryAnswer);
  callsNow = {};
  sentRequests.length = 0;
  reads = 0;
};

const holdUntilReleased = (): Promise<void> =>
  new Promise((release) => {
    heldAnswers.push(release);
  });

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
    const answer = libraryAnswerNow();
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
 * Reads what a request names beside its body: the id in its path and the version in its query.
 */
const namedBy = (url: string, params: PathParams): Pick<SentLibraryRequest, "id" | "version"> => {
  const [, id] = Object.entries(params).find(([name]) => name.endsWith("Id")) ?? [];
  const version = new URL(url).searchParams.get("version");
  return { ...(typeof id === "string" ? { id } : {}), ...(version === null ? {} : { version: Number(version) }) };
};

/**
 * Tells how a call ends on a library. One that gives the library too many items is refused.
 */
const endOn = (
  library: LibraryResponseDto | undefined,
  call: LibraryCall,
  sent: SentLibraryRequest,
): LibraryCallEnd => {
  const end = call(library, sent);
  const isFull = library !== undefined && !("refusal" in end) && end.library && isOverfull(library, end.library);
  return isFull === true ? { refusal: "LibraryFull" } : end;
};

/**
 * Makes a call change the stored library, so the next request for the library answers the change. A refused call stores
 * nothing. A test may put another library in place while a call is held. What the library of the arrival accepted is
 * still accepted then, as a server does that stored the change before the other one came, and it changes nothing of the
 * library of the test.
 *
 * @param arrived - The library when the call arrived.
 * @param call - What the call does.
 * @param sent - The call as it arrived.
 * @returns How it ended.
 */
const storeCall = (
  arrived: LibraryResponseDto | undefined,
  call: LibraryCall,
  sent: SentLibraryRequest,
): LibraryCallEnd => {
  const end = endOn(storedLibrary(), call, sent);
  if ("refusal" in end) {
    return endOn(arrived, call, sent);
  }
  if (end.library !== undefined) {
    setLibraryAnswer(end.library);
  }
  return end;
};

/**
 * Builds the handler of one call. The call is written down before it is answered, and its answer is the one the mock
 * named when it arrived. A signed-out session gets the refusal of the server.
 *
 * @param tools - MSW and the generated library mocks.
 * @param operation - The call.
 * @param route - The handler of the generated mocks, for the method and the path of the call.
 * @param call - What the call does to the library when the mock accepts it.
 * @returns The handler.
 */
const callHandler = (
  { http, HttpResponse }: LibraryMockTools,
  operation: LibraryOperationName,
  { info: { method, path } }: HttpHandler,
  call: LibraryCall,
): RequestHandler => {
  const methods = { PUT: http.put, POST: http.post, DELETE: http.delete };
  const on = methods[method as keyof typeof methods];

  return on(path, async ({ request, params }) => {
    const text = await request.text();
    const sent: SentLibraryRequest = {
      operation,
      ...(text === "" ? {} : { body: JSON.parse(text) as unknown }),
      ...namedBy(request.url, params),
    };
    const answer = mockedSession() === "signed-out" ? "NotSignedIn" : (callsNow[operation] ?? "ok");
    const arrived = storedLibrary();
    sentRequests.push(sent);
    if (answer === "loading" || isLate(answer)) {
      await holdUntilReleased();
    }
    if (answer !== "ok" && answer !== "loading") {
      return responseOf({ HttpResponse }, isLate(answer) ? answer.late : answer);
    }
    const end = storeCall(arrived, call, sent);
    if ("refusal" in end) {
      return responseOf({ HttpResponse }, end.refusal);
    }
    return end.item === undefined
      ? new HttpResponse(null, { status: 204 })
      : HttpResponse.json(end.item, { status: 200 });
  });
};

/**
 * Builds the handlers of the four calls of a kind. The first handler whose path fits takes a request, so the order of a
 * list comes before an item of it.
 */
const kindHandlers = (
  tools: LibraryMockTools,
  [one, many]: (typeof libraryMockKindNames)[number],
): readonly RequestHandler[] => {
  const { generated } = tools;
  const { add, order, edit, remove } = libraryMockCalls[one];
  return [
    callHandler(tools, `add${one}`, generated[`getAdd${one}MockHandler` as const](), add),
    callHandler(tools, `order${many}`, generated[`getOrder${many}MockHandler` as const](), order),
    callHandler(tools, `edit${one}`, generated[`getEdit${one}MockHandler` as const](), edit),
    callHandler(tools, `delete${one}`, generated[`getDelete${one}MockHandler` as const](), remove),
  ];
};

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
  setLibraryAnswer(mock.library ?? libraryAnswerNow());
  callsNow = { ...callsNow, ...mock.calls };
  return [
    readHandler(tools),
    callHandler(tools, "saveProfile", generated.getSaveProfileMockHandler(), saveMockedProfile),
    ...libraryMockKindNames.flatMap((names) => kindHandlers(tools, names)),
  ];
};
