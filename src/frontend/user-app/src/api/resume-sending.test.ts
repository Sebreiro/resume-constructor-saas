import { QueryClient, QueryClientProvider, QueryObserver } from "@tanstack/react-query";
import { expect, onTestFinished, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { createElement } from "react";
import type { PropsWithChildren } from "react";
import { mockFilledLibrary } from "./library-mock-scenarios";
import { applyAccountMock, applyLibraryMock, applyResumesMock } from "./mock-worker";
import { requestDefaults } from "./request-defaults";
import type { ResumeChange } from "./resume-change-steps";
import { mockResumes, releaseHeldResumeRequests, resumeReads, sentResumeRequests } from "./resume-mock-scenarios";
import type { ResumesMock } from "./resume-mock-scenarios";
import { resumeQueryOptions, resumesQueryOptions } from "./resume-query";
import { answerTaker, resumeChangesOf, useResumeChangeState } from "./resume-sending";
import { sessionQueryOptions } from "./session-query";
import { dropUserData, userDataKey } from "./user-data";

const [, stored] = mockResumes;

const { queryKey } = resumeQueryOptions(stored.id);

const contactIds = mockFilledLibrary.contacts.map(({ id }) => id);

const [jobId = ""] = mockFilledLibrary.jobs.map(({ id }) => id);

const tickJob: ResumeChange = { kind: "shown", isShown: true, itemIds: [jobId] };

const orderContacts: ResumeChange = { kind: "itemOrder", itemIds: contactIds.toReversed() };

const orderSections: ResumeChange = {
  kind: "sectionOrder",
  sections: [
    ...mockFilledLibrary.customSections.map(({ id }) => ({ itemId: id })),
    { section: "Skills" },
    { section: "Summaries" },
    { section: "WorkExperience" },
    { section: "Education" },
    { section: "Languages" },
    { section: "Projects" },
    { section: "Certifications" },
  ],
};

/** Opens the app of a signed-in user without a page: the query client, and the queue that belongs to it. */
const setUp = async (calls: ResumesMock["calls"] = {}) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: mockFilledLibrary });
  await applyResumesMock({ resumes: mockResumes, calls });
  const client = new QueryClient({ defaultOptions: requestDefaults });
  const queue = resumeChangesOf(client);
  return {
    client,
    queue,
    phase: () => queue.stateOf(stored.id).phase,
    answer: () => client.getQueryData(queryKey),
  };
};

const sentKinds = () => sentResumeRequests().map(({ operation }) => operation);

test("a tick goes to the server, and its answer is in the cache", async () => {
  const { queue, phase, answer } = await setUp();

  queue.press(stored.id, [tickJob]);
  const whilePressed = [phase(), answer()];

  await expect.poll(phase).toBe("rest");
  expect(whilePressed).toEqual(["sending", undefined]);
  expect(answer()).toEqual({ ...stored, revision: 2, items: [{ itemId: jobId, isShown: true }] });
  expect(resumeReads()).toEqual({ list: 0, resume: 0 });
});

test("three waiting changes go one after another, each to its own route with its body", async () => {
  const { queue, answer } = await setUp();

  queue.press(stored.id, [tickJob, orderContacts, orderSections]);

  await expect.poll(queue.hasUnsaved).toBe(false);
  expect(sentResumeRequests()).toEqual([
    { operation: "showResumeItems", id: stored.id, body: { isShown: true, itemIds: [jobId] } },
    { operation: "orderResumeItems", id: stored.id, body: { itemIds: contactIds.toReversed() } },
    {
      operation: "orderResumeSections",
      id: stored.id,
      body: { sections: orderSections.sections },
    },
  ]);
  expect(answer()?.revision).toBe(4);
});

test("nothing is in the cache before the answer, which stays there for good", async () => {
  const { client, queue, phase, answer } = await setUp({ showResumeItems: "loading" });
  client.setQueryData(queryKey, stored);

  queue.press(stored.id, [tickJob]);
  await expect.poll(sentKinds).toEqual(["showResumeItems"]);
  const beforeAnswer = answer();
  client.removeQueries({ queryKey });
  releaseHeldResumeRequests();

  await expect.poll(phase).toBe("rest");
  expect(beforeAnswer).toEqual(stored);
  expect(answer()?.revision).toBe(2);
  expect(client.getQueryCache().find({ queryKey })?.gcTime).toBe(Infinity);
});

