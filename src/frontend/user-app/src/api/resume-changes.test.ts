import { expect, test, vi } from "vitest";
import { atRest } from "./resume-change-steps";
import type { ResumeChange } from "./resume-change-steps";
import stepsSource from "./resume-change-steps.ts?raw";
import { createResumeChanges } from "./resume-changes";
import queueSource from "./resume-changes.ts?raw";

const resume = "resume-1";
const other = "resume-2";

const tick = (...itemIds: readonly string[]): ResumeChange => ({ kind: "shown", isShown: true, itemIds });

const offline = new Error("The connection was lost.");

/** An answer that says an item, a list or the resume is not there any more. */
const refusal = new Error("404");

/** Names a change by its ids, so an order of changes reads as a list of words. */
const nameOf = (change: ResumeChange): string =>
  change.kind === "sectionOrder" ? "sections" : change.itemIds.join("+");

const namesOf = (changes: readonly ResumeChange[]): string => changes.map(nameOf).join(" ");

/** A call that runs until the test ends it. */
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

/** Makes a queue whose calls the test holds, and writes down in one list what is sent and every state. */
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
    isRefusal: (error) => error === refusal,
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
    state: (resumeId = resume) => queue.stateOf(resumeId),
    accept,
    onLost,
    attach: () => queue.attach(resume, () => hold("read")),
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

/** Presses changes at once and lets the first be sent. */
const press = async ({ queue }: ReturnType<typeof setUp>, ...changes: readonly ResumeChange[]): Promise<void> => {
  queue.press(resume, changes);
  await turn();
};

/** A page with the changes "a", "b" and "c", of which the first is sent. */
const withThree = async (): Promise<ReturnType<typeof setUp>> => {
  const page = setUp();
  await press(page, tick("a"), tick("b"), tick("c"));
  return page;
};

/** Sends again what went back. */
const retry = async ({ queue }: ReturnType<typeof setUp>): Promise<void> => {
  queue.tryAgain(resume);
  await turn();
};

/** Answers changes one after another, each once it was sent. */
const store = async ({ answer }: ReturnType<typeof setUp>, ...names: readonly string[]): Promise<void> => {
  for (const name of names) {
    await answer(`send ${name}`);
  }
};

/** A page that is open on the resume and whose first change was refused, so it is read again. */
const withRefused = async (): Promise<ReturnType<typeof setUp>> => {
  const page = await withThree();
  page.attach();
  await page.fail("send a", refusal);
  return page;
};

/** The same page once that read has failed. */
const withFailedRead = async (): Promise<ReturnType<typeof setUp>> => {
  const page = await withRefused();
  await page.fail("read", offline);
  return page;
};

/**
 * Waits until the queue of the resume comes to rest, as a caller does, and answers whether its changes were dropped.
 */
const restOf = ({ queue, state }: ReturnType<typeof setUp>): Promise<boolean> =>
  new Promise((resolve) => {
    const leave = queue.subscribe(() => {
      if (state().phase === "rest") {
        leave();
        resolve(state().isDropped);
      }
    });
  });

const droppedState = { ...atRest, isDropped: true };

test("three presses are sent one after another in their order, and the rest comes with the last answer", async () => {
  const page = setUp();

  page.queue.press(resume, [tick("a")]);
  page.queue.press(resume, [tick("b")]);
  await press(page, tick("c"));
  await store(page, "a", "b", "c");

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
  const page = setUp();

  expect(page.queue.press(resume, [tick("a")])).toBe(false);
  expect(page.state().waiting).toEqual([tick("a")]);
  expect(page.calls()).toEqual([]);
  await turn();
  expect(page.calls()).toEqual(["send a"]);
});

test("Failure: the change goes back with everything behind it, and nothing is sent again by itself", async () => {
  const page = await withThree();
  await page.answer("send a");
  await page.fail("send b", offline);

  expect(page.calls()).toEqual(["send a", "send b"]);
  expect(page.state()).toMatchObject({ phase: "failed", error: offline, waiting: [], failed: [tick("b"), tick("c")] });
  expect(page.onLost.mock.calls).toEqual([[offline]]);
});

