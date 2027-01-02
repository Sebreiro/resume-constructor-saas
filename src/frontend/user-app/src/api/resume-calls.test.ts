import { MutationCache, QueryClient, QueryClientProvider, QueryObserver } from "@tanstack/react-query";
import { createElement } from "react";
import type { PropsWithChildren } from "react";
import { expect, onTestFinished, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { mockFilledLibrary } from "./library-mock-scenarios";
import { applyAccountMock, applyLibraryMock, applyResumesMock } from "./mock-worker";
import { requestDefaults } from "./request-defaults";
import { readPageResumes, useCreateResume, useDeleteResume, useRenameResume } from "./resume-calls";
import type { ResumeCallEnd } from "./resume-calls";
import { mockResumes, releaseHeldResumeRequests, resumeReads, sentResumeRequests } from "./resume-mock-scenarios";
import type { ResumeCallAnswer, ResumesMock } from "./resume-mock-scenarios";
import { resumeQueryOptions, resumesQueryOptions } from "./resume-query";
import { resumeChangesOf } from "./resume-sending";
import { isSessionLostError, markSessionStale, sessionQueryOptions } from "./session-query";
import { dropUserData } from "./user-data";

const [first, second] = mockResumes;

const { libraryId } = mockFilledLibrary;

const { queryKey: listKey } = resumesQueryOptions();

const newName = "Chief of everything";

const [jobId = ""] = mockFilledLibrary.jobs.map(({ id }) => id);

/** Gives the three calls, each with one request of a user, as a page would call them. */
const useCalls = () => {
  const create = useCreateResume();
  const rename = useRenameResume();
  const remove = useDeleteResume();
  return {
    createResume: () => create({ data: { libraryId, name: newName } }),
    renameResume: () => rename({ resumeId: first.id, data: { version: first.version, name: newName } }),
    deleteResume: () => remove({ resumeId: first.id, params: { version: first.version } }),
  } satisfies Record<string, () => Promise<ResumeCallEnd>>;
};

type CallName = keyof ReturnType<typeof useCalls>;

const callNames = ["createResume", "renameResume", "deleteResume"] as const satisfies readonly CallName[];

/** Shows an answer on a page that stays open until the test ends or the function it gives is called. */
const showList = async (client: QueryClient): Promise<() => void> => {
  const observer = new QueryObserver(client, resumesQueryOptions());
  const leave = observer.subscribe(() => undefined);
  onTestFinished(leave);
  await expect.poll(() => observer.getCurrentResult().isFetchedAfterMount).toBe(true);
  return leave;
};

/**
 * Opens the page of the list as the app has it, for a user with two resumes, of whom the first was opened before. An
 * error that says the session is lost makes the client ask for the session again, as the client of the app does.
 */
const openPage = async (calls: ResumesMock["calls"] = {}) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });
  await applyResumesMock({ resumes: mockResumes, calls });
  const client: QueryClient = new QueryClient({
    defaultOptions: requestDefaults,
    mutationCache: new MutationCache({
      onError: (error) => {
        if (isSessionLostError(error)) {
          void markSessionStale(client);
        }
      },
    }),
  });
  onTestFinished(new QueryObserver(client, sessionQueryOptions()).subscribe(() => undefined));
  await client.query(resumeQueryOptions(first.id));
  const leave = await showList(client);
  const wrapper = ({ children }: PropsWithChildren) => createElement(QueryClientProvider, { client }, children);
  const { result, unmount } = await renderHook(useCalls, { wrapper });
  return { client, leave, unmount, calls: result.current };
};

const namesIn = (client: QueryClient) => client.getQueryData(listKey)?.resumes.map(({ name }) => name);

/** Writes down everything the caches hold: each answer, and each call with what it sent and got. */
const heldTexts = (client: QueryClient): string =>
  JSON.stringify([
    client
      .getQueryCache()
      .getAll()
      .map(({ state }) => state.data),
    client
      .getMutationCache()
      .getAll()
      .map(({ state }) => state),
  ]);

/** Waits as long as a request that should not have been sent would need to reach the mock worker. */
const timeToArrive = (): Promise<void> => new Promise((resolve) => void setTimeout(resolve, 100));

test("a new resume is the first of the cached list and in the cache, and nothing is read after it", async () => {
  const { client, calls } = await openPage();

  const end = await calls.createResume();

  const made = { name: newName, version: 1, revision: 1, items: [], sections: [] };
  expect(end).toMatchObject({ kind: "saved", item: made });
  expect(namesIn(client)).toEqual([newName, first.name, second.name]);
  const id = client.getQueryData(listKey)?.resumes[0]?.id ?? "";
  expect(client.getQueryData(resumeQueryOptions(id).queryKey)).toMatchObject(made);
  expect(sentResumeRequests()).toEqual([{ operation: "createResume", body: { libraryId, name: newName } }]);
  await timeToArrive();
  expect(resumeReads()).toEqual({ list: 1, resume: 1 });
});

