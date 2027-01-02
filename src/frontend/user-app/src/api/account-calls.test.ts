import { MutationCache, QueryClient, QueryClientProvider } from "@tanstack/react-query";
import type { UseMutationResult } from "@tanstack/react-query";
import { createElement } from "react";
import type { ReactNode } from "react";
import { afterEach, expect, test, vi } from "vitest";
import { renderHook } from "vitest-browser-react";
import * as calls from "./account-calls";
import { ApiHttpError, ApiValidationError } from "./errors";
import { isSessionLostError, sessionQueryOptions } from "./session-query";

type Answer = () => Response | Promise<Response>;

type CallCase = readonly [name: string, method: string, path: string, run: (client: QueryClient) => Promise<void>];

const sessionRoute = "/api/account/session";

const visitor = { state: "SignedOut" } as const;

const grace = { language: "es", email: "grace@example.test", state: "SignedIn" } as const;

const serverSignedOut = { state: "SignedOut", email: null, language: null } as const;

const secret = "the secret words of grace";

const traceId = "00-account-trace-07";

const noContent: Answer = () => new Response(null, { status: 204 });

const body =
  (value: unknown, status = 200): Answer =>
  () =>
    new Response(JSON.stringify(value), {
      status,
      headers: { "Content-Type": status < 400 ? "application/json" : "application/problem+json" },
    });

const serverFault = body({ title: "The account service failed.", status: 500, traceId }, 500);

/**
 * A session answer outside the contract, for a session request that fails. The transport sends a `GET` again after a
 * 500, and it does not repeat a request whose answer it could not read, so a test sees one session request.
 */
const brokenSession = body({ state: "Expired" });

/**
 * Stands in for the backend. Every request of the page is written down as its method and its path and gets the
 * answer of its path; a path without an answer fails as a request that reached no server.
 *
 * @param routes - The answer of each path.
 * @returns The list of the requests, which grows as the page sends them.
 */
const serve = (routes: Readonly<Record<string, Answer>>): readonly string[] => {
  const sent: string[] = [];
  vi.stubGlobal("fetch", (request: Request): Promise<Response> => {
    const { pathname } = new URL(request.url);
    sent.push(`${request.method} ${pathname}`);
    const answer = routes[pathname];
    return answer === undefined ? Promise.reject(new TypeError("No server answers.")) : Promise.resolve(answer());
  });
  return sent;
};

/**
 * Makes a query client whose session answer is already in the cache, as it is once the app has opened.
 *
 * @param session - The cached session answer, or nothing for a cache that holds none yet.
 * @returns The query client.
 */
const clientWith = (session?: typeof visitor | typeof grace): QueryClient => {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  if (session !== undefined) {
    client.setQueryData(sessionQueryOptions().queryKey, session);
  }
  return client;
};

const sessionOf = (client: QueryClient): unknown => client.getQueryData(sessionQueryOptions().queryKey);

/**
 * Renders one call hook inside a provider of the query client.
 *
 * @param useCall - The hook of the call.
 * @param client - The query client the hook reads.
 * @returns The rendered hook.
 */
const rendered = <TData, TVariables>(useCall: () => UseMutationResult<TData, Error, TVariables>, client: QueryClient) =>
  renderHook(useCall, {
    wrapper: ({ children }: { readonly children: ReactNode }) =>
      createElement(QueryClientProvider, { client }, children),
  });

/**
 * Renders one call hook and makes the call once.
 *
 * @param useCall - The hook of the call.
 * @param client - The query client the hook reads.
 * @param variables - What the call sends.
 * @returns A promise that settles as the call does, with the answer of the call.
 */
const call = async <TData, TVariables>(
  useCall: () => UseMutationResult<TData, Error, TVariables>,
  client: QueryClient,
  variables: TVariables,
): Promise<TData> => {
  const { result } = await rendered(useCall, client);
  return result.current.mutateAsync(variables);
};

const failureOf = (running: Promise<void>): Promise<unknown> =>
  running.then(
    () => undefined,
    (reason: unknown) => reason,
  );

const signUpData = {
  language: "es",
  privacyVersion: "2027-01-draft-3",
  termsVersion: "2026-12-draft",
  acceptsDocuments: true,
  password: secret,
  email: grace.email,
};

