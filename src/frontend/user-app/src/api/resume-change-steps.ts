import type { OrderResumeItemsRequestDto } from "./generated/model/order-resume-items-request-dto.zod";
import type { OrderSectionsRequestDto } from "./generated/model/order-sections-request-dto.zod";
import type { ShowItemsRequestDto } from "./generated/model/show-items-request-dto.zod";

/**
 * The body of a request that nobody changes after it was made.
 */
type Sent<Body> = {
  readonly [Member in keyof Body]: Body[Member] extends (infer Entry)[] ? readonly Readonly<Entry>[] : Body[Member];
};

/**
 * What the request of each kind of change carries, as the contract says it. The queue reads only the ids of the items;
 * the rest it hands on.
 */
interface ResumeChangeBodies {
  readonly shown: Sent<ShowItemsRequestDto>;
  readonly itemOrder: Sent<OrderResumeItemsRequestDto>;
  readonly sectionOrder: Sent<OrderSectionsRequestDto>;
}

/**
 * One change of a resume, as one request carries it. It names a state or a whole order and never a step from what was
 * there, so sending it twice stores the same as sending it once.
 */
export type ResumeChange = {
  readonly [Kind in keyof ResumeChangeBodies]: { readonly kind: Kind } & ResumeChangeBodies[Kind];
}[keyof ResumeChangeBodies];

/**
 * What the queue of one resume does now. These events lead from one phase to another; every other one keeps it:
 *
 * - `rest`: nothing waits. A press leads to `sending`.
 * - `sending`: the first change is on its way. The last answer leads to `rest`, a failure to `failed`, a refusal to
 *   `readingAgain`, and to `refused` at once when no page of the resume is open.
 * - `retrying`: the same after "Try again", until nothing waits.
 * - `readingAgain`: the page is read after a refusal. A read that went well leads to `refused`, and to `sending` when a
 *   press came meanwhile; one that failed leads to `failed`.
 * - `failed`: what was not stored can be tried again. "Try again" leads to `retrying`, a press to `sending`. Both read
 *   the page first when `needsRead` says so, and then a retry that has nothing to send ends in `refused`.
 * - `refused`: changes were dropped because the page was out of date. "Got it" leads to `rest`, a press to `sending`.
 *
 * A drop leads from every phase to `rest`.
 */
export type ResumeChangePhase = "rest" | "sending" | "retrying" | "readingAgain" | "failed" | "refused";

/**
 * Everything the queue keeps of one resume. Each step makes a new object, and a step that changes nothing gives the
 * one it was given.
 */
export interface ResumeChangeState {
  /** The changes on top of the last answer, in the order of the presses; the first one is sent. */
  readonly waiting: readonly ResumeChange[];
  /** The changes that went back; "Try again" sends them. */
  readonly failed: readonly ResumeChange[];
  readonly phase: ResumeChangePhase;
  /**
   * Why the last changes went back. While the queue is under way it is there only when changes were refused and the
   * page was not told yet: then the last answer leads to `refused` and not to `rest`.
   */
  readonly error: unknown;
  /** Whether the page has to be read before the next change is sent. */
  readonly needsRead: boolean;
  /** Whether the changes were dropped, so the rest is no sign that they were stored. */
  readonly isDropped: boolean;
}

/**
 * The state of a resume that nothing waits for.
 */
export const atRest: ResumeChangeState = {
  waiting: [],
  failed: [],
  phase: "rest",
  error: undefined,
  needsRead: false,
  isDropped: false,
};

/**
 * Tells whether the queue has something to do: a change to send, or a page to read.
 *
 * @param state - The state of one resume.
 * @returns Whether it goes on by itself.
 */
export const isUnderWay = ({ phase }: ResumeChangeState): boolean =>
  phase === "sending" || phase === "retrying" || phase === "readingAgain";

/**
 * Takes out of a change that failed what a newer change names. One list is one set of ids, so two orders that share an
 * id are orders of the same list.
 *
 * @param older - The change that failed.
 * @param newer - The change of the press.
 * @returns What is left of it: one change, or none when it names nothing any more.
 */
const without = (older: ResumeChange, newer: ResumeChange): readonly ResumeChange[] => {
  if (older.kind !== newer.kind) {
    return [older];
  }
  if (older.kind === "sectionOrder" || newer.kind === "sectionOrder") {
    return [];
  }
  const named = new Set(newer.itemIds);
  const itemIds = older.itemIds.filter((id) => !named.has(id));
  if (itemIds.length === older.itemIds.length) {
    return [older];
  }
  return older.kind === "itemOrder" || itemIds.length === 0 ? [] : [{ ...older, itemIds }];
};

