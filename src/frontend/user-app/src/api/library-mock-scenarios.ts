import type * as MswModule from "msw";
import type { HttpHandler, PathParams, RequestHandler } from "msw";
import { mockedSession, responseOf } from "./account-mock-scenarios";
import type { AccountSessionMock, RefusingAnswer } from "./account-mock-scenarios";
import type * as LibraryMswModule from "./generated/mocks/library/library.msw";
import { AddBulletRequestDto } from "./generated/model/add-bullet-request-dto.zod";
import { AddContactRequestDto } from "./generated/model/add-contact-request-dto.zod";
import { AddJobRequestDto } from "./generated/model/add-job-request-dto.zod";
import type { BulletResponseDto } from "./generated/model/bullet-response-dto.zod";
import type { ContactResponseDto } from "./generated/model/contact-response-dto.zod";
import { EditBulletRequestDto } from "./generated/model/edit-bullet-request-dto.zod";
import { EditContactRequestDto } from "./generated/model/edit-contact-request-dto.zod";
import { EditJobRequestDto } from "./generated/model/edit-job-request-dto.zod";
import { EditRoleRequestDto } from "./generated/model/edit-role-request-dto.zod";
import type { JobResponseDto } from "./generated/model/job-response-dto.zod";
import type { LibraryResponseDto } from "./generated/model/library-response-dto.zod";
import { OrderRequestDto } from "./generated/model/order-request-dto.zod";
import { RoleRequestDto } from "./generated/model/role-request-dto.zod";
import type { RoleResponseDto } from "./generated/model/role-response-dto.zod";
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
 * - `ok` stores the change, so the next request for the library answers it. An edit or a deletion with another version
 *   than the one of the stored item is refused with `ItemChanged`, as the server does.
 * - `loading` holds the call until {@link releaseHeldLibraryRequests} runs or the mocks are reset, and then answers as
 *   `ok` does.
 * - The object form holds the call in the same way and then refuses it, for a test of a refusal that arrives late.
 * - Every other answer refuses the call as the same answer of an account call does, and stores nothing.
 */
export type LibraryCallAnswer = "ok" | "loading" | { readonly late: RefusingAnswer } | RefusingAnswer;

/**
 * For component tests only. The calls of the library API a mock can answer, by the names of their operations.
 */
export type LibraryOperationName =
  | "saveProfile"
  | "addContact"
  | "editContact"
  | "deleteContact"
  | "orderContacts"
  | "addJob"
  | "editJob"
  | "deleteJob"
  | "orderJobs"
  | "addRole"
  | "editRole"
  | "deleteRole"
  | "orderRoles"
  | "addBullet"
  | "editBullet"
  | "deleteBullet"
  | "orderBullets";

/**
 * For component tests only. A call the app sent to the library API.
 */
export interface SentLibraryRequest {
  /** The operation. */
  readonly operation: LibraryOperationName;

  /** The JSON body; left out for a call that has none, such as a deletion. */
  readonly body?: unknown;

  /** The id in the path; left out for a call that names no item there. */
  readonly id?: string;