const link = { accountId: "0f8fad5b-d9cb-469f-a165-70867728950e", token: "a-link-token" };

const signIn: CallCase = [
  "sign-in",
  "POST",
  "/api/account/sign-in",
  (client) => call(calls.useSignIn, client, { data: { email: grace.email, password: secret } }),
];

const signOut: CallCase = [
  "sign-out",
  "POST",
  "/api/account/sign-out",
  (client) => call(calls.useSignOut, client, undefined),
];

const reset: CallCase = [
  "reset",
  "POST",
  "/api/account/reset-password",
  (client) => call(calls.useResetPassword, client, { data: { ...link, newPassword: secret } }),
];

const startRoute = "/api/account/google/start";

const providerAddress = "https://provider.example.test/authorize?state=a-state-value";

const start: CallCase = [
  "Google start",
  "POST",
  startRoute,
  async (client) => {
    await call(calls.useGoogleStart, client, { data: { purpose: "SignIn" } });
  },
];

const googleSignUpRoute = "/api/account/google/sign-up";

/**
 * What the consent page sends: the acceptance, the two version names and the language, and nothing of the Google
 * account, which the server reads from its own cookie.
 */
const acceptance = {
  acceptsDocuments: true,
  termsVersion: "2026-12-draft",
  privacyVersion: "2027-01-draft-3",
  language: "es",
} as const;

const googleSignUp: CallCase = [
  "Google sign-up",
  "POST",
  googleSignUpRoute,
  (client) => call(calls.useGoogleSignUp, client, { data: acceptance }),
];

/**
 * The two calls that sign a visitor in, so each asks the session again before it reports success.
 */
const signingIn: readonly CallCase[] = [signIn, googleSignUp];

const setPasswordRoute = "/api/account/set-password";

const removePasswordRoute = "/api/account/remove-password";

const setPassword: CallCase = [
  "set-password",
  "POST",
  setPasswordRoute,
  (client) => call(calls.useSetPassword, client, { data: { newPassword: secret } }),
];

const removePassword: CallCase = [
  "remove-password",
  "POST",
  removePasswordRoute,
  (client) => call(calls.useRemovePassword, client, undefined),
];

const unlinkRoute = "/api/account/google/unlink";

const unlink: CallCase = [
  "Google unlink",
  "POST",
  unlinkRoute,
  (client) => call(calls.useGoogleUnlink, client, undefined),
];

/**
 * The three calls that change a way in. None asks for the ways in or for the session: the section of the account
 * page asks for the ways in itself.
 */
const wayInCalls: readonly CallCase[] = [setPassword, removePassword, unlink];

const quietCalls: readonly CallCase[] = [
  ...wayInCalls,
  ["sign-up", "POST", "/api/account/sign-up", (client) => call(calls.useSignUp, client, { data: signUpData })],
  ["verify", "POST", "/api/account/verify-email", (client) => call(calls.useVerifyEmail, client, { data: link })],
  [
    "resend",
    "POST",
    "/api/account/resend-verification",
    (client) => call(calls.useResendVerification, client, { data: { email: grace.email } }),
  ],
  [
    "forgot",
    "POST",
    "/api/account/forgot-password",
    (client) => call(calls.useForgotPassword, client, { data: { email: grace.email } }),
  ],
  [
    "language",
    "PUT",
    "/api/account/language",
    (client) => call(calls.useSetLanguage, client, { data: { language: "es" } }),
  ],
];

afterEach(() => {
  vi.unstubAllGlobals();
});

test.each(quietCalls)("%s sends its one request and does not touch the session", async (_name, method, path, run) => {
  const sent = serve({ [path]: noContent });
  const client = clientWith(grace);

  await run(client);

  expect(sent).toEqual([`${method} ${path}`]);
  expect(sessionOf(client)).toEqual(grace);
});

test.each([...quietCalls, signIn, signOut, reset, start, googleSignUp])(
  "%s that fails is not retried, rejects with the error of the api module and leaves the session as it was",
  async (_name, method, path, run) => {
    const sent = serve({ [path]: serverFault });
    const client = clientWith(grace);

    const failure = await failureOf(run(client));

    expect(failure).toBeInstanceOf(ApiHttpError);
    expect(failure).toMatchObject({ status: 500, traceId });
    expect(sent).toEqual([`${method} ${path}`]);
    expect(sessionOf(client)).toEqual(grace);
  },
);

