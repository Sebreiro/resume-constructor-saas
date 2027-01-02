import { beforeEach, expect, test, vi } from "vitest";
import { renderHook } from "vitest-browser-react";
import { useJoinedAnnouncements } from "./use-joined-announcements";

const announce = vi.fn<(text: string) => void>();

beforeEach(() => {
  announce.mockClear();
  vi.useFakeTimers();
  return () => {
    vi.useRealTimers();
  };
});

const open = async () => {
  const { result, unmount } = await renderHook(() => useJoinedAnnouncements(announce));
  return { ...result.current, unmount };
};

const text = (about: string, said: string) => ({ about, text: said });

/**
 * Gives what was put into the region and was not empty.
 */
const said = (): readonly string[] => announce.mock.calls.flat().filter((words) => words !== "");

test("a text is said half a second after the press, and the press empties the region at once", async () => {
  const { add } = await open();

  add([text("job", "One.")]);

  expect(announce.mock.calls).toEqual([[""]]);
  vi.advanceTimersByTime(499);
  expect(said()).toEqual([]);
  vi.advanceTimersByTime(1);
  expect(announce.mock.calls).toEqual([[""], ["One."]]);
  vi.advanceTimersByTime(5000);
  expect(said()).toEqual(["One."]);
});

test("a press before that starts the time again, and its text is joined with the one that waits", async () => {
  const { add } = await open();
  add([text("job", "One.")]);
  vi.advanceTimersByTime(400);

  add([text("skill", "Two.")]);

  vi.advanceTimersByTime(499);
  expect(said()).toEqual([]);
  vi.advanceTimersByTime(1);
  expect(said()).toEqual(["One. Two."]);
});

test("what was said once is not said again with the next text", async () => {
  const { add } = await open();
  add([text("job", "One.")]);
  vi.advanceTimersByTime(500);

  add([text("skill", "Two.")]);
  vi.advanceTimersByTime(500);

  expect(said()).toEqual(["One.", "Two."]);
});

test("of four texts the last three are said", async () => {
  const { add } = await open();

  add([text("a", "One.")]);
  add([text("b", "Two."), text("b", "Three.")]);
  add([text("c", "Four.")]);
  vi.advanceTimersByTime(500);

  expect(said()).toEqual(["Two. Three. Four."]);
});

test("a later press about the same thing takes the texts of the earlier one away, and its own two stay", async () => {
  const { add } = await open();
  add([text("job", "Old."), text("job", "Old too.")]);
  add([text("skill", "Other.")]);

  add([text("job", "New."), text("job", "New too.")]);
  vi.advanceTimersByTime(500);

  expect(said()).toEqual(["Other. New. New too."]);
});

test("a press with no text takes away what it makes untrue, and the rest waits half a second more", async () => {
  const { add } = await open();
  add([text("job", "One."), text("skill", "Two.")]);
  vi.advanceTimersByTime(400);

  add([], ["job"]);

  expect(announce.mock.calls).toEqual([[""], [""]]);
  vi.advanceTimersByTime(499);
  expect(said()).toEqual([]);
  vi.advanceTimersByTime(1);
  expect(said()).toEqual(["Two."]);
});

test("a press with no text and nothing that waits leaves no timer", async () => {
  const { add } = await open();

  add([], ["job"]);

  expect(announce.mock.calls).toEqual([[""]]);
  expect(vi.getTimerCount()).toBe(0);
});

test("what is dropped is never said, and a later text comes alone", async () => {
  const { add, drop } = await open();
  add([text("job", "One.")]);

  drop();

  expect(vi.getTimerCount()).toBe(0);
  add([text("skill", "Two.")]);
  vi.advanceTimersByTime(500);
  expect(said()).toEqual(["Two."]);
});

test("after the page has left nothing is said and no timer is left", async () => {
  const { add, unmount } = await open();
  add([text("job", "One.")]);
  expect(vi.getTimerCount()).toBe(1);

  await unmount();

  expect(vi.getTimerCount()).toBe(0);
  vi.advanceTimersByTime(1000);
  expect(said()).toEqual([]);
});