test("a read of the list that is older than a creation does not take the new resume away", async () => {
  const { client, calls } = await openPage();
  await applyResumesMock({ calls: { listResumes: "loading" } });
  void client.refetchQueries({ queryKey: listKey });
  await expect.poll(() => resumeReads().list).toBe(2);

  await calls.createResume();
  releaseHeldResumeRequests();
  await timeToArrive();

  expect(namesIn(client)).toEqual([newName, first.name, second.name]);
});

test("a creation without a list in the cache makes none", async () => {
  const { client, calls, leave } = await openPage();
  leave();
  client.removeQueries({ queryKey: listKey });

  await expect(calls.createResume()).resolves.toMatchObject({ kind: "saved" });

  expect(client.getQueryData(listKey)).toBeUndefined();
});

test("a rename puts the new name into the cache, and the list is read again", async () => {
  const { client, calls } = await openPage();

  const end = await calls.renameResume();

  const renamed = { ...first, name: newName, version: 2, revision: first.revision + 1 };
  expect(end).toEqual({ kind: "saved", item: renamed });
  expect(client.getQueryData(resumeQueryOptions(first.id).queryKey)).toEqual(renamed);
  expect(namesIn(client)).toEqual([newName, second.name]);
  expect(resumeReads()).toEqual({ list: 2, resume: 1 });
});

test("a deletion takes the resume and what waits for it away, and the list is read again", async () => {
  const { client, calls } = await openPage({ showResumeItems: "failed" });
  const queue = resumeChangesOf(client);
  queue.press(first.id, [{ kind: "shown", isShown: false, itemIds: [jobId] }]);
  queue.press(second.id, [{ kind: "shown", isShown: false, itemIds: [jobId] }]);
  await expect.poll(() => [first, second].map(({ id }) => queue.stateOf(id).phase)).toEqual(["failed", "failed"]);

  const end = await calls.deleteResume();

  expect(end).toEqual({ kind: "saved", item: undefined });
  expect([first, second].map(({ id }) => queue.stateOf(id).phase)).toEqual(["rest", "failed"]);
  expect(client.getQueryData(resumeQueryOptions(first.id).queryKey)).toBeUndefined();
  expect(namesIn(client)).toEqual([second.name]);
  expect(resumeReads().list).toBe(2);
});

test("a deletion of a resume that is gone is done", async () => {
  const { client, calls } = await openPage();
  await applyResumesMock({ resumes: [second] });

  await expect(calls.deleteResume()).resolves.toEqual({ kind: "saved", item: undefined });

  expect(namesIn(client)).toEqual([second.name]);
});

test.for(["renameResume", "deleteResume"] as const)(
  "%s tells a change whose list could not be read after it from one that failed",
  async (name) => {
    const { client, calls } = await openPage();
    await applyResumesMock({ calls: { listResumes: "NotFound" } });

    const end = await calls[name]();

    expect(end.kind).toBe("savedNotRead");
    expect(namesIn(client)).toEqual(name === "renameResume" ? [newName, second.name] : [second.name]);
  },
);

test.for(["renameResume", "deleteResume"] as const)("%s reads no list that no page shows", async (name) => {
  const { client, calls, leave } = await openPage();
  leave();

  const end = await calls[name]();

  expect(end.kind).toBe("savedNotRead");
  expect(namesIn(client)).not.toContain(first.name);
  await timeToArrive();
  expect(resumeReads().list).toBe(1);
});

test.for(
  callNames.flatMap((name) => (["ItemChanged", "failed", "offline"] as const).map((answer) => ({ name, answer }))),
)("$name that is answered with $answer changes nothing and is sent once", async ({ name, answer }) => {
  const { client, calls } = await openPage({ [name]: answer, showResumeItems: "failed" });
  const queue = resumeChangesOf(client);
  queue.press(first.id, [{ kind: "shown", isShown: false, itemIds: [jobId] }]);
  await expect.poll(() => queue.stateOf(first.id).phase).toBe("failed");

  await expect(calls[name]()).rejects.toBeInstanceOf(Error);

  expect(namesIn(client)).toEqual([first.name, second.name]);
  expect(client.getQueryData(resumeQueryOptions(first.id).queryKey)).toEqual(first);
  expect(queue.hasUnsaved()).toBe(true);
  expect(sentResumeRequests()).toHaveLength(2);
  expect(resumeReads().list).toBe(1);
});