test("a call rejects with the api module's error, with its code and field errors", async () => {
  const errors = [
    { field: "password", code: "TooShort", limit: 12 },
    { field: "email", code: "InvalidEmail" },
  ];
  serve({ "/api/account/sign-up": body({ status: 400, code: "ValidationFailed", errors, traceId }, 400) });

  const failure = await failureOf(call(calls.useSignUp, clientWith(), { data: signUpData }));

  expect(failure).toBeInstanceOf(ApiHttpError);
  expect(failure).toMatchObject({ status: 400, code: "ValidationFailed", fieldErrors: errors });
});

test("the Google start sends its one request, resolves with the address and does not touch the session", async () => {
  const sent = serve({ [startRoute]: body({ address: providerAddress }) });
  const client = clientWith(grace);

  const answer = await call(calls.useGoogleStart, client, { data: { purpose: "SignIn" } });

  expect(answer).toStrictEqual({ address: providerAddress });
  expect(sent).toEqual([`POST ${startRoute}`]);
  expect(sessionOf(client)).toEqual(grace);
});

test.each([
  ["the purpose and the return path", { purpose: "SignIn", returnTo: "/account" }],
  ["the purpose alone when no return path is given", { purpose: "SignIn" }],
] as const)("the Google start sends %s, with the request header of the transport", async (_name, data) => {
  const sent: Request[] = [];
  vi.stubGlobal("fetch", (request: Request): Promise<Response> => {
    sent.push(request.clone());
    return Promise.resolve(body({ address: providerAddress })());
  });

  await call(calls.useGoogleStart, clientWith(), { data });

  expect(sent).toHaveLength(1);
  expect(sent[0]?.headers.get("X-RC-Request")).toBe("1");
  await expect(sent[0]?.json()).resolves.toStrictEqual(data);
});

test("a Google start whose answer holds no address rejects with the validation error", async () => {
  serve({ [startRoute]: body({ location: providerAddress }) });

  const failure = await failureOf(start[3](clientWith()));

  expect(failure).toBeInstanceOf(ApiValidationError);
});

test.each(signingIn)("%s asks the session again before it reports success", async (_name, method, path, run) => {
  const sent = serve({ [path]: noContent, [sessionRoute]: body(grace) });
  const client = clientWith(visitor);

  await run(client);

  expect(sessionOf(client)).toEqual(grace);
  expect(sent).toEqual([`${method} ${path}`, `GET ${sessionRoute}`]);
});

test.each(signingIn)("%s asks the session when the cache holds no answer yet", async (_name, _method, path, run) => {
  serve({ [path]: noContent, [sessionRoute]: body(grace) });
  const client = clientWith();

  await run(client);

  expect(sessionOf(client)).toEqual(grace);
});

test("a refused sign-in leaves the session as it was and asks nothing", async () => {
  const sent = serve({ [signIn[2]]: body({ status: 401, code: "InvalidCredentials" }, 401) });
  const client = clientWith(visitor);

  const failure = await failureOf(signIn[3](client));

  expect(failure).toMatchObject({ status: 401, code: "InvalidCredentials" });
  expect(sent).toEqual(["POST /api/account/sign-in"]);
  expect(sessionOf(client)).toEqual(visitor);
});

test.each(signingIn)(
  "a %s whose session request fails rejects with that failure and leaves the session stale",
  async (_name, method, path, run) => {
    const sent = serve({ [path]: noContent, [sessionRoute]: brokenSession });
    const client = clientWith(visitor);

    const failure = await failureOf(run(client));
    const state = client.getQueryState(sessionQueryOptions().queryKey);

    expect(failure).toBeInstanceOf(ApiValidationError);
    expect(failure).toBe(state?.error);
    expect(sent).toEqual([`${method} ${path}`, `GET ${sessionRoute}`]);
    expect(state).toMatchObject({ status: "error", data: visitor, isInvalidated: true });
  },
);

