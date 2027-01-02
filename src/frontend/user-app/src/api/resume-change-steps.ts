/**
 * The name of a fixed section of a resume, as the contract writes it.
 */
export type ResumeChangeSection =
  "Summaries" | "WorkExperience" | "Education" | "Skills" | "Languages" | "Projects" | "Certifications";

/**
 * One change of a resume, as one request carries it. It names a state or a whole order and never a step from what was
 * there, so sending it twice stores the same as sending it once.
 */
export type ResumeChange =
  | { readonly kind: "shown"; readonly isShown: boolean; readonly itemIds: readonly string[] }
  | { readonly kind: "itemOrder"; readonly itemIds: readonly string[] }
  | {
      readonly kind: "sectionOrder";
      readonly sections: readonly ({ readonly section: ResumeChangeSection } | { readonly itemId: string })[];
    };

/**
 * What the queue of one resume does now.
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
  /** Why the last changes went back. */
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
 * A press. Its changes wait behind the ones that are there, and the changes that failed come back before them.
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
        waiting: [...state.waiting, ...state.failed, ...changes],
        failed: [],
        phase: isUnderWay(state) ? state.phase : "sending",
        error: undefined,
      };

/**
 * The answer to the change that was sent: that change is stored, and the next one is the first.
 *
 * @param state - The state before the answer.
 * @returns The state without the change; at rest when none waits.
 */
export const withAnswer = (state: ResumeChangeState): ResumeChangeState => {
  const waiting = state.waiting.slice(1);
  return waiting.length === 0 ? atRest : { ...state, waiting };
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
 * "Try again": what went back waits again, in its order.
 *
 * @param state - The state before it.
 * @returns The state with the changes; the same one when nothing failed.
 */
export const withRetry = (state: ResumeChangeState): ResumeChangeState =>
  state.phase === "failed"
    ? { ...state, waiting: state.failed, failed: [], phase: "retrying", error: undefined }
    : state;

/** A stub. */
export const withRefusal = (error: unknown): ResumeChangeState => ({ ...atRest, error });
/** A stub. */
export const withReadAgain = (state: ResumeChangeState): ResumeChangeState => state;
/** A stub. */
export const withReadFailed = (state: ResumeChangeState, error: unknown): ResumeChangeState => ({ ...state, error });
/** A stub. */
export const withClosed = (state: ResumeChangeState): ResumeChangeState => state;
/** A stub. */
export const withDrop = (state: ResumeChangeState): ResumeChangeState => state;
