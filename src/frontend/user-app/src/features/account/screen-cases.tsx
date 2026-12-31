import { expect, test } from "vitest";
import { page } from "vitest/browser";
import type { Locator, LocatorSelectors } from "vitest/browser";
import {
  ApiHttpError,
  ApiNetworkError,
  ApiTimeoutError,
  ApiValidationError,
  applyAccountMock,
  sentAccountRequests,
} from "@/api";
import type { AccountCallAnswer, AccountOperationName, RequestDisplayState } from "@/api";

/**
 * For component tests only. One of the four kinds of a request that failed, as a screen test needs it.
 */
export interface RequestKindCase {
  /** The kind, as the shared mapper of the api module names it. */
  readonly kind: Exclude<RequestDisplayState["kind"], "none" | "problem">;

  /** The error of the api module that stands for the kind: what a call rejects with. */
  readonly error: Error;

  /** The call answer of `applyAccountMock` that makes a real call reject so; none for a kind the mock cannot make. */
  readonly answer: Extract<AccountCallAnswer, "failed" | "offline" | "invalid-response"> | undefined;

  /** The English text of the kind. */
  readonly text: string;

  /** The trace id the line under the text shows; there is no trace id line when absent. */
  readonly traceId: string | undefined;
}

/**
 * For component tests only. A request kind the mock worker can make, with its call answer.
 */
export type MockedRequestKindCase = RequestKindCase & {
  /** The call answer of `applyAccountMock` that makes a real call reject with the error of the row. */
  readonly answer: NonNullable<RequestKindCase["answer"]>;
};

/**
 * The problem of the failed row, as the `failed` call answer of the mock worker sends it: server text a screen
 * must never show, a trace id, and no code.
 */
const failedProblem = {
  title: "The account service failed.",
  status: 500,
  detail: "AccountStore.FindByEmailAsync threw SqliteException at line 87.",
  traceId: "00-mock-trace-01",
} as const;

const sendingText = "Sending…";

const traceIdLabel = "Trace ID:";

/**
 * Finds every text that holds the label of the trace id line. A text locator takes a string as the whole text of an
 * element, so the label is looked up as a pattern.
 */
const traceIdPattern = /Trace ID:/u;

/**
 * How long a test waits before it counts the requests that arrived, so a request that should not have been sent
 * would have reached the mock worker.
 */
const arrivalMs = 100;

/**
 * For component tests only. The one table of the four request kinds: each with the error of the api module that
 * stands for it, the call answer of the mock worker that produces it, its English text, and the trace id its line
 * shows. Only the failed kind has a trace id, the one the `failed` call answer sends, so a row reads the same
 * whether its request went through the mock worker or a test passed its error. The timed-out kind has no call
 * answer: the mock worker cannot produce it in the time of a test, so it is shown where a test owns the call.
 */
export const requestKindCases: readonly RequestKindCase[] = [
  {
    kind: "failed",
    error: new ApiHttpError(failedProblem.status, failedProblem),
    answer: "failed",
    text: "The server failed to answer. Try again.",
    traceId: failedProblem.traceId,
  },
  {
    kind: "offline",
    error: new ApiNetworkError(),
    answer: "offline",
    text: "The app cannot reach the server. Check your connection and try again.",
    traceId: undefined,
  },
  {
    kind: "timed-out",
    error: new ApiTimeoutError(),
    answer: undefined,
    text: "The server did not answer in time. Try again.",
    traceId: undefined,
  },
  {
    kind: "invalid-response",
    error: new ApiValidationError([]),
    answer: "invalid-response",
    text: "The server sent an answer the app cannot read. Reload the page and try again.",
    traceId: undefined,
  },
];

/**
 * For component tests only. The rows of {@link requestKindCases} that have a call answer, for a test whose request
 * goes through the mock worker.
 */
export const mockedRequestKindCases: readonly MockedRequestKindCase[] = requestKindCases.filter(
  (row): row is MockedRequestKindCase => row.answer !== undefined,
);