test.each(signingIn)(
  "a %s whose session request the server fails rejects with the server's trace id",
  async (_name, method, path, run) => {
    const sent = serve({ [path]: noContent, [sessionRoute]: serverFault });
    const client = clientWith(visitor);

    const failure: unknown = await run(client).catch((reason: unknown) => reason);

    expect(failure).toBeInstanceOf(ApiHttpError);
    expect(failure).toHaveProperty("status", 500);
    expect(failure).toHaveProperty("traceId", traceId);
    expect(sent.filter((request) => request.startsWith("POST"))).toEqual([`${method} ${path}`]);
    expect(sessionOf(client)).toEqual(visitor);
  },
);

test("the Google sign-up sends what it was given and nothing else, with the request header", async () => {
  const sent: Request[] = [];
  vi.stubGlobal("fetch", (request: Request): Promise<Response> => {
    sent.push(request.clone());
    return Promise.resolve(request.method === "POST" ? noContent() : body(grace)());
  });

  await googleSignUp[3](clientWith(visitor));
  const [signUpRequest] = sent;

  expect(sent.map(({ method }) => method)).toEqual(["POST", "GET"]);
  expect(signUpRequest?.headers.get("X-RC-Request")).toBe("1");
  await expect(signUpRequest?.json()).resolves.toStrictEqual(acceptance);
});

test.each(["DocumentsChanged", "GoogleSignUpExpired"] as const)(
  "a Google sign-up refused with %s keeps the code, asks nothing and leaves the session as it was",
  async (code) => {
    const sent = serve({ [googleSignUpRoute]: body({ status: 409, code, traceId }, 409) });
    const client = clientWith(visitor);

    const failure = await failureOf(googleSignUp[3](client));

    expect(failure).toMatchObject({ status: 409, code });
    expect(sent).toEqual([`POST ${googleSignUpRoute}`]);
    expect(sessionOf(client)).toEqual(visitor);
  },
);

test("a second Google sign-up while the first runs is not sent and ends as the first does", async () => {
  let accept: (answer: Response) => void = () => undefined;
  const held = new Promise<Response>((resolve) => {
    accept = resolve;
  });
  const sent = serve({ [googleSignUpRoute]: () => held, [sessionRoute]: body(grace) });
  const client = clientWith(visitor);
  const { result } = await rendered(calls.useGoogleSignUp, client);

  const first = result.current.mutateAsync({ data: acceptance });
  const second = result.current.mutateAsync({ data: acceptance });
  await vi.waitFor(() => {
    expect(sent).toHaveLength(1);
  });
  accept(new Response(null, { status: 204 }));
  await Promise.all([first, second]);

  expect(sent).toEqual([`POST ${googleSignUpRoute}`, `GET ${sessionRoute}`]);
  expect(sessionOf(client)).toEqual(grace);
});

/**
 * Makes the Google sign-up call twice from one mounted hook, as two presses on one page do. The first call is
 * expected to fail and the second to go well.
 *
 * @param client - The query client the hook reads.
 * @returns What the first call rejected with.
 */
const signUpTwice = async (client: QueryClient): Promise<unknown> => {
  const { result } = await rendered(calls.useGoogleSignUp, client);
  const failure = await failureOf(result.current.mutateAsync({ data: acceptance }));
  await result.current.mutateAsync({ data: acceptance });
  return failure;
};

test("an accepted Google sign-up is never sent again: the next call only asks the session again", async () => {
  const sessionAnswers = [brokenSession, body(grace)];
  const sent = serve({
    [googleSignUpRoute]: noContent,
    [sessionRoute]: () => (sessionAnswers.shift() ?? brokenSession)(),
  });
  const client = clientWith(visitor);

  const failure = await signUpTwice(client);

  expect(failure).toBeInstanceOf(ApiValidationError);
  expect(sent).toEqual([`POST ${googleSignUpRoute}`, `GET ${sessionRoute}`, `GET ${sessionRoute}`]);
  expect(sessionOf(client)).toEqual(grace);
});

test("a refused Google sign-up is sent again by the next call", async () => {
  const answers = [body({ status: 409, code: "DocumentsChanged" }, 409), noContent];
  const sent = serve({
    [googleSignUpRoute]: () => (answers.shift() ?? noContent)(),
    [sessionRoute]: body(grace),
  });

  const failure = await signUpTwice(clientWith(visitor));

  expect(failure).toMatchObject({ status: 409, code: "DocumentsChanged" });
  expect(sent).toEqual([`POST ${googleSignUpRoute}`, `POST ${googleSignUpRoute}`, `GET ${sessionRoute}`]);
});

