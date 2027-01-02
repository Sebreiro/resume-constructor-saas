import { expect, test, vi } from "vitest";
import type { ResumeChange } from "./resume-change-steps";
import { createResumeChanges } from "./resume-changes";

const resume = "resume-1";

const other = "resume-2";

const tick = (...itemIds: readonly string[]): ResumeChange => ({ kind: "shown", isShown: true, itemIds });

/**
 * Names a change by its ids, so an order of changes reads as a list of words.
 */
const nameOf = (change: ResumeChange): string =>
  change.kind === "sectionOrder" ? "sections" : change.itemIds.join("+");

const namesOf = (changes: readonly ResumeChange[]): string => changes.map(nameOf).join(" ");

/**
 * A call that runs until the test ends it.
 */
interface HeldCall {
  readonly name: string;
  readonly answer: () => void;
  readonly fail: (error: unknown) => void;
}

/**
 * Lets everything run that is ready now. The queue waits for nothing but promises, so after one turn of the event loop
 * it has done all it does before the next held call ends.
 */
const turn = (): Promise<void> =>
  new Promise((resolve) => {
    setTimeout(resolve);
  });

/**
 * Makes a queue whose calls the test holds, and writes down in one list what is sent and every state.
 */
const setUp = () => {
  const calls: HeldCall[] = [];
  const log: string[] = [];
  const accept = vi.fn<(answer: string) => void>();
  const onLost = vi.fn<(error: unknown) => void>();
  const hold = (name: string): Promise<string> =>
    new Promise((resolve, reject) => {
      calls.push({
        name,
        answer: () => {
          resolve(`answer to ${name}`);
        },
        fail: reject,
      });
      log.push(name);
    });
  const queue = createResumeChanges<string>({
    send: (resumeId, change) => hold(`send ${resumeId === resume ? "" : `${resumeId} `}${nameOf(change)}`),
    accept,
    onLost,
  });
  queue.subscribe(() => {
    const { phase, waiting, failed } = queue.stateOf(resume);
    log.push(`${phase} [${namesOf(waiting)}] [${namesOf(failed)}]`);
  });
  const end = async (name: string, how: (call: HeldCall) => void): Promise<void> => {
    const call = calls.findLast((held) => held.name === name);
    if (call === undefined) {
      throw new Error(`Nothing was called "${name}"; the calls are: ${calls.map((held) => held.name).join(", ")}.`);
    }
    how(call);
    await turn();
  };
  return {
    queue,
    log,
    accept,
    onLost,
    calls: () => calls.map(({ name }) => name),
    answer: (name: string) =>
      end(name, (call) => {
        call.answer();
      }),
    fail: (name: string, error: unknown) =>
      end(name, (call) => {
        call.fail(error);
      }),
  };
};

const offline = new Error("The connection was lost.");

/**
 * Presses "a", "b" and "c" and lets the first be sent.
 */
const pressThree = async ({ queue }: ReturnType<typeof setUp>): Promise<void> => {
  queue.press(resume, [tick("a")]);
  queue.press(resume, [tick("b")]);
  queue.press(resume, [tick("c")]);
  await turn();
};

test("three presses are sent one after another in their order, and the rest comes with the last answer", async () => {
  const page = setUp();

  await pressThree(page);
  await page.answer("send a");
  await page.answer("send b");
  await page.answer("send c");

  expect(page.log).toEqual([
    "sending [a] []",
    "sending [a b] []",
    "sending [a b c] []",
    "send a",
    "sending [b c] []",
    "send b",
    "sending [c] []",
    "send c",
    "rest [] []",
  ]);
  expect(page.accept.mock.calls).toEqual([["answer to send a"], ["answer to send b"], ["answer to send c"]]);
  expect(page.onLost).not.toHaveBeenCalled();
});

test("a change is in the state when the press returns, and its request starts after that", async () => {
  const { queue, calls } = setUp();

  const tookFailedAlong = queue.press(resume, [tick("a")]);

  expect(tookFailedAlong).toBe(false);
  expect(queue.stateOf(resume).waiting).toEqual([tick("a")]);
  expect(calls()).toEqual([]);

  await turn();

  expect(calls()).toEqual(["send a"]);
});

test("a change that fails goes back with everything behind it, and nothing is sent again by itself", async () => {
  const page = setUp();

  await pressThree(page);
  await page.answer("send a");
  await page.fail("send b", offline);
  await turn();

  expect(page.calls()).toEqual(["send a", "send b"]);
  expect(page.queue.stateOf(resume)).toEqual({
    waiting: [],
    failed: [tick("b"), tick("c")],
    phase: "failed",
    error: offline,
    needsRead: false,
    isDropped: false,
  });
  expect(page.onLost.mock.calls).toEqual([[offline]]);
});

test("Try again sends what went back in its order, and a second failure is a new one", async () => {
  const page = setUp();
  const again = new Error("The connection was lost again.");

  await pressThree(page);
  await page.fail("send a", offline);
  page.queue.tryAgain(resume);
  await turn();
  await page.answer("send a");
  await page.fail("send b", again);
  const second = page.queue.stateOf(resume);
  page.queue.tryAgain(resume);
  await turn();
  await page.answer("send b");
  await page.answer("send c");

  expect(second).toMatchObject({ phase: "failed", error: again });
  expect(page.log.slice(4)).toEqual([
    "failed [] [a b c]",
    "retrying [a b c] []",
    "send a",
    "retrying [b c] []",
    "send b",
    "failed [] [b c]",
    "retrying [b c] []",
    "send b",
    "retrying [c] []",
    "send c",
    "rest [] []",
  ]);
});

test("an answer that cannot be stored counts as a failure, so nobody waits for its end", async () => {
  const page = setUp();
  page.accept.mockImplementationOnce(() => {
    throw offline;
  });

  await pressThree(page);
  await page.answer("send a");

  expect(page.queue.stateOf(resume)).toMatchObject({ phase: "failed", error: offline });
});

test("the changes of two resumes are sent side by side", async () => {
  const page = setUp();

  page.queue.press(resume, [tick("a"), tick("b")]);
  page.queue.press(other, [tick("c"), tick("d")]);
  await turn();
  expect(page.calls()).toEqual(["send a", "send resume-2 c"]);

  await page.fail("send a", offline);
  await page.answer("send resume-2 c");

  expect(page.calls()).toEqual(["send a", "send resume-2 c", "send resume-2 d"]);
  expect(page.queue.stateOf(other)).toMatchObject({ phase: "sending", waiting: [tick("d")] });
});

test("the state is the same object until something changed, and who left is told nothing", async () => {
  const page = setUp();
  const listener = vi.fn();
  const leave = page.queue.subscribe(listener);
  const before = page.queue.stateOf(resume);
  page.queue.tryAgain(resume);

  expect(page.queue.stateOf(resume)).toBe(before);
  expect(listener).not.toHaveBeenCalled();

  page.queue.press(resume, [tick("a")]);
  const pressed = page.queue.stateOf(resume);
  await turn();

  expect(pressed).not.toBe(before);
  expect(page.queue.stateOf(resume)).toBe(pressed);
  expect(listener).toHaveBeenCalledTimes(1);

  leave();
  await page.answer("send a");

  expect(listener).toHaveBeenCalledTimes(1);
});
