import type * as MswModule from "msw";
import type { PathParams, RequestHandler } from "msw";
import { mockedSession, responseOf } from "./account-mock-scenarios";
import type { RefusingAnswer } from "./account-mock-scenarios";
import type { ResumeResponseDto } from "./generated/model/resume-response-dto.zod";
import type * as ResumesMswModule from "./generated/mocks/resumes/resumes.msw";
import { mockEmptyLibrary } from "./library-mock-fixtures";
import { isLate, isLibrary, libraryAnswerNow, libraryOf } from "./library-mock-store";
import type { MockedResumes, ResumeRequest, ResumeRequestEnd, resumeMockCalls } from "./resume-mock-store";

export { mockResumes } from "./resume-mock-fixtures";

/**
 * For component tests only. A route of the resumes, by the name of its operation in the contract.
 */
export type ResumeOperationName = keyof typeof resumeMockCalls;

/**
 * For component tests only. What a route of the resumes answers.
 *
 * - `ok` does what the server does with the resumes of the mock, and refuses what it refuses.
 * - `loading` does the same when the request arrives, and holds the answer until {@link releaseHeldResumeRequests} runs
 *   or the mocks are reset. So a read that is held gives the resume of the moment it was sent.
 * - The object form holds the answer in the same way and then refuses the request, for a refusal that arrives late.
 * - Every other answer refuses the request as the same answer of an account call does, and stores nothing.
 */
export type ResumeCallAnswer = "ok" | "loading" | { readonly late: RefusingAnswer } | RefusingAnswer;

/**
 * For component tests only. The state of the API of the resumes for a test. A member that is left out keeps what was
 * in place before.
 */
export interface ResumesMock {
  /**
   * The resumes the server holds, in the order of the list. They are those of whoever is signed in, so a test of two
   * people puts the ones of the second in place when it changes the account. Their items are those of the library mock.
   */
  readonly resumes?: readonly ResumeResponseDto[];

  /** What each named route answers from now on; every route answers `ok` at the start. */
  readonly calls?: Readonly<Partial<Record<ResumeOperationName, ResumeCallAnswer>>>;
}

/**
 * For component tests only. A request that changes a resume, as the mock worker took it.
 */
export interface SentResumeRequest extends ResumeRequest {
  /** The operation that was called. */
  readonly operation: ResumeOperationName;
}

/**
 * The mock of the resumes the worker starts with and returns to at every reset: no resume.
 */
export const defaultResumesMock = { resumes: [] } as const satisfies ResumesMock;

/**
 * An answer that is ready and waits for the test.
 */
interface HeldAnswer {
  readonly operation: ResumeOperationName;
  readonly release: () => void;
}

let resumesNow: readonly ResumeResponseDto[] = defaultResumesMock.resumes;

let callsNow: NonNullable<ResumesMock["calls"]> = {};

const takenRequests: SentResumeRequest[] = [];

let heldAnswers: readonly HeldAnswer[] = [];

const isRead = ({ operation }: SentResumeRequest): boolean => operation === "listResumes" || operation === "getResume";

/**
 * For component tests only. Tells how many requests for the list and for one resume the mock worker took since the last
 * reset. A request is counted when it arrives, so a held one is in the number too, and so is each repetition of a read
 * that failed.
 *
 * @returns Both numbers.
 */
export const resumeReads = (): { readonly list: number; readonly resume: number } => {
  const countOf = (name: ResumeOperationName) => takenRequests.filter(({ operation }) => operation === name).length;
  return { list: countOf("listResumes"), resume: countOf("getResume") };
};

/**
 * For component tests only. Lists the requests that change a resume the mock worker took since the last reset, in the
 * order they arrived. A request is in the list before it gets its answer, so a held one is there too.
 *
 * @returns A copy of the list.
 */
export const sentResumeRequests = (): readonly SentResumeRequest[] => takenRequests.filter((sent) => !isRead(sent));

/**
 * For component tests only. Lets the held answers go: those of one route, or all of them. The mock worker calls it when
 * the mocks are reset and before it stops.
 *
 * @param operation - The route; every route when absent.
 */
export const releaseHeldResumeRequests = (operation?: ResumeOperationName): void => {
  const isMeant = (held: HeldAnswer): boolean => operation === undefined || held.operation === operation;
  const meant = heldAnswers.filter(isMeant);
  heldAnswers = heldAnswers.filter((held) => !isMeant(held));
  meant.forEach(({ release }) => {
    release();
  });
};

/**
 * For component tests only. Lets every held answer go, takes every resume away, makes every route answer `ok` again and
 * forgets the requests it took.
 */
export const resetResumesMockState = (): void => {
  releaseHeldResumeRequests();
  resumesNow = defaultResumesMock.resumes;
  callsNow = {};
  takenRequests.length = 0;
};

