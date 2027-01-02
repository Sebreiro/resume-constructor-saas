import { expect, test } from "vitest";
import * as steps from "./resume-change-steps";
import type { ResumeChange } from "./resume-change-steps";

const tick = (...itemIds: readonly string[]): ResumeChange => ({ kind: "shown", isShown: true, itemIds });

const order = (...itemIds: readonly string[]): ResumeChange => ({ kind: "itemOrder", itemIds });

const sections: ResumeChange = { kind: "sectionOrder", sections: [{ section: "Skills" }, { itemId: "own" }] };

const otherSections: ResumeChange = { kind: "sectionOrder", sections: [{ itemId: "own" }, { section: "Skills" }] };

const refusal = new Error("An item is gone.");

const reason = new Error("The connection was lost.");

test("a press puts its changes behind the ones that wait and leaves the state before it as it was", () => {
  const first = steps.withPress(steps.atRest, [tick("a")]);
  const second = steps.withPress(first, [tick("b"), tick("c")]);

  expect(first).toEqual({ ...steps.atRest, waiting: [tick("a")], phase: "sending" });
  expect(second).toEqual({ ...steps.atRest, waiting: [tick("a"), tick("b"), tick("c")], phase: "sending" });
});

test("a press without a change is no step", () => {
  const failed = steps.withFailure(steps.withPress(steps.atRest, [tick("a")]), reason);

  expect(steps.withPress(failed, [])).toBe(failed);
});

test("an answer takes the first change off, and the phase is rest only when none waits", () => {
  const waiting = steps.withPress(steps.atRest, [tick("a"), tick("b")]);

  const one = steps.withAnswer(waiting);

  expect(one).toEqual({ ...steps.atRest, waiting: [tick("b")], phase: "sending" });
  expect(steps.withAnswer(one)).toBe(steps.atRest);
});

test("a failure takes back the change and everything behind it in one step", () => {
  const waiting = steps.withPress(steps.atRest, [tick("a"), tick("b")]);

  expect(steps.withFailure(waiting, reason)).toEqual({
    ...steps.atRest,
    failed: [tick("a"), tick("b")],
    phase: "failed",
    error: reason,
  });
});

test("Try again puts back what failed in its order and says so until nothing waits", () => {
  const retried = steps.withRetry(steps.withFailure(steps.withPress(steps.atRest, [tick("a"), tick("b")]), reason));

  expect(retried).toEqual({ ...steps.atRest, waiting: [tick("a"), tick("b")], phase: "retrying" });
  expect(steps.withAnswer(retried).phase).toBe("retrying");
  expect(steps.withPress(retried, [tick("c")]).phase).toBe("retrying");
  expect(steps.withAnswer(steps.withAnswer(retried))).toBe(steps.atRest);
});

test("Try again is no step when nothing failed", () => {
  const sending = steps.withPress(steps.atRest, [tick("a")]);

  expect(steps.withRetry(steps.atRest)).toBe(steps.atRest);
  expect(steps.withRetry(sending)).toBe(sending);
});

test.each<
  readonly [name: string, failed: readonly ResumeChange[], pressed: ResumeChange, kept: readonly ResumeChange[]]
>([
  ["a tick drops its ids from a failed tick and keeps the others", [tick("a", "b", "c")], tick("b"), [tick("a", "c")]],
  ["a tick drops a failed tick that names nothing any more", [tick("a"), tick("b")], tick("a", "x"), [tick("b")]],
  [
    "an order drops a failed order that shares an id with it",
    [order("a", "b"), order("c")],
    order("b", "a"),
    [order("c")],
  ],
  ["an order of the sections drops a failed one", [sections, tick("own")], otherSections, [tick("own")]],
  ["a failed tick and a new order both stay", [tick("a")], order("a", "b"), [tick("a")]],
  ["a failed order and a new tick both stay", [order("a", "b")], tick("a"), [order("a", "b")]],
  ["a failed order of the sections and a new order of items both stay", [sections], order("own"), [sections]],
])("a press after a failure: %s", (_name, failed, pressed, kept) => {
  const state = steps.withFailure(steps.withPress(steps.atRest, failed), reason);

  expect(steps.withPress(state, [pressed])).toEqual({ ...steps.atRest, waiting: [...kept, pressed], phase: "sending" });
});

