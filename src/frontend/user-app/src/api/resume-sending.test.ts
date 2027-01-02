import { QueryClient, QueryClientProvider, QueryObserver } from "@tanstack/react-query";
import { createElement } from "react";
import type { PropsWithChildren } from "react";
import { expect, onTestFinished, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { mockFilledLibrary } from "./library-mock-scenarios";
import { applyAccountMock, applyLibraryMock, applyResumesMock } from "./mock-worker";
import { requestDefaults } from "./request-defaults";
import type { ResumeChange } from "./resume-change-steps";
import { mockResumes, releaseHeldResumeRequests, resumeReads, sentResumeRequests } from "./resume-mock-scenarios";
import type { ResumesMock } from "./resume-mock-scenarios";
import { resumeQueryOptions } from "./resume-query";
import { resumeChangesOf, useResumeChangeState } from "./resume-sending";
import { sessionQueryOptions } from "./session-query";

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
