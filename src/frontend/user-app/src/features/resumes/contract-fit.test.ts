import { QueryClient } from "@tanstack/react-query";
import { expect, expectTypeOf, test } from "vitest";
import { applyAccountMock, applyLibraryMock, applyResumesMock, resumeChangesOf, sentResumeRequests } from "@/api";
import type { LibraryResponseDto, ResumeChange as SentChange, ResumeChangeState, ResumeResponseDto } from "@/api";
import { applyChange, changesOf } from "@/shared/resume";
import type { LibraryInput, ResumeChange, ResumeInput, ResumePress } from "@/shared/resume";
import { fullResume, resumeLibrary } from "@/shared/testing";
import type { SaveOutcome } from "./use-joined-announcements";

test("the answers of the server are what the resolver reads, and its changes are what the queue sends", () => {
  expectTypeOf<LibraryResponseDto>().toExtend<LibraryInput>();
  expectTypeOf<ResumeResponseDto>().toExtend<ResumeInput>();
  expectTypeOf<ResumeChange>().toExtend<SentChange>();
  expectTypeOf<ResumeChangeState>().toExtend<SaveOutcome>();
});

const [contactId, sectionId] = [resumeLibrary.contacts[0]?.id ?? "", resumeLibrary.customSections[0]?.id ?? ""];

test.for<[operation: string, press: ResumePress]>([
  ["showResumeItems", { kind: "tick", itemId: contactId, isShown: false }],
  ["showResumeItems", { kind: "leaveOutNew" }],
  ["orderResumeItems", { kind: "move", itemId: contactId, direction: "down" }],
  ["orderResumeSections", { kind: "moveSection", section: { section: "Skills" }, direction: "up" }],
  ["orderResumeSections", { kind: "moveSection", section: { itemId: sectionId }, direction: "up" }],
])("the server stores what %s gets for the press %o", async ([operation, press]) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: resumeLibrary });
  await applyResumesMock({ resumes: [fullResume] });
  const queryClient = new QueryClient();
  const queue = resumeChangesOf(queryClient);
  const changes = changesOf(resumeLibrary, fullResume, press);
  expect(changes.reduce(applyChange, fullResume)).not.toEqual(fullResume);

  queue.press(fullResume.id, changes);

  await expect.poll(queue.hasUnsaved).toBe(false);
  expect(queue.stateOf(fullResume.id)).toMatchObject({ phase: "rest", isDropped: false });
  expect(sentResumeRequests().map((sent) => sent.operation)).toEqual(changes.map(() => operation));
});