test("a press after a failure takes out what any of its changes names", () => {
  const state = steps.withFailure(steps.withPress(steps.atRest, [tick("a", "b", "c"), order("d")]), reason);

  expect(steps.withPress(state, [tick("a"), tick("c"), order("d", "e")]).waiting).toEqual([
    tick("b"),
    tick("a"),
    tick("c"),
    order("d", "e"),
  ]);
});

test("a press leaves the changes that wait as they are, because the first one is on its way", () => {
  const state = steps.withPress(steps.atRest, [tick("a", "b")]);

  expect(steps.withPress(state, [tick("a")]).waiting).toEqual([tick("a", "b"), tick("a")]);
});

test("a refusal drops everything and asks for a read, which ends in refused", () => {
  const refused = steps.withRefusal(refusal);

  expect(refused).toEqual({ ...steps.atRest, phase: "readingAgain", error: refusal, needsRead: true });
  expect(steps.withReadAgain(refused)).toEqual({ ...steps.atRest, phase: "refused", error: refusal });
});

test("a press while the page is read waits for it, and the refusal is told after it was stored", () => {
  const pressed = steps.withPress(steps.withRefusal(refusal), [tick("a")]);
  const read = steps.withReadAgain(pressed);

  expect(pressed).toMatchObject({ phase: "readingAgain", waiting: [tick("a")], needsRead: true });
  expect(read).toMatchObject({ phase: "sending", waiting: [tick("a")], needsRead: false });
  expect(steps.withPress(read, [tick("b")]).error).toBe(refusal);
  expect(steps.withAnswer(read)).toEqual({ ...steps.atRest, phase: "refused", error: refusal });
});

test("a read that fails takes back what waits for it, and the next change reads first", () => {
  const failed = steps.withReadFailed(steps.withPress(steps.withRefusal(refusal), [tick("a")]), reason);

  expect(failed).toEqual({ ...steps.atRest, failed: [tick("a")], phase: "failed", error: reason, needsRead: true });
  expect(steps.withPress(failed, [tick("b")])).toEqual({
    ...steps.atRest,
    waiting: [tick("a"), tick("b")],
    phase: "sending",
    needsRead: true,
  });
});

test("Try again after a read that failed reads, sends the later changes, and ends in refused", () => {
  const retried = steps.withRetry(
    steps.withReadFailed(steps.withPress(steps.withRefusal(refusal), [tick("a")]), reason),
  );

  expect(retried).toMatchObject({ phase: "retrying", waiting: [tick("a")], needsRead: true });
  expect(steps.withReadAgain(retried)).toMatchObject({ phase: "retrying", needsRead: false });
  expect(steps.withAnswer(steps.withReadAgain(retried)).phase).toBe("refused");
});

test("a press ends refused, and its answer leads to rest", () => {
  const pressed = steps.withPress(steps.withReadAgain(steps.withRefusal(refusal)), [tick("a")]);

  expect(pressed).toEqual({ ...steps.atRest, waiting: [tick("a")], phase: "sending" });
  expect(steps.withAnswer(pressed)).toBe(steps.atRest);
});

test("Got it turns refused into rest and leaves every other phase", () => {
  const failed = steps.withFailure(steps.withPress(steps.atRest, [tick("a")]), reason);

  expect(steps.withClosed(steps.withReadAgain(steps.withRefusal(refusal)))).toBe(steps.atRest);
  expect(steps.withClosed(failed)).toBe(failed);
});

test("a drop leaves the rest with its mark, a press takes the mark away, and a state at rest gets none", () => {
  const dropped = steps.withDrop(steps.withPress(steps.atRest, [tick("a")]));

  expect(dropped).toEqual({ ...steps.atRest, isDropped: true });
  expect(steps.withPress(dropped, [tick("b")]).isDropped).toBe(false);
  expect(steps.withDrop(steps.withFailure(steps.withPress(steps.atRest, [tick("a")]), reason)).isDropped).toBe(true);
  expect(steps.withDrop(steps.withReadAgain(steps.withRefusal(refusal))).isDropped).toBe(true);
  expect(steps.withDrop(steps.atRest)).toBe(steps.atRest);
});