test.for([
  { what: "an older answer than the one in the cache is not stored", held: 3, name: "Held" },
  { what: "an answer with the same revision is stored", held: 2, name: stored.name },
])("$what, and the change is done", async ({ held, name }) => {
  const { client, queue, phase, answer } = await setUp();
  client.setQueryData(queryKey, { ...stored, revision: held, name: "Held" });

  queue.press(stored.id, [tickJob]);

  await expect.poll(phase).toBe("rest");
  expect(answer()?.name).toBe(name);
});

test.for([
  { answer: "NotFound", phase: "refused" },
  { answer: "OrderChanged", phase: "refused" },
  { answer: "RateLimited", phase: "failed" },
  { answer: "ValidationFailed", phase: "failed" },
  { answer: "failed", phase: "failed" },
  { answer: "offline", phase: "failed" },
  { answer: "invalid-response", phase: "failed" },
] as const)("a change that is answered with $answer is $phase", async ({ answer, phase }) => {
  const { queue, phase: phaseNow } = await setUp({ showResumeItems: answer });

  queue.press(stored.id, [tickJob, orderContacts]);

  await expect.poll(phaseNow).toBe(phase);
  expect(sentKinds()).toEqual(["showResumeItems"]);
  expect(queue.hasUnsaved()).toBe(phase === "failed");
});

test("a change that is answered with a lost session makes the app ask for the session again", async () => {
  const { client, queue } = await setUp();
  const session = new QueryObserver(client, sessionQueryOptions());
  onTestFinished(session.subscribe(() => undefined));
  await expect.poll(() => session.getCurrentResult().data?.state).toBe("SignedIn");
  await applyAccountMock({ session: "signed-out" });

  queue.press(stored.id, [tickJob]);

  await expect.poll(() => session.getCurrentResult().data?.state).toBe("SignedOut");
});

test("any other failure asks nothing about the session", async () => {
  const { client, queue, phase } = await setUp({ showResumeItems: "failed" });
  client.setQueryData(sessionQueryOptions().queryKey, { state: "SignedIn", email: "ada@example.test", language: "en" });

  queue.press(stored.id, [tickJob]);

  await expect.poll(phase).toBe("failed");
  expect(client.getQueryState(sessionQueryOptions().queryKey)?.isInvalidated).toBe(false);
});

const keptOfUser = (client: QueryClient) => client.getQueryCache().findAll({ queryKey: userDataKey });

/** Waits as long as a request that should not have been sent would need to reach the mock worker. */
const timeToArrive = (): Promise<void> => new Promise((resolve) => void setTimeout(resolve, 100));

test("after a drop no change that waited is sent, and the first one of the next user goes alone", async () => {
  const { client, queue, answer } = await setUp({ showResumeItems: "loading" });
  client.setQueryData(queryKey, stored);
  queue.press(stored.id, [tickJob, orderContacts, orderSections]);
  await expect.poll(sentKinds).toEqual(["showResumeItems"]);

  dropUserData(client);
  const afterDrop = [queue.hasUnsaved(), queue.stateOf(stored.id).isDropped, keptOfUser(client).length];
  releaseHeldResumeRequests();
  await timeToArrive();

  expect(afterDrop).toEqual([false, true, 0]);
  expect(sentKinds()).toEqual(["showResumeItems"]);
  expect(keptOfUser(client)).toEqual([]);

  const ofNextUser = { ...stored, name: "Of the next user" };
  await applyAccountMock({ session: "signed-in-as-another" });
  await applyResumesMock({ resumes: [ofNextUser], calls: { showResumeItems: "ok" } });
  queue.press(stored.id, [tickJob]);

  await expect.poll(queue.hasUnsaved).toBe(false);
  await timeToArrive();
  expect(sentKinds()).toEqual(["showResumeItems", "showResumeItems"]);
  expect(answer()).toMatchObject({ name: "Of the next user", revision: 2 });
});

