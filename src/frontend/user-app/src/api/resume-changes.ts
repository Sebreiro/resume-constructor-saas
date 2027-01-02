import {
  atRest,
  isUnderWay,
  takenAlong,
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
 * The states of all resumes, and who is told of a new one. Of a resume at rest nothing is kept but the mark of a drop,
 * so after the data of a user was dropped no change of that user is left.
 */
const createStates = () => {
  const states = new Map<string, ResumeChangeState>();
  const listeners = new Set<() => void>();
  const stateOf = (resumeId: string): ResumeChangeState => states.get(resumeId) ?? atRest;
  const putAll = (resumeIds: readonly string[], step: (state: ResumeChangeState) => ResumeChangeState): void => {
    const changed = resumeIds.filter((resumeId) => {
      const before = stateOf(resumeId);
      const state = step(before);
      if (state === atRest) {
        states.delete(resumeId);
      } else {
        states.set(resumeId, state);
      }
      return state !== before;
    });
    if (changed.length > 0) {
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
  return { states, stateOf, putAll, subscribe };
};

/**
 * The readers of the open pages, by the id of their resume. A page that leaves takes back its own reader only, so the
 * one of a page that opened after it stays.
 */
const createReaders = () => {
  const readers = new Map<string, () => Promise<unknown>>();
  const attach = (resumeId: string, read: () => Promise<unknown>): (() => void) => {
    readers.set(resumeId, read);
    return () => {
      if (readers.get(resumeId) === read) {
        readers.delete(resumeId);
      }
    };
  };
  return { readers, attach };
};

/**
 * Waits for a call and answers how it ended.
 *
 * @param call - The call.
 * @returns The error in an object of its own, because an error may be anything; nothing when the call went well.
 */
const failureOf = async (call: () => Promise<void>): Promise<{ readonly error: unknown } | undefined> => {
  try {
    await call();
    return undefined;
  } catch (error) {
    return { error };
  }
};

/**
 * The state after an error, of the read of the page or of the change that was sent. Without an open page nobody can
 * read, so a refusal is the end at once.
 *
 * @param state - The state before the error.
 * @param error - The reason.
 * @param isRefusal - Whether the change that was sent can never be stored.
 * @param hasPage - Whether a page of the resume is open.
 * @returns The state after it.
 */
const afterError = (
  state: ResumeChangeState,
  error: unknown,
  isRefusal: boolean,
  hasPage: boolean,
): ResumeChangeState => {
  if (state.needsRead) {
    return withReadFailed(state, error);
  }
  if (!isRefusal) {
    return withFailure(state, error);
  }
  return hasPage ? withRefusal(error) : withReadAgain(withRefusal(error));
};

/**
 * Makes the part of the queue that sends. Each resume has at most one run at a time, which takes its changes one after
 * another until none waits. A run is known by a token of its own. `end` takes the token away, and from then on a run
 * that still waits for an answer stores nothing, tells nobody and sends nothing.
 *
 * @param options - How a change is sent and its answer stored.
 * @param store - The states, and the readers of the open pages.
 * @returns The functions that start and end the run of a resume.
 */
const createRuns = <Answer>(
  { send, accept, isRefusal, onLost }: ResumeChangesOptions<Answer>,
  { stateOf, putAll }: ReturnType<typeof createStates>,
  readers: ReadonlyMap<string, () => Promise<unknown>>,
) => {
  const runs = new Map<string, symbol>();

  const takeTurn = async (resumeId: string, isCurrent: () => boolean): Promise<void> => {
    const {
      needsRead,
      waiting: [change],
    } = stateOf(resumeId);
    const failure = await failureOf(async () => {
      if (needsRead) {
        await readers.get(resumeId)?.();
      } else if (change !== undefined) {
        const answer = await send(resumeId, change);
        if (isCurrent()) {
          accept(answer);
        }
      }
    });
    if (!isCurrent()) {
      return;
    }
    if (failure === undefined) {
      putAll([resumeId], needsRead ? withReadAgain : withAnswer);
      return;
    }
    const { error } = failure;
    putAll([resumeId], (state) => afterError(state, error, isRefusal(error), readers.has(resumeId)));
    onLost(error);
  };

  const run = async (resumeId: string, token: symbol): Promise<void> => {
    const isCurrent = (): boolean => runs.get(resumeId) === token;
    await Promise.resolve();
    while (isCurrent() && isUnderWay(stateOf(resumeId))) {
      await takeTurn(resumeId, isCurrent);
    }
    if (isCurrent()) {
      runs.delete(resumeId);
    }
  };

  return {
    start: (resumeId: string): void => {
      if (isUnderWay(stateOf(resumeId)) && !runs.has(resumeId)) {
        const token = Symbol(resumeId);
        runs.set(resumeId, token);
        void run(resumeId, token);
      }
    },
    end: (resumeId: string): void => {
      runs.delete(resumeId);
    },
  };
};

/**
 * Makes a queue that sends the changes of one resume one after another, in the order of the presses, and those of two
 * resumes side by side. It lives outside the page, so it goes on when a page is left, and ends with `dropAll` when its
 * user is gone. The phases and what leads from one to another stand at {@link ResumeChangePhase}.
 *
 * A change is in the state when `press` returns, and its request starts after that, in a microtask. Nothing is sent
 * again by itself, whatever the error was.
 *
 * A caller that waits with `subscribe` and `stateOf` meets three endings: stored (`rest`), not stored (`failed` or
 * `refused`) and dropped (`rest` with `isDropped`). `drop` and `dropAll` tell the listeners too, once every state is
 * new, so nobody waits for an answer that no longer counts.
 *
 * @param options - How a change is sent and its answer stored.
 * @returns The queue.
 */
export const createResumeChanges = <Answer>(options: ResumeChangesOptions<Answer>): ResumeChanges => {
  const store = createStates();
  const { readers, attach } = createReaders();
  const runs = createRuns(options, store, readers);
  const { states, stateOf, putAll, subscribe } = store;

  const dropEach = (resumeIds: readonly string[]): void => {
    resumeIds.forEach(runs.end);
    putAll(resumeIds, withDrop);
  };

  return {
    press: (resumeId, changes) => {
      const hasTakenAlong = changes.length > 0 && takenAlong(stateOf(resumeId), changes).length > 0;
      putAll([resumeId], (state) => withPress(state, changes));
      runs.start(resumeId);
      return hasTakenAlong;
    },
    tryAgain: (resumeId) => {
      putAll([resumeId], withRetry);
      runs.start(resumeId);
    },
    close: (resumeId) => {
      putAll([resumeId], withClosed);
    },
    attach,
    drop: (resumeId) => {
      dropEach([resumeId]);
    },
    dropAll: () => {
      dropEach([...states.keys()]);
    },
    hasUnsaved: () => [...states.values()].some(({ waiting, failed }) => waiting.length > 0 || failed.length > 0),
    stateOf,
    subscribe,
  };
};