test("a rename of a resume that is gone is refused", async () => {
  const { calls } = await openPage({ renameResume: "NotFound" });

  await expect(calls.renameResume()).rejects.toMatchObject({ status: 404, code: "NotFound" });
});

const sessionAnswers = (client: QueryClient) => client.getQueryState(sessionQueryOptions().queryKey)?.dataUpdateCount;

const lateAnswers: readonly ResumeCallAnswer[] = [
  "loading",
  { late: "NotSignedIn" },
  { late: "NotFound" },
  { late: "ItemChanged" },
  { late: "offline" },
];

const lateCases = callNames.flatMap((name) =>
  lateAnswers.map((answer) => ({ name, answer, says: answer === "loading" ? "a success" : JSON.stringify(answer) })),
);

/** Sends a call that the server holds, and drops the data of its user as a sign-out does. */
const dropDuring = async (name: CallName, answer: ResumeCallAnswer) => {
  const page = await openPage({ [name]: answer });
  await expect.poll(() => sessionAnswers(page.client)).toBe(1);
  const running = page.calls[name]();
  await expect.poll(() => sentResumeRequests().length).toBe(1);
  page.leave();
  await page.unmount();
  dropUserData(page.client);
  return { client: page.client, running };
};

/** Lets the held answer go, and gives the app time to do what it must not do with it. */
const endLate = async (running: Promise<ResumeCallEnd>): Promise<void> => {
  releaseHeldResumeRequests();
  await expect(running).resolves.toEqual({ kind: "dropped" });
  await timeToArrive();
};

test.for(lateCases)("$name that ends after its user is gone with $says stores and asks nothing", async (row) => {
  const { client, running } = await dropDuring(row.name, row.answer);
  const before = resumeReads();

  await endLate(running);

  expect(client.getMutationCache().getAll()).toEqual([]);
  expect(heldTexts(client)).not.toMatch(new RegExp([newName, first.name, second.name].join("|")));
  expect(resumeReads()).toEqual(before);
  expect(sessionAnswers(client)).toBe(1);
});

test.for(lateCases)("$name that ends with $says leaves the list of the next user as it is", async (row) => {
  const { client, running } = await dropDuring(row.name, row.answer);
  await applyAccountMock({ session: "signed-in-as-another" });
  await applyResumesMock({ resumes: [{ ...first, name: "Of the next user" }] });
  await showList(client);
  const list = client.getQueryData(listKey);
  const before = resumeReads();

  await endLate(running);

  expect(client.getQueryData(listKey)).toBe(list);
  expect(heldTexts(client)).not.toContain(newName);
  expect(resumeReads()).toEqual(before);
});

test("a change that was stored ends as dropped when its user leaves during the read after it", async () => {
  const { client, calls } = await openPage();
  await applyResumesMock({ calls: { listResumes: "loading" } });
  const running = calls.renameResume();
  await expect.poll(() => resumeReads().list).toBe(2);

  dropUserData(client);
  releaseHeldResumeRequests();

  await expect(running).resolves.toEqual({ kind: "dropped" });
  await timeToArrive();
  expect(client.getQueryData(listKey)).toBeUndefined();
});

test.for(callNames)("%s with a lost session rejects once the session is known again", async (name) => {
  const { client, calls } = await openPage({ [name]: "NotSignedIn" });
  await expect.poll(() => sessionAnswers(client)).toBe(1);

  await expect(calls[name]()).rejects.toSatisfy(isSessionLostError);

  expect(sessionAnswers(client)).toBe(2);
});

test.for(callNames)("%s ends as dropped when the session it waits for says that its user is gone", async (name) => {
  const { client, calls } = await openPage({ [name]: "NotSignedIn" });
  await expect.poll(() => sessionAnswers(client)).toBe(1);
  await applyAccountMock({ session: "signed-out" });
  onTestFinished(
    client.getQueryCache().subscribe(() => {
      if (client.getQueryData(sessionQueryOptions().queryKey)?.state === "SignedOut" && namesIn(client)) {
        dropUserData(client);
      }
    }),
  );

  await expect(calls[name]()).resolves.toEqual({ kind: "dropped" });
});

test("a read of the list that the drop meets does not give the list of the next user", async () => {
  const { client } = await openPage();
  await applyResumesMock({ calls: { listResumes: "loading" } });
  const read = readPageResumes(client);
  await expect.poll(() => resumeReads().list).toBe(2);

  dropUserData(client);
  client.setQueryData(listKey, { libraryId, resumes: [] });
  releaseHeldResumeRequests();

  await expect(read).resolves.toBeUndefined();
});
