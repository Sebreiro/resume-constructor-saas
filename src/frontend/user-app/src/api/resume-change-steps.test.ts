import { expect, test } from "vitest";
import {
  atRest,
  withAnswer,
  withClosed,
  withDrop,
  withFailure,
  withPress,
  withReadAgain,
  withReadFailed,
  withRefusal,
  withRetry,
} from "./resume-change-steps";
import type { ResumeChange } from "./resume-change-steps";

const tick = (...itemIds: readonly string[]): ResumeChange => ({ kind: "shown", isShown: true, itemIds });

const order = (...itemIds: readonly string[]): ResumeChange => ({ kind: "itemOrder", itemIds });

const sections: ResumeChange = { kind: "sectionOrder", sections: [{ section: "Skills" }, { itemId: "own" }] };

const otherSections: ResumeChange = { kind: "sectionOrder", sections: [{ itemId: "own" }, { section: "Skills" }] };

const refusal = new Error("An item is gone.");

const reason = new Error("The connection was lost.");

test("a press puts its changes behind the ones that wait and leaves the state before it as it was", () => {
  const first = withPress(atRest, [tick("a")]);
  const second = withPress(first, [tick("b"), tick("c")]);

  expect(first).toEqual({ ...atRest, waiting: [tick("a")], phase: "sending" });
  expect(second).toEqual({ ...atRest, waiting: [tick("a"), tick("b"), tick("c")], phase: "sending" });
});

test("a press without a change is no step", () => {
  const failed = withFailure(withPress(atRest, [tick("a")]), reason);

  expect(withPress(failed, [])).toBe(failed);
});

test("an answer takes the first change off, and the phase is rest only when none waits", () => {
  const waiting = withPress(atRest, [tick("a"), tick("b")]);

  const one = withAnswer(waiting);

  expect(one).toEqual({ ...atRest, waiting: [tick("b")], phase: "sending" });
  expect(withAnswer(one)).toBe(atRest);
});

test("a failure takes back the change and everything behind it in one step", () => {
  const waiting = withPress(atRest, [tick("a"), tick("b")]);

  expect(withFailure(waiting, reason)).toEqual({
    ...atRest,
    failed: [tick("a"), tick("b")],
    phase: "failed",
    error: reason,
  });
});

test("Try again puts back what failed in its order and says so until nothing waits", () => {
  const retried = withRetry(withFailure(withPress(atRest, [tick("a"), tick("b")]), reason));

  expect(retried).toEqual({ ...atRest, waiting: [tick("a"), tick("b")], phase: "retrying" });
  expect(withAnswer(retried).phase).toBe("retrying");
  expect(withPress(retried, [tick("c")]).phase).toBe("retrying");
  expect(withAnswer(withAnswer(retried))).toBe(atRest);
});

test("Try again is no step when nothing failed", () => {
  const sending = withPress(atRest, [tick("a")]);

  expect(withRetry(atRest)).toBe(atRest);
  expect(withRetry(sending)).toBe(sending);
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
  const state = withFailure(withPress(atRest, failed), reason);

  expect(withPress(state, [pressed])).toEqual({ ...atRest, waiting: [...kept, pressed], phase: "sending" });
});

test("a press after a failure takes out what any of its changes names", () => {
  const state = withFailure(withPress(atRest, [tick("a", "b", "c"), order("d")]), reason);

  expect(withPress(state, [tick("a"), tick("c"), order("d", "e")]).waiting).toEqual([
    tick("b"),
    tick("a"),
    tick("c"),
    order("d", "e"),
  ]);
});

test("a press leaves the changes that wait as they are, because the first one is on its way", () => {
  const state = withPress(atRest, [tick("a", "b")]);

  expect(withPress(state, [tick("a")]).waiting).toEqual([tick("a", "b"), tick("a")]);
});

test("a refusal drops everything and asks for a read, which ends in refused", () => {
  const refused = withRefusal(refusal);

  expect(refused).toEqual({ ...atRest, phase: "readingAgain", error: refusal, needsRead: true });
  expect(withReadAgain(refused)).toEqual({ ...atRest, phase: "refused", error: refusal });
});

test("a press while the page is read waits for it, and the refusal is told after it was stored", () => {
  const pressed = withPress(withRefusal(refusal), [tick("a")]);
  const read = withReadAgain(pressed);

  expect(pressed).toMatchObject({ phase: "readingAgain", waiting: [tick("a")], needsRead: true });
  expect(read).toMatchObject({ phase: "sending", waiting: [tick("a")], needsRead: false });
  expect(withPress(read, [tick("b")]).error).toBe(refusal);
  expect(withAnswer(read)).toEqual({ ...atRest, phase: "refused", error: refusal });
});

test("a read that fails takes back what waits for it, and the next change reads first", () => {
  const failed = withReadFailed(withPress(withRefusal(refusal), [tick("a")]), reason);

  expect(failed).toEqual({ ...atRest, failed: [tick("a")], phase: "failed", error: reason, needsRead: true });
  expect(withPress(failed, [tick("b")])).toEqual({
    ...atRest,
    waiting: [tick("a"), tick("b")],
    phase: "sending",
    needsRead: true,
  });
});

test("Try again after a read that failed reads, sends the later changes, and ends in refused", () => {
  const retried = withRetry(withReadFailed(withPress(withRefusal(refusal), [tick("a")]), reason));

  expect(retried).toMatchObject({ phase: "retrying", waiting: [tick("a")], needsRead: true });
  expect(withReadAgain(retried)).toMatchObject({ phase: "retrying", needsRead: false });
  expect(withAnswer(withReadAgain(retried)).phase).toBe("refused");
});

test("a press ends refused, and its answer leads to rest", () => {
  const pressed = withPress(withReadAgain(withRefusal(refusal)), [tick("a")]);

  expect(pressed).toEqual({ ...atRest, waiting: [tick("a")], phase: "sending" });
  expect(withAnswer(pressed)).toBe(atRest);
});

test("Got it turns refused into rest and leaves every other phase", () => {
  const failed = withFailure(withPress(atRest, [tick("a")]), reason);

  expect(withClosed(withReadAgain(withRefusal(refusal)))).toBe(atRest);
  expect(withClosed(failed)).toBe(failed);
});

test("a drop leaves the rest with its mark, a press takes the mark away, and a state at rest gets none", () => {
  const dropped = withDrop(withPress(atRest, [tick("a")]));

  expect(dropped).toEqual({ ...atRest, isDropped: true });
  expect(withPress(dropped, [tick("b")]).isDropped).toBe(false);
  expect(withDrop(withFailure(withPress(atRest, [tick("a")]), reason)).isDropped).toBe(true);
  expect(withDrop(withReadAgain(withRefusal(refusal))).isDropped).toBe(true);
  expect(withDrop(atRest)).toBe(atRest);
});