test("set-password sends the new password and nothing else, and the two removals send no body", async () => {
  const sent: Request[] = [];
  vi.stubGlobal("fetch", (request: Request): Promise<Response> => {
    sent.push(request.clone());
    return Promise.resolve(noContent());
  });

  await setPassword[3](clientWith(grace));
  await removePassword[3](clientWith(grace));
  await unlink[3](clientWith(grace));
  const [adding, ...removing] = sent;

  expect(sent.map(({ method, url }) => `${method} ${new URL(url).pathname}`)).toEqual([
    `POST ${setPasswordRoute}`,
    `POST ${removePasswordRoute}`,
    `POST ${unlinkRoute}`,
  ]);
  expect(sent.map(({ headers }) => headers.get("X-RC-Request"))).toEqual(["1", "1", "1"]);
  await expect(adding?.json()).resolves.toStrictEqual({ newPassword: secret });
  await expect(Promise.all(removing.map((request) => request.text()))).resolves.toEqual(["", ""]);
});

/**
 * Makes one call twice from one mounted hook before the server answers, as two fast presses on one button do, and
 * then lets the server accept every request it got.
 *
 * @param useCall - The hook of the call.
 * @param variables - What the call sends.
 * @param route - The path of the call.
 * @returns The requests the page sent.
 */
const pressTwice = async <TVariables>(
  useCall: () => UseMutationResult<void, Error, TVariables>,
  variables: TVariables,
  route: string,
): Promise<readonly string[]> => {
  const waiting: ((answer: Response) => void)[] = [];
  const sent = serve({
    [route]: () =>
      new Promise<Response>((resolve) => {
        waiting.push(resolve);
      }),
  });
  const { result } = await rendered(useCall, clientWith(grace));

  const presses = [result.current.mutateAsync(variables), result.current.mutateAsync(variables)];
  await vi.waitFor(() => {
    expect(waiting).toHaveLength(1);
  });
  await new Promise((resolve) => {
    setTimeout(resolve, 50);
  });
  waiting.forEach((answer) => {
    answer(new Response(null, { status: 204 }));
  });
  await Promise.all(presses);
  return sent;
};

test("a second set-password while the first runs is not sent and ends as the first does", async () => {
  const sent = await pressTwice(calls.useSetPassword, { data: { newPassword: secret } }, setPasswordRoute);

  expect(sent).toEqual([`POST ${setPasswordRoute}`]);
});

test("a second remove-password while the first runs is not sent and ends as the first does", async () => {
  const sent = await pressTwice(calls.useRemovePassword, undefined, removePasswordRoute);

  expect(sent).toEqual([`POST ${removePasswordRoute}`]);
});

test("a second Google unlink while the first runs is not sent and ends as the first does", async () => {
  const sent = await pressTwice(calls.useGoogleUnlink, undefined, unlinkRoute);

  expect(sent).toEqual([`POST ${unlinkRoute}`]);
});

test.each([
  [...setPassword, "PasswordAlreadySet"],
  [...removePassword, "LastSignInMethod"],
  [...unlink, "LastSignInMethod"],
] as const)("a %s the server refuses rejects with the code of the refusal", async (_name, method, path, run, code) => {
  const sent = serve({ [path]: body({ status: 409, code, traceId }, 409) });

  const failure = await failureOf(run(clientWith(grace)));

  expect(failure).toBeInstanceOf(ApiHttpError);
  expect(failure).toMatchObject({ status: 409, code, traceId });
  expect(sent).toEqual([`${method} ${path}`]);
});

test.each(wayInCalls)(
  "a %s refused with a 401 and no known code reaches the mutation cache as a lost session",
  async (_name, _method, path, run) => {
    serve({ [path]: body({ status: 401, title: "Unauthorized" }, 401) });
    const seen: unknown[] = [];
    const client = new QueryClient({
      mutationCache: new MutationCache({
        onError: (error) => {
          seen.push(error);
        },
      }),
    });

    const failure = await failureOf(run(client));

    expect(isSessionLostError(failure)).toBe(true);
    expect(seen).toEqual([failure]);
  },
);