/**
 * For component tests only. Expects the problem of a request kind on the page: the text of the row in an element
 * with the role `alert`, and the trace id line exactly when the row has a trace id, with that trace id.
 *
 * @param screen - The rendered screen, or the whole page.
 * @param row - The row of the request kind.
 * @returns A promise that settles when the problem is on the page.
 */
export const expectRequestProblem = async (screen: LocatorSelectors, row: RequestKindCase): Promise<void> => {
  const traceIdLines = row.traceId === undefined ? [] : [`${traceIdLabel} ${row.traceId}`];

  await expect.element(screen.getByRole("alert").filter({ hasText: row.text })).toBeVisible();
  expect(
    screen
      .getByText(traceIdPattern)
      .elements()
      .map((line) => line.textContent),
  ).toEqual(traceIdLines);
};

/**
 * For component tests only. The parts of a screen a running request marks.
 */
export interface RunningRequestParts {
  /** The block that is busy while the request runs: the form, or the block with the button. */
  readonly block: Locator;

  /** The button that started the request. */
  readonly button: Locator;

  /** The text the status element holds while the request runs; 'Sending…' when absent. */
  readonly text?: string;
}

/**
 * For component tests only. Expects a request that runs: its text in the one element of the page with the role
 * `status` that holds it, `aria-busy` on the block, and `aria-disabled` on the button, which stays enabled for the
 * keyboard.
 *
 * @param parts - The busy block, the button, and the text when it is not 'Sending…'.
 * @returns A promise that settles when the page shows the running request.
 */
export const expectRunningRequest = async ({
  block,
  button,
  text = sendingText,
}: RunningRequestParts): Promise<void> => {
  await expect.element(page.getByRole("status").filter({ hasText: text })).toBeVisible();
  await expect.element(block).toHaveAttribute("aria-busy", "true");
  await expect.element(button).toHaveAttribute("aria-disabled", "true");
  await expect.element(button).not.toHaveAttribute("disabled");
};

/**
 * For component tests only. What the `start` of {@link RequestTestsOptions} gives back.
 */
export interface StartedRequest {
  /** The block that is busy while the request runs. */
  readonly block: Locator;

  /** The button that started the request. */
  readonly button: Locator;

  /** Submits the form again, as the first submit did. */
  readonly submitAgain: () => Promise<void>;
}

/**
 * For component tests only. What {@link requestTests} needs of a test file.
 */
export interface RequestTestsOptions {
  /** The operation of the api module the form calls. */
  readonly operation: AccountOperationName;

  /** Renders the screen, fills its form with good values and submits it. */
  readonly start: () => Promise<StartedRequest>;
}

const sentOf = (operation: AccountOperationName): number =>
  sentAccountRequests().filter((request) => request.operation === operation).length;

/**
 * For component tests only. Registers the shared tests of one form for one operation of the api module: one test
 * per request kind the mock worker can make, which expects the text of the kind and its trace id line; and the test
 * of the running request, which holds the call, expects the running request on the page, submits again, and
 * expects that the page still shows it and that the mock worker took exactly one request of the operation. A test
 * file calls it once per form, at its top level.
 *
 * @param options - The operation, and the function that renders the screen and submits its form.
 */
export const requestTests = ({ operation, start }: RequestTestsOptions): void => {
  test.for(mockedRequestKindCases)(`a ${operation} request of the kind $kind shows its text`, async (row) => {
    await applyAccountMock({ calls: { [operation]: row.answer } });

    await start();

    await expectRequestProblem(page, row);
  });

  test(`while a ${operation} request runs the page shows it, and a second submit sends nothing`, async () => {
    await applyAccountMock({ calls: { [operation]: "loading" } });

    const { block, button, submitAgain } = await start();
    await expectRunningRequest({ block, button });
    await expect.poll(() => sentOf(operation)).toBe(1);
    await submitAgain();
    await new Promise((resolve) => {
      setTimeout(resolve, arrivalMs);
    });

    await expectRunningRequest({ block, button });
    expect(sentOf(operation)).toBe(1);
  });
};
