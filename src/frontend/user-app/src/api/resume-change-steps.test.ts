import { expect, test } from "vitest";
import { atRest, withAnswer, withFailure, withPress, withRetry } from "./resume-change-steps";
import type { ResumeChange } from "./resume-change-steps";

const tick = (...itemIds: readonly string[]): ResumeChange => ({ kind: "shown", isShown: true, itemIds });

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