/**
 * Gives what the server holds for the session of this moment. The library is the one of the library mock, also while
 * the answer with it is held.
 */
const serverNow = (): MockedResumes => {
  const session = mockedSession();
  const library = libraryOf(libraryAnswerNow(), session);
  const empty = libraryOf("empty", session);
  const { libraryId } = [library, empty].find(isLibrary) ?? mockEmptyLibrary;
  return { libraryId, library: isLibrary(library) ? library : undefined, resumes: resumesNow };
};

interface ResumeMockTools {
  readonly http: typeof MswModule.http;
  readonly HttpResponse: typeof MswModule.HttpResponse;
  readonly calls: typeof resumeMockCalls;
}

const requestOf = async (request: Request, { resumeId }: PathParams): Promise<ResumeRequest> => {
  const body = await request.text();
  const version = new URL(request.url).searchParams.get("version");
  return {
    ...(typeof resumeId === "string" ? { id: resumeId } : {}),
    ...(body === "" ? {} : { body: JSON.parse(body) as unknown }),
    ...(version === null ? {} : { version: Number(version) }),
  };
};

/**
 * Ends a request as the mock names it, and stores what it changed. A signed-out session gets the refusal of the server.
 */
const endOf = (calls: typeof resumeMockCalls, sent: SentResumeRequest, answer: ResumeCallAnswer): ResumeRequestEnd => {
  if (mockedSession() === "signed-out") {
    return { refusal: "NotSignedIn" };
  }
  if (answer !== "ok" && answer !== "loading") {
    return { refusal: isLate(answer) ? answer.late : answer };
  }
  const end = calls[sent.operation](serverNow(), sent);
  resumesNow = "resumes" in end ? end.resumes : resumesNow;
  return end;
};

/**
 * Builds the handler of one route. The method and the path are those of the generated mock.
 */
const handlerOf = (
  { http, HttpResponse, calls }: ResumeMockTools,
  operation: ResumeOperationName,
  { info: { method, path } }: ReturnType<typeof ResumesMswModule.getListResumesMockHandler>,
): RequestHandler => {
  const on = { GET: http.get, POST: http.post, PUT: http.put, DELETE: http.delete }[String(method)] ?? http.all;

  return on(path, async ({ request, params }) => {
    const sent = { operation, ...(await requestOf(request, params)) };
    const answer = callsNow[operation] ?? "ok";
    takenRequests.push(sent);
    const end = endOf(calls, sent, answer);
    if (answer === "loading" || isLate(answer)) {
      await new Promise<void>((release) => {
        heldAnswers = [...heldAnswers, { operation, release }];
      });
    }
    if ("refusal" in end) {
      return responseOf({ HttpResponse }, end.refusal);
    }
    return end.answer === undefined ? new HttpResponse(null, { status: 204 }) : HttpResponse.json(end.answer);
  });
};

/**
 * For component tests only. Puts a mock of the resumes in place and builds its MSW handlers, one for each route. A
 * handler reads the session, the library and the answer when a request arrives, so it follows a later sign-in or
 * sign-out. The first handler whose path fits takes a request, so the longer paths come before the one of a resume.
 * MSW, the generated mocks and the store are loaded with dynamic imports, so the production bundle carries no mock
 * code.
 *
 * @param mock - The state of the API of the resumes.
 * @returns The handlers of the routes.
 */
export const createResumesMockHandlers = async (mock: ResumesMock): Promise<readonly RequestHandler[]> => {
  const [generated, { resumeMockCalls: calls }, { HttpResponse, http }] = await Promise.all([
    import("./generated/mocks/resumes/resumes.msw"),
    import("./resume-mock-store"),
    import("msw"),
  ]);
  const tools: ResumeMockTools = { http, HttpResponse, calls };
  resumesNow = mock.resumes ?? resumesNow;
  callsNow = { ...callsNow, ...mock.calls };
  return [
    handlerOf(tools, "orderResumeItems", generated.getOrderResumeItemsMockHandler()),
    handlerOf(tools, "showResumeItems", generated.getShowResumeItemsMockHandler()),
    handlerOf(tools, "orderResumeSections", generated.getOrderResumeSectionsMockHandler()),
    handlerOf(tools, "listResumes", generated.getListResumesMockHandler()),
    handlerOf(tools, "createResume", generated.getCreateResumeMockHandler()),
    handlerOf(tools, "getResume", generated.getGetResumeMockHandler()),
    handlerOf(tools, "renameResume", generated.getRenameResumeMockHandler()),
    handlerOf(tools, "deleteResume", generated.getDeleteResumeMockHandler()),
  ];
};