/**
 * Tells what of the failed changes a press takes along.
 *
 * @param state - The state before the press.
 * @param changes - The changes of the press.
 * @returns The failed changes without what the press names itself, in their order.
 */
export const takenAlong = ({ failed }: ResumeChangeState, changes: readonly ResumeChange[]): readonly ResumeChange[] =>
  changes.reduce((kept, newer) => kept.flatMap((older) => without(older, newer)), failed);

/**
 * A press. Its changes wait behind the ones that are there, and what it takes along of the failed ones comes back
 * before them. The changes that wait stay as they are, because the first one is on its way.
 *
 * @param state - The state before the press.
 * @param changes - The changes of the press, in their order.
 * @returns The state with them; the same one when the press holds no change.
 */
export const withPress = (state: ResumeChangeState, changes: readonly ResumeChange[]): ResumeChangeState =>
  changes.length === 0
    ? state
    : {
        ...state,
        waiting: [...state.waiting, ...takenAlong(state, changes), ...changes],
        failed: [],
        phase: isUnderWay(state) ? state.phase : "sending",
        error: isUnderWay(state) ? state.error : undefined,
        isDropped: false,
      };

/**
 * The answer to the change that was sent: that change is stored, and the next one is the first.
 *
 * @param state - The state before the answer.
 * @returns The state without the change. When none waits, it is at rest, or refused when that was not told yet.
 */
export const withAnswer = (state: ResumeChangeState): ResumeChangeState => {
  const waiting = state.waiting.slice(1);
  if (waiting.length > 0) {
    return { ...state, waiting };
  }
  return state.error === undefined ? atRest : { ...atRest, phase: "refused", error: state.error };
};

/**
 * A failure of the change that was sent: it goes back with everything behind it.
 *
 * @param state - The state before the failure.
 * @param error - The reason.
 * @returns The state in which nothing waits.
 */
export const withFailure = (state: ResumeChangeState, error: unknown): ResumeChangeState => ({
  ...state,
  waiting: [],
  failed: state.waiting,
  phase: "failed",
  error,
});

/**
 * "Try again": what went back waits again, in its order. After a read that failed the reason stays, because the page
 * still has to be told that other changes were refused.
 *
 * @param state - The state before it.
 * @returns The state with the changes; the same one when nothing failed.
 */
export const withRetry = (state: ResumeChangeState): ResumeChangeState =>
  state.phase === "failed"
    ? {
        ...state,
        waiting: state.failed,
        failed: [],
        phase: "retrying",
        error: state.needsRead ? state.error : undefined,
      }
    : state;

/**
 * A refusal of the change that was sent: it and everything behind it is dropped, whatever the state held, and the page
 * is read again.
 *
 * @param error - The refusal.
 * @returns The state that waits for the read.
 */
export const withRefusal = (error: unknown): ResumeChangeState => ({
  ...atRest,
  phase: "readingAgain",
  error,
  needsRead: true,
});

/**
 * The read of the page went well. What was pressed meanwhile is sent now.
 *
 * @param state - The state before the end of the read.
 * @returns The state that goes on with the changes that wait; refused when none does.
 */
export const withReadAgain = (state: ResumeChangeState): ResumeChangeState =>
  state.waiting.length === 0
    ? { ...atRest, phase: "refused", error: state.error }
    : { ...state, phase: state.phase === "retrying" ? "retrying" : "sending", needsRead: false };

/**
 * The read of the page failed. What waited for it goes back, and the page has to be read before the next change.
 *
 * @param state - The state before the end of the read.
 * @param error - The reason of the read.
 * @returns The state in which nothing waits.
 */
export const withReadFailed = (state: ResumeChangeState, error: unknown): ResumeChangeState => ({
  ...withFailure(state, error),
  needsRead: true,
});

/**
 * "Got it": the word of the refusal leaves.
 *
 * @param state - The state before it.
 * @returns The state at rest; the same one when nothing was refused.
 */
export const withClosed = (state: ResumeChangeState): ResumeChangeState => (state.phase === "refused" ? atRest : state);

/**
 * A drop: nothing is sent and nothing can be tried again, because the resume or the user is gone.
 *
 * @param state - The state before it.
 * @returns The state at rest with the mark that it was dropped; the same one when there was nothing to drop.
 */
export const withDrop = (state: ResumeChangeState): ResumeChangeState =>
  state.phase === "rest" ? state : { ...atRest, isDropped: true };
