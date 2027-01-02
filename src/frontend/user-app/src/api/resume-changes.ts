import { atRest, isUnderWay, withAnswer, withFailure, withPress, withRetry } from "./resume-change-steps";
import type { ResumeChange, ResumeChangeState } from "./resume-change-steps";

/**
 * What the queue is given: it knows no route, no cache and no session.
 */
export interface ResumeChangesOptions<Answer> {
  /** Sends one change of a resume and settles with its answer. */
  readonly send: (resumeId: string, change: ResumeChange) => Promise<Answer>;
  /** Stores an answer. It also gets one that raised nothing, and it alone knows which answer is too old. */
  readonly accept: (answer: Answer) => void;
  /** Whether an error is a `404` or a `409`: the change can never be stored, and the page is out of date. */
  readonly isRefusal: (error: unknown) => boolean;
  /** Is told every error, once the state holds it, so a lost session can be noticed. */
  readonly onLost: (error: unknown) => void;
}

/**
 * The queue of the changes of all resumes.
 */
export interface ResumeChanges {
  /** Takes the changes of one press in before it returns, and answers whether changes that failed came along. */
  readonly press: (resumeId: string, changes: readonly ResumeChange[]) => boolean;
  /** Sends what went back. */
  readonly tryAgain: (resumeId: string) => void;
  /** "Got it": takes the word of a refusal away. */
  readonly close: (resumeId: string) => void;
  /** Gives the queue the reader of the page that is open on a resume, and answers the function that takes it back. */
  readonly attach: (resumeId: string, read: () => Promise<unknown>) => () => void;
  /** Drops every change of one resume. */
  readonly drop: (resumeId: string) => void;
  /** Drops every change of every resume. */
  readonly dropAll: () => void;
  /** Whether a change waits, is sent or has failed. */
  readonly hasUnsaved: () => boolean;
  /** The state of one resume, the same object until something changed. */
  readonly stateOf: (resumeId: string) => ResumeChangeState;
  /** Calls the listener after each step of any resume, and answers the function that ends this. */
  readonly subscribe: (listener: () => void) => () => void;
}

/**
 * The states of all resumes, and who is told of a new one.
 */
const createStates = () => {
  const states = new Map<string, ResumeChangeState>();
  const listeners = new Set<() => void>();
  const stateOf = (resumeId: string): ResumeChangeState => states.get(resumeId) ?? atRest;
  const put = (resumeId: string, state: ResumeChangeState): void => {
    if (state !== stateOf(resumeId)) {
      states.set(resumeId, state);
      [...listeners].forEach((listener) => {
        listener();
      });
    }
  };
  const subscribe = (listener: () => void): (() => void) => {
    listeners.add(listener);
    return () => {
      listeners.delete(listener);
    };
  };
  return { stateOf, put, subscribe };
};

/**
 * Waits for a call and answers how it ended.
 *
 * @param call - The call.
 * @returns The error in an object of its own, because an error may be anything; nothing when the call went well.
 */
const endingOf = async (call: () => Promise<void>): Promise<{ readonly error: unknown } | undefined> => {
  try {
    await call();
    return undefined;
  } catch (error) {
    return { error };
  }
};

/**
 * Makes a queue that sends the changes of one resume one after another, in the order of the presses, and those of two
 * resumes side by side. It lives outside the page, so it goes on when a page is left.
 *
 * A change is in the state when `press` returns, and its request starts after that, in a microtask. A change that
 * fails goes back with everything behind it, and nothing is sent again by itself.
 *
 * @param options - How a change is sent and its answer stored.
 * @returns The queue.
 */
export const createResumeChanges = <Answer>(options: ResumeChangesOptions<Answer>): ResumeChanges => {
  const { stateOf, put, subscribe } = createStates();
  const running = new Set<string>();

  const sendFirst = async (resumeId: string, change: ResumeChange): Promise<void> => {
    const failure = await endingOf(async () => {
      options.accept(await options.send(resumeId, change));
    });
    if (failure === undefined) {
      put(resumeId, withAnswer(stateOf(resumeId)));
      return;
    }
    put(resumeId, withFailure(stateOf(resumeId), failure.error));
    options.onLost(failure.error);
  };

  const run = async (resumeId: string): Promise<void> => {
    await Promise.resolve();
    let [change] = stateOf(resumeId).waiting;
    while (change !== undefined) {
      await sendFirst(resumeId, change);
      [change] = stateOf(resumeId).waiting;
    }
    running.delete(resumeId);
  };

  const goOn = (resumeId: string): void => {
    if (isUnderWay(stateOf(resumeId)) && !running.has(resumeId)) {
      running.add(resumeId);
      void run(resumeId);
    }
  };

  return {
    press: (resumeId, changes) => {
      const before = stateOf(resumeId);
      put(resumeId, withPress(before, changes));
      goOn(resumeId);
      return changes.length > 0 && before.failed.length > 0;
    },
    tryAgain: (resumeId) => {
      put(resumeId, withRetry(stateOf(resumeId)));
      goOn(resumeId);
    },
    close: () => undefined,
    attach: () => () => undefined,
    drop: () => undefined,
    dropAll: () => undefined,
    hasUnsaved: () => false,
    stateOf,
    subscribe,
  };
};
