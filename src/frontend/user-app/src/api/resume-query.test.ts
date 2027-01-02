import { focusManager, onlineManager, QueryClient, QueryObserver } from "@tanstack/react-query";
import { expect, onTestFinished, test } from "vitest";
import { applyAccountMock, applyResumesMock } from "./mock-worker";
import { requestDefaults } from "./request-defaults";
import { mockResumes, releaseHeldResumeRequests, resumeReads } from "./resume-mock-scenarios";
import type { ResumesMock } from "./resume-mock-scenarios";
import { resumeQueryOptions, resumesQueryOptions } from "./resume-query";

const [stored] = mockResumes;

const options = resumeQueryOptions(stored.id);

/** Makes a query client with the defaults of the app, for a user with two resumes. */
const openClient = async (mock: ResumesMock = {}): Promise<QueryClient> => {
  await applyAccountMock({ session: "signed-in" });
  await applyResumesMock({ resumes: mockResumes, ...mock });
  return new QueryClient({ defaultOptions: requestDefaults });
};

test("both keys start with the prefix of the user's data, and the one of a resume ends with its id", () => {
  const keys = [resumesQueryOptions().queryKey, options.queryKey];

  expect(keys).toEqual([
    ["user-data", "resumes"],
    ["user-data", "resume", stored.id],
  ]);
});

test("the list has the names, and a resume its rows", async () => {
  const client = await openClient();

  const list = await client.query(resumesQueryOptions());
  const resume = await client.query(options);

  expect(list.resumes.map(({ name }) => name)).toEqual(mockResumes.map(({ name }) => name));
  expect(resume).toEqual(stored);
});

/** Waits as long as a request that should not have been sent would need to reach the mock worker. */
const timeToArrive = (): Promise<void> => new Promise((resolve) => void setTimeout(resolve, 100));

test("the focus of the window and a network that is back ask neither of them again", async () => {
  const client = await openClient();
  client.mount();
  const observers = [new QueryObserver(client, resumesQueryOptions()), new QueryObserver(client, options)];
  observers.forEach((observer) => {
    onTestFinished(observer.subscribe(() => undefined));
  });
  await expect.poll(() => observers.map((observer) => observer.getCurrentResult().isSuccess)).toEqual([true, true]);

  for (const isThere of [false, true]) {
    focusManager.setFocused(isThere);
    onlineManager.setOnline(isThere);
  }
  await timeToArrive();
  client.unmount();
  focusManager.setFocused(undefined);

  expect(resumeReads()).toEqual({ list: 1, resume: 1 });
});

test("the list stays for a minute after its page, a resume until it is dropped, and each page asks again", async () => {
  const client = await openClient();
  await client.query(resumesQueryOptions());
  await client.query(options);
  await client.query(resumesQueryOptions());
  await client.query(options);

  const queries = [resumesQueryOptions().queryKey, options.queryKey].map((queryKey) =>
    client.getQueryCache().find({ queryKey }),
  );

  expect(queries.map((query) => query?.gcTime)).toEqual([60_000, Infinity]);
  expect(resumeReads()).toEqual({ list: 2, resume: 2 });
});

test.for([
  { what: "a read that is older than the answer in the cache gives that answer", revision: 4, name: "From the answer" },
  { what: "a read with the same revision is taken", revision: 3, name: stored.name },
  { what: "a read that is newer is taken", revision: 2, name: stored.name },
])("$what", async ({ revision, name }) => {
  const client = await openClient({ calls: { getResume: "loading" } });
  const read = client.query(options);
  await expect.poll(() => resumeReads().resume).toBe(1);
  client.setQueryData(options.queryKey, { ...stored, revision, name: "From the answer" });

  releaseHeldResumeRequests();

  expect((await read).name).toBe(name);
  expect(client.getQueryData(options.queryKey)?.name).toBe(name);
});