test("a drop takes what failed and what was refused away too", async () => {
  const { client, queue } = await setUp({ showResumeItems: "failed", orderResumeItems: "OrderChanged" });
  const [other] = mockResumes;
  queue.press(stored.id, [tickJob]);
  queue.press(other.id, [orderContacts]);
  const phases = () => [stored.id, other.id].map((id) => queue.stateOf(id).phase);
  await expect.poll(phases).toEqual(["failed", "refused"]);

  dropUserData(client);

  expect(phases()).toEqual(["rest", "rest"]);
  expect(queue.hasUnsaved()).toBe(false);
});

test.for(["loading", "NotSignedIn", "NotFound", "OrderChanged", "offline"] as const)(
  "a tick that ends after the drop with %s stores nothing, reads nothing and asks nothing about the session",
  async (end) => {
    const { client, queue } = await setUp({ showResumeItems: end === "loading" ? end : { late: end } });
    const session = new QueryObserver(client, sessionQueryOptions());
    onTestFinished(session.subscribe(() => undefined));
    await expect.poll(() => session.getCurrentResult().isSuccess).toBe(true);
    queue.press(stored.id, [tickJob, orderContacts]);
    await expect.poll(sentKinds).toEqual(["showResumeItems"]);

    dropUserData(client);
    releaseHeldResumeRequests();
    await timeToArrive();

    expect(keptOfUser(client)).toEqual([]);
    expect(queue.stateOf(stored.id).phase).toBe("rest");
    expect(sentKinds()).toEqual(["showResumeItems"]);
    expect(resumeReads()).toEqual({ list: 0, resume: 0 });
    expect(client.getQueryState(sessionQueryOptions().queryKey)?.dataUpdateCount).toBe(1);
  },
);

test.for(["ok", "NotFound"] as const)("reads that the drop meets store nothing when they end with %s", async (end) => {
  const held = end === "ok" ? "loading" : { late: end };
  const { client } = await setUp({ listResumes: held, getResume: held });
  const reads = [client.query(resumesQueryOptions()), client.query(resumeQueryOptions(stored.id))].map((read) =>
    read.then(
      () => "answered",
      () => "ended",
    ),
  );
  await expect.poll(resumeReads).toEqual({ list: 1, resume: 1 });

  dropUserData(client);
  releaseHeldResumeRequests();
  await timeToArrive();

  await expect(Promise.all(reads)).resolves.toEqual(["ended", "ended"]);
  expect(keptOfUser(client)).toEqual([]);
  expect(resumeReads()).toEqual({ list: 1, resume: 1 });
});

test("an answer is taken until the data of its user is dropped, and an older one gives the newer", async () => {
  const { client, answer } = await setUp();
  const take = answerTaker(client);

  const taken = [take({ ...stored, revision: 5 })?.revision, take(stored)?.revision, answer()?.revision];
  dropUserData(client);
  const afterDrop = [take({ ...stored, revision: 9 }), answer()];
  const ofNextUser = answerTaker(client)(stored);

  expect(taken).toEqual([5, 5, 5]);
  expect(afterDrop).toEqual([undefined, undefined]);
  expect(ofNextUser).toEqual(stored);
});

test("a part of the page follows the changes of its resume", async () => {
  const { client, queue } = await setUp({ showResumeItems: "loading" });
  const wrapper = ({ children }: PropsWithChildren) => createElement(QueryClientProvider, { client }, children);
  const { result } = await renderHook(() => useResumeChangeState(stored.id), { wrapper });
  const phases = [result.current.phase];

  queue.press(stored.id, [tickJob]);
  await expect.poll(() => result.current.waiting).toEqual([tickJob]);
  phases.push(result.current.phase);
  await expect.poll(sentKinds).toEqual(["showResumeItems"]);
  releaseHeldResumeRequests();

  await expect.poll(() => result.current.phase).toBe("rest");
  expect(phases).toEqual(["rest", "sending"]);
});

test("one client has one queue, and another client another", async () => {
  const { client, queue } = await setUp();

  expect(resumeChangesOf(client)).toBe(queue);
  expect(resumeChangesOf(new QueryClient())).not.toBe(queue);
});