  /** The version in the query, which a deletion sends. */
  readonly version?: number;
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
 * For component tests only. The moment at which every item of a mocked library was made, as the server writes it.
 */
export const mockCreatedAt = "2027-01-02T08:30:00+00:00";

/**
 * For component tests only. The library of the `signed-in` session while nothing was added to it.
 */
export const mockEmptyLibrary: LibraryResponseDto = {
  libraryId: "01980000-0000-7000-8000-000000000001",
  profile: null,
  contacts: [],
  jobs: [],
  summaries: [],
  education: [],
  skillGroups: [],
  spokenLanguages: [],
  projects: [],
  certifications: [],
  customSections: [],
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
  ...mockEmptyLibrary,
  libraryId: mockEmptyLibrary.libraryId,
  profile: { version: 1, fullName: "Ada Pérez", location: "Lisbon" },
  contacts: [
    {
      id: "01980000-0000-7000-8000-000000000011",
      version: 1,
      createdAt: mockCreatedAt,
      type: "Email",
      value: "ada@example.test",
      label: null,
    },
    {
      id: "01980000-0000-7000-8000-000000000012",
      version: 1,
      createdAt: mockCreatedAt,
      type: "Other",
      value: "https://ada.example.test/talks",
      label: "Talks",
    },
  ],
  jobs: [
    {
      id: "01980000-0000-7000-8000-000000000021",
      version: 1,
      createdAt: mockCreatedAt,
      company: "Example Works",
      description: "A maker of everything",
      roles: [
        {
          id: "01980000-0000-7000-8000-000000000031",
          version: 1,
          createdAt: mockCreatedAt,
          title: "Senior engineer",
          start: "2021-03",
          end: null,
          location: "Lisbon",
          bullets: [
            {
              id: "01980000-0000-7000-8000-000000000041",
              version: 1,
              createdAt: mockCreatedAt,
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

const defaultCallAnswers: Readonly<Record<LibraryOperationName, LibraryCallAnswer>> = {
  saveProfile: "ok",
  addContact: "ok",
  editContact: "ok",
  deleteContact: "ok",
  orderContacts: "ok",
  addJob: "ok",
  editJob: "ok",
  deleteJob: "ok",
  orderJobs: "ok",
  addRole: "ok",
  editRole: "ok",
  deleteRole: "ok",
  orderRoles: "ok",
  addBullet: "ok",
  editBullet: "ok",
  deleteBullet: "ok",
  orderBullets: "ok",
};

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
 * Changes the library the next request answers. A mock that names a failure, a held answer or the library of another
 * account for the route keeps it.
 *
 * @param change - Builds the library after the change.
 * @param libraryId - The library the call names in its body; a call without one changes the library of the session.
 */
const changeLibrary = (change: (library: LibraryResponseDto) => LibraryResponseDto, libraryId?: string): void => {
  const library = libraryNow === "empty" ? emptyLibraryOf(mockedSession()) : libraryNow;
  if (isLibrary(library) && (libraryId ?? library.libraryId) === library.libraryId) {
    libraryNow = change(library);
  }
};

const changeContacts = (
  change: (contacts: readonly ContactResponseDto[]) => ContactResponseDto[],
  libraryId?: string,
): void => {
  changeLibrary((library) => ({ ...library, contacts: change(library.contacts) }), libraryId);
};

const changeJobs = (change: (jobs: readonly JobResponseDto[]) => JobResponseDto[], libraryId?: string): void => {
  changeLibrary((library) => ({ ...library, jobs: change(library.jobs) }), libraryId);
};

/**
 * Changes the roles of every job. The change also gets the id of the job.
 */
const changeRoles = (change: (roles: readonly RoleResponseDto[], jobId: string) => RoleResponseDto[]): void => {
  changeJobs((jobs) => jobs.map((job) => ({ ...job, roles: change(job.roles, job.id) })));
};

/**
 * Changes the bullets of every role. The change also gets the id of the role.
 */
const changeBullets = (
  change: (bullets: readonly BulletResponseDto[], roleId: string) => BulletResponseDto[],
): void => {
  changeRoles((roles) => roles.map((role) => ({ ...role, bullets: change(role.bullets, role.id) })));
};

const jobsNow = (): readonly JobResponseDto[] => (isLibrary(libraryNow) ? libraryNow.jobs : []);

/**
 * An item of any list.
 */
interface StoredRow {
  /** Its id. */
  readonly id: string;
}

/**
 * An item a call can name, with its version and the moment it was made.
 */
interface VersionedRow extends StoredRow {
  /** Its version. */
  readonly version: number;

  /** The moment it was made. */
  readonly createdAt: string;
}

const rowsNow = (): readonly VersionedRow[] => {
  const roles = jobsNow().flatMap((job) => job.roles);
  const contacts = isLibrary(libraryNow) ? libraryNow.contacts : [];
  return [...contacts, ...jobsNow(), ...roles, ...roles.flatMap(({ bullets }) => bullets)];
};

const replacedBy =
  <Item extends StoredRow>(item: Item) =>
  (items: readonly Item[]): Item[] =>
    items.map((stored) => (stored.id === item.id ? item : stored));

const without =
  (id: string | undefined) =>
  <Item extends StoredRow>(items: readonly Item[]): Item[] =>
    items.filter((stored) => stored.id !== id);

const inOrderOf = (body: unknown) => {
  const { ids } = OrderRequestDto.parse(body);
  return <Item extends StoredRow>(items: readonly Item[]): Item[] =>
    items.toSorted((one, other) => ids.indexOf(one.id) - ids.indexOf(other.id));
};

/**
 * What the server gives every new item: an id, the first version and the moment it is made.
 */
const newItem = () => ({ id: crypto.randomUUID(), version: 1, createdAt: new Date().toISOString() });

/**
 * Reads the moment an item was made, which an edit keeps.
 */
const createdAtOf = (id: string): string => rowsNow().find((stored) => stored.id === id)?.createdAt ?? mockCreatedAt;

const newRoleOf = ({ title, start, end, location }: RoleRequestDto): RoleResponseDto => ({
  ...newItem(),
  title: title ?? "",
  start: start ?? "",
  end: end ?? null,
  location: location ?? null,
  bullets: [],
});

/**
 * What an accepted call stores, by its operation, as the server does: the version of an item grows by one, a new item
 * goes to the end of its list, and the next request for the library answers the change. Each function gives the answer
 * of the call: the stored item, or nothing for a deletion and an order.
 */
const acceptedCalls: Readonly<Record<LibraryOperationName, (sent: SentLibraryRequest) => object | undefined>> = {
  saveProfile: ({ body }) => {
    const { libraryId, fullName, location, version } = SaveProfileRequestDto.parse(body);
    const profile = { version: (version ?? 0) + 1, fullName: fullName ?? "", location: location ?? null };
    changeLibrary((library) => ({ ...library, profile }), libraryId);
    return profile;
  },
  addContact: ({ body }) => {
    const { libraryId, type, value, label } = AddContactRequestDto.parse(body);
    const contact = { ...newItem(), type, value: value ?? "", label: label ?? null };
    changeContacts((contacts) => [...contacts, contact], libraryId);
    return contact;
  },
  editContact: ({ id = "", body }) => {
    const { version, type, value, label } = EditContactRequestDto.parse(body);
    const contact: ContactResponseDto = {
      id,
      version: version + 1,
      createdAt: createdAtOf(id),
      type,
      value: value ?? "",
      label: label ?? null,
    };
    changeContacts(replacedBy(contact));
    return contact;
  },
  deleteContact: ({ id }) => {
    changeContacts(without(id));
    return undefined;
  },
  orderContacts: ({ body }) => {
    changeContacts(inOrderOf(body));
    return undefined;
  },
  addJob: ({ body }) => {
    const { libraryId, company, description, role } = AddJobRequestDto.parse(body);
    const values = { company: company ?? "", description: description ?? null };
    const job = { ...newItem(), ...values, roles: [newRoleOf(role)] };
    changeJobs((jobs) => [...jobs, job], libraryId);
    return job;
  },
  editJob: ({ id = "", body }) => {
    const { version, company, description } = EditJobRequestDto.parse(body);
    const roles = jobsNow().find((job) => job.id === id)?.roles ?? [];
    const job: JobResponseDto = {
      id,
      version: version + 1,
      createdAt: createdAtOf(id),
      company: company ?? "",
      description: description ?? null,
      roles,
    };
    changeJobs(replacedBy(job));
    return job;
  },
  deleteJob: ({ id }) => {
    changeJobs(without(id));
    return undefined;
  },
  orderJobs: ({ body }) => {
    changeJobs(inOrderOf(body));
    return undefined;
  },
  addRole: ({ id, body }) => {
    const role = newRoleOf(RoleRequestDto.parse(body));
    changeRoles((roles, jobId) => (jobId === id ? [...roles, role] : [...roles]));
    return role;
  },
  editRole: ({ id = "", body }) => {
    const { version, ...values } = EditRoleRequestDto.parse(body);
    const roles = jobsNow().flatMap((job) => job.roles);
    const bullets = roles.find((role) => role.id === id)?.bullets ?? [];
    const role = { ...newRoleOf(values), id, version: version + 1, createdAt: createdAtOf(id), bullets };
    changeRoles(replacedBy(role));
    return role;
  },
  deleteRole: ({ id }) => {
    changeRoles(without(id));
    return undefined;
  },
  orderRoles: ({ body }) => {
    changeRoles(inOrderOf(body));
    return undefined;
  },
  addBullet: ({ id, body }) => {
    const bullet = { ...newItem(), runs: AddBulletRequestDto.parse(body).runs ?? [] };
    changeBullets((bullets, roleId) => (roleId === id ? [...bullets, bullet] : [...bullets]));
    return bullet;
  },
  editBullet: ({ id = "", body }) => {
    const { version, runs } = EditBulletRequestDto.parse(body);
    const bullet: BulletResponseDto = { id, version: version + 1, createdAt: createdAtOf(id), runs: runs ?? [] };
    changeBullets(replacedBy(bullet));
    return bullet;
  },
  deleteBullet: ({ id }) => {
    changeBullets(without(id));
    return undefined;
  },
  orderBullets: ({ body }) => {
    changeBullets(inOrderOf(body));
    return undefined;
  },
};

const isProfileChanged = (body: unknown): boolean => {
  const { libraryId, version } = SaveProfileRequestDto.parse(body);
  const library = libraryNow === "empty" ? emptyLibraryOf(mockedSession()) : libraryNow;
  return isLibrary(library) && library.libraryId === libraryId && library.profile?.version !== version;
};

/**
 * Tells whether an edit or a deletion names another version than the stored item has. A call that names no stored item
 * is not compared, and neither is one while the mock names no library to compare with.
 */
const isItemChanged = ({ operation, id, body, version }: SentLibraryRequest): boolean => {
  if (operation === "saveProfile") {
    return isProfileChanged(body);
  }
  const sent = operation.startsWith("edit") ? EditJobRequestDto.parse(body).version : version;
  const row = rowsNow().find((stored) => stored.id === id);
  return sent !== undefined && row !== undefined && row.version !== sent;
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
 * Reads what a request names beside its body: the id in its path and the version in its query.
 */
const namedBy = (url: string, params: PathParams): Pick<SentLibraryRequest, "id" | "version"> => {
  const [, id] = Object.entries(params).find(([name]) => name.endsWith("Id")) ?? [];
  const version = new URL(url).searchParams.get("version");
  return { ...(typeof id === "string" ? { id } : {}), ...(version === null ? {} : { version: Number(version) }) };
};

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
    const answer = mockedSession() === "signed-out" ? "NotSignedIn" : callsNow[operation];
    sentRequests.push(sent);
    if (answer === "loading" || isLate(answer)) {
      await holdUntilReleased();
    }
    if (answer !== "ok" && answer !== "loading") {
      return responseOf({ HttpResponse }, isLate(answer) ? answer.late : answer);
    }
    if (isItemChanged(sent)) {
      return responseOf({ HttpResponse }, "ItemChanged");
    }
    const stored = acceptedCalls[operation](sent);
    return stored === undefined ? new HttpResponse(null, { status: 204 }) : HttpResponse.json(stored, { status: 200 });
  });
};

/**
 * For component tests only. Puts a library mock in place and builds its MSW handlers: the one of the library and one
 * for each call that changes it. A handler reads the answer and the session of the account mock when a request arrives,
 * so it follows a later sign-in or sign-out. A signed-out session gets the refusal of the server, a 401 with the code
 * `NotSignedIn`, whatever the mock names, so a page that asks for the library of a visitor is seen. MSW and the
 * generated mocks are loaded with dynamic imports, so the production bundle carries no mock code.
 *
 * The first handler whose path fits takes a request, so the order of a list comes before an item of it.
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
  return [
    readHandler(tools),
    callHandler(tools, "saveProfile", generated.getSaveProfileMockHandler()),
    callHandler(tools, "addContact", generated.getAddContactMockHandler()),
    callHandler(tools, "orderContacts", generated.getOrderContactsMockHandler()),
    callHandler(tools, "editContact", generated.getEditContactMockHandler()),
    callHandler(tools, "deleteContact", generated.getDeleteContactMockHandler()),
    callHandler(tools, "addJob", generated.getAddJobMockHandler()),
    callHandler(tools, "orderJobs", generated.getOrderJobsMockHandler()),
    callHandler(tools, "editJob", generated.getEditJobMockHandler()),
    callHandler(tools, "deleteJob", generated.getDeleteJobMockHandler()),
    callHandler(tools, "addRole", generated.getAddRoleMockHandler()),
    callHandler(tools, "orderRoles", generated.getOrderRolesMockHandler()),
    callHandler(tools, "editRole", generated.getEditRoleMockHandler()),
    callHandler(tools, "deleteRole", generated.getDeleteRoleMockHandler()),
    callHandler(tools, "addBullet", generated.getAddBulletMockHandler()),
    callHandler(tools, "orderBullets", generated.getOrderBulletsMockHandler()),
    callHandler(tools, "editBullet", generated.getEditBulletMockHandler()),
    callHandler(tools, "deleteBullet", generated.getDeleteBulletMockHandler()),
  ];
};