test("Try again sends what went back in its order, and a second failure is a new one", async () => {
  const page = await withThree();
  const again = new Error("The connection was lost again.");

  await page.fail("send a", offline);
  await retry(page);
  await page.answer("send a");
  await page.fail("send b", again);
  const second = page.state();
  await retry(page);
  await store(page, "b", "c");

  expect(second).toMatchObject({ phase: "failed", error: again });
  expect(page.log.slice(2)).toEqual([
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

test("Failure: an answer that cannot be stored counts as one, so nobody waits for its end", async () => {
  const page = await withThree();
  page.accept.mockImplementationOnce(() => {
    throw offline;
  });

  await page.answer("send a");

  expect(page.state()).toMatchObject({ phase: "failed", error: offline });
});

test("the changes of two resumes are sent side by side", async () => {
  const page = await withThree();
  page.queue.press(other, [tick("d"), tick("e")]);
  await turn();
  expect(page.calls()).toEqual(["send a", "send resume-2 d"]);

  await page.fail("send a", offline);
  await page.answer("send resume-2 d");

  expect(page.calls()).toEqual(["send a", "send resume-2 d", "send resume-2 e"]);
  expect(page.state(other)).toMatchObject({ phase: "sending", waiting: [tick("e")] });
});

test("the state is the same object until something changed, and who left is told nothing", async () => {
  const page = setUp();
  const listener = vi.fn();
  const leave = page.queue.subscribe(listener);
  const before = page.state();
  page.queue.tryAgain(resume);
  page.queue.dropAll();
  expect(page.state()).toBe(before);
  expect(listener).not.toHaveBeenCalled();

  page.queue.press(resume, [tick("a")]);
  const pressed = page.state();
  await turn();
  expect(pressed).not.toBe(before);
  expect(page.state()).toBe(pressed);

  leave();
  await page.answer("send a");
  expect(listener).toHaveBeenCalledTimes(1);
});

test("Press: a new press takes the failed changes along, sends them before itself and says so", async () => {
  const page = setUp();
  await press(page, tick("a", "b"), tick("c"));
  await page.fail("send a+b", offline);

  expect(page.queue.press(resume, [tick("b")])).toBe(true);
  await turn();
  await store(page, "a", "c", "b");

  expect(page.calls()).toEqual(["send a+b", "send a", "send c", "send b"]);
  expect(page.state().phase).toBe("rest");

  await press(page, tick("a"));
  await page.fail("send a", offline);
  expect(page.queue.press(resume, [tick("a", "b")])).toBe(false);
});

test("Answer: one that raises nothing is handed on too, and the next change is sent", async () => {
  const page = await withThree();
  await page.answer("send a");

  expect(page.accept.mock.calls).toEqual([["answer to send a"]]);
  expect(page.calls()).toEqual(["send a", "send b"]);
});

test("404, 409: everything of that resume is dropped and the page is read once, then it is refused", async () => {
  const page = await withRefused();
  expect(page.state()).toMatchObject({ phase: "readingAgain", waiting: [], failed: [] });

  await page.answer("read");

  expect(page.calls()).toEqual(["send a", "read"]);
  expect(page.state()).toMatchObject({ phase: "refused", waiting: [], failed: [], needsRead: false });
  expect(page.accept).not.toHaveBeenCalled();
  expect(page.onLost.mock.calls).toEqual([[refusal]]);
});

test("404, 409: without an open page it is refused at once, and a later press ends that and is sent", async () => {
  const page = await withThree();
  page.attach()();

  await page.fail("send a", refusal);
  await press(page, tick("d"));
  await page.answer("send d");

  expect(page.log.slice(2)).toEqual(["refused [] []", "sending [d] []", "send d", "rest [] []"]);
});

test("404, 409: a press during the read waits for it, and the refusal is told once it was stored", async () => {
  const page = await withRefused();
  await press(page, tick("d"));
  expect(page.state().waiting).toEqual([tick("d")]);
  expect(page.calls()).toEqual(["send a", "read"]);

  await page.answer("read");
  await page.answer("send d");

  expect(page.calls()).toEqual(["send a", "read", "send d"]);
  expect(page.state().phase).toBe("refused");
});

test("404, 409: a page that opened later keeps its reader when the one before it leaves", async () => {
  const page = await withThree();
  const leaveFirst = page.queue.attach(resume, () => Promise.reject(offline));
  page.attach();
  leaveFirst();

  await page.fail("send a", refusal);

  expect(page.calls()).toEqual(["send a", "read"]);
});

test("That read fails: the reason is the one of the read, and Try again reads and sends nothing refused", async () => {
  const page = await withFailedRead();
  expect(page.state()).toMatchObject({ phase: "failed", error: offline, failed: [], needsRead: true });
  expect(page.onLost.mock.calls).toEqual([[refusal], [offline]]);

  await retry(page);
  expect(page.state().phase).toBe("retrying");
  await page.answer("read");

  expect(page.calls()).toEqual(["send a", "read", "read"]);
  expect(page.state()).toMatchObject({ phase: "refused", needsRead: false });
});

test("That read fails: a new press waits at once, the page is read, and then the press is sent", async () => {
  const page = await withFailedRead();
  await press(page, tick("d"));
  expect(page.state().waiting).toEqual([tick("d")]);
  expect(page.calls()).toEqual(["send a", "read", "read"]);

  await page.answer("read");
  await page.answer("send d");

  expect(page.calls()).toEqual(["send a", "read", "read", "send d"]);
  expect(page.state().phase).toBe("rest");
});

test("That read fails: when it fails again, the new press waits with it under Try again", async () => {
  const page = await withFailedRead();
  const again = new Error("The connection was lost again.");

  await press(page, tick("d"));
  await page.fail("read", again);

  expect(page.calls()).toEqual(["send a", "read", "read"]);
  expect(page.state()).toMatchObject({ phase: "failed", error: again, failed: [tick("d")], needsRead: true });
});

test("A press whose item is gone by then: it is sent and gets its own refusal", async () => {
  const page = await withFailedRead();
  await press(page, tick("gone"));
  await page.answer("read");
  await page.fail("send gone", refusal);
  await page.answer("read");

  expect(page.calls()).toEqual(["send a", "read", "read", "send gone", "read"]);
  expect(page.state()).toMatchObject({ phase: "refused", waiting: [], failed: [] });
});

test("Delete of the resume: its changes are dropped, and those of another resume stay", async () => {
  const page = await withThree();
  page.queue.press(other, [tick("d")]);
  await turn();

  page.queue.drop(resume);
  await page.answer("send a");

  expect(page.calls()).toEqual(["send a", "send resume-2 d"]);
  expect(page.accept).not.toHaveBeenCalled();
  expect(page.state()).toEqual(droppedState);
  expect(page.state(other)).toMatchObject({ phase: "sending", waiting: [tick("d")], isDropped: false });
});

test("Other account, sign-out: dropAll ends the sending, and a late answer changes nothing", async () => {
  const page = await withThree();
  page.queue.press(other, [tick("d")]);
  await turn();
  await page.fail("send resume-2 d", offline);

  page.queue.dropAll();
  const sentBefore = page.calls().length;
  const dropped = page.state();
  await page.answer("send a");

  expect(page.calls()).toHaveLength(sentBefore);
  expect(page.state()).toBe(dropped);
  expect([dropped, page.state(other)]).toEqual([droppedState, droppedState]);
  expect(page.queue.hasUnsaved()).toBe(false);
  expect(page.accept).not.toHaveBeenCalled();
});

test("Other account, sign-out: a late failure is told to nobody and starts no read", async () => {
  const page = await withThree();
  page.attach();

  page.queue.dropAll();
  await page.fail("send a", refusal);

  expect(page.calls()).toEqual(["send a"]);
  expect(page.onLost).not.toHaveBeenCalled();
  expect(page.state()).toEqual(droppedState);
});

test("Other account, sign-out: only the first press after it is sent, and the old answer does not count", async () => {
  const page = await withThree();
  page.queue.dropAll();
  page.queue.press(resume, [tick("never sent")]);
  page.queue.dropAll();

  await press(page, tick("d"));
  await page.answer("send a");

  expect(page.calls()).toEqual(["send a", "send d"]);
  expect(page.state()).toMatchObject({ waiting: [tick("d")], phase: "sending", isDropped: false });
});

test("Other account, sign-out: an error that leads to dropAll by itself ends the queue too", async () => {
  const page = await withThree();
  page.attach();
  page.onLost.mockImplementation(page.queue.dropAll);

  await page.fail("send a", refusal);

  expect(page.calls()).toEqual(["send a"]);
  expect(page.state()).toEqual(droppedState);
});

test("who waits for the rest hears of dropAll once all states are new, and can tell it from stored", async () => {
  const page = await withThree();
  page.queue.press(other, [tick("d")]);
  const isDropped = restOf(page);
  const seen: boolean[][] = [];
  const leave = page.queue.subscribe(() => {
    seen.push([page.state().isDropped, page.state(other).isDropped]);
  });

  page.queue.dropAll();
  leave();
  expect(seen).toEqual([[true, true]]);
  await expect(isDropped).resolves.toBe(true);
  const isNextDropped = restOf(page);
  await press(page, tick("a"), tick("b"), tick("c"));
  await store(page, "a", "b", "c");
  await expect(isNextDropped).resolves.toBe(false);
});

test("hasUnsaved: true while a change waits, is sent or has failed, and false once refused or closed", async () => {
  const page = setUp();
  const { hasUnsaved } = page.queue;
  expect(hasUnsaved()).toBe(false);
  page.queue.press(resume, [tick("a")]);
  expect(hasUnsaved()).toBe(true);
  await turn();
  expect(hasUnsaved()).toBe(true);
  await page.fail("send a", offline);
  expect(hasUnsaved()).toBe(true);
  await retry(page);
  await page.fail("send a", refusal);
  expect([page.state().phase, hasUnsaved()]).toEqual(["refused", false]);
  page.queue.close(resume);
  expect(page.state()).toEqual(atRest);
  await press(page, tick("b"));
  await page.answer("send b");
  expect([page.state().phase, hasUnsaved()]).toEqual(["rest", false]);
});

test("the queue imports its steps and nothing else, and the steps only types of the contract", () => {
  const importsOf = (source: string): readonly string[] => [
    ...new Set([...source.matchAll(/(?:from|import)\s*\(?\s*"([^"]+)"/g)].map(([, path]) => path ?? "")),
  ];

  expect(importsOf(queueSource)).toEqual(["./resume-change-steps"]);
  expect(importsOf(stepsSource).filter((path) => !path.startsWith("./generated/model/"))).toEqual([]);
});