test("a settled set-password keeps the password in no cache once no screen reads it", async () => {
  serve({ [setPasswordRoute]: noContent });
  const client = clientWith(grace);
  const { result, unmount } = await rendered(calls.useSetPassword, client);

  await result.current.mutateAsync({ data: { newPassword: secret } });
  await unmount();

  await vi.waitFor(() => {
    expect(client.getMutationCache().findAll()).toHaveLength(0);
  });
});

test("sign-out sets the session to signed out and sends no session request", async () => {
  const sent = serve({ [signOut[2]]: noContent });
  const client = clientWith(grace);

  await signOut[3](client);

  expect(sessionOf(client)).toEqual(visitor);
  expect(sent).toEqual(["POST /api/account/sign-out"]);
});

test.each([
  ["a set-password", "the sign-out", setPassword, signOut, 204],
  ["a remove-password", "the sign-out", removePassword, signOut, 204],
  ["a Google unlink", "the sign-out", unlink, signOut, 204],
  ["a Google unlink the server refuses", "the sign-out", unlink, signOut, 409],
  ["a sign-out", "a remove-password", signOut, removePassword, 204],
] as const)(
  "while %s runs, %s waits for its answer, which may write the session cookie",
  async (_running, _waiting, [, , firstPath, runFirst], [, , secondPath, runSecond], status) => {
    let answerFirst: (answer: Response) => void = () => undefined;
    const sent = serve({
      [firstPath]: () =>
        new Promise<Response>((resolve) => {
          answerFirst = resolve;
        }),
      [secondPath]: noContent,
    });
    const client = clientWith(grace);

    const first = failureOf(runFirst(client));
    await vi.waitFor(() => {
      expect(sent).toHaveLength(1);
    });
    const second = runSecond(client);
    await new Promise((resolve) => {
      setTimeout(resolve, 50);
    });
    expect(sent).toEqual([`POST ${firstPath}`]);

    answerFirst(new Response(null, { status }));
    await Promise.all([first, second]);

    expect(sent).toEqual([`POST ${firstPath}`, `POST ${secondPath}`]);
  },
);

test("sign-out ends a session request that still runs, so a late answer does not bring the session back", async () => {
  let giveLate: (answer: Response) => void = () => undefined;
  const late = new Promise<Response>((resolve) => {
    giveLate = resolve;
  });
  serve({ [signOut[2]]: noContent, [sessionRoute]: () => late });
  const client = clientWith();
  const firstRead = failureOf(client.query(sessionQueryOptions()).then(() => undefined));

  await signOut[3](client);
  giveLate(new Response(JSON.stringify(grace), { status: 200 }));
  await firstRead;
  await new Promise((resolve) => {
    setTimeout(resolve, 50);
  });

  expect(sessionOf(client)).toEqual(visitor);
});

test.each([
  ["asks the session again, which the server left signed out", body(serverSignedOut), serverSignedOut],
  ["sets the session to signed out when the session request fails", brokenSession, visitor],
])("reset %s", async (_name, sessionAnswer, session) => {
  const sent = serve({ [reset[2]]: noContent, [sessionRoute]: sessionAnswer });
  const client = clientWith(grace);

  await reset[3](client);

  expect(sessionOf(client)).toStrictEqual(session);
  expect(sent).toEqual(["POST /api/account/reset-password", `GET ${sessionRoute}`]);
});

test("a settled call leaves nothing of its request in a cache once no screen reads it", async () => {
  serve({ [signIn[2]]: noContent, [sessionRoute]: body(grace) });
  const client = clientWith(visitor);
  const { result, unmount } = await rendered(calls.useSignIn, client);

  await result.current.mutateAsync({ data: { email: grace.email, password: secret } });
  await unmount();

  await vi.waitFor(() => {
    expect(client.getMutationCache().getAll()).toEqual([]);
  });
  expect(
    client
      .getQueryCache()
      .getAll()
      .map((query) => query.queryKey),
  ).toEqual([[sessionRoute]]);
  expect(JSON.stringify(sessionOf(client))).not.toContain(secret);
});
