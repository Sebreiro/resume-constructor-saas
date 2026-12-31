import { afterEach, expect, test, vi } from "vitest";
import { render } from "vitest-browser-react";
import { ApiHttpError, ApiNetworkError, ApiTimeoutError, ApiValidationError } from "@/api";
import type { ApiFieldError, ProblemCode } from "@/api";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import { FormMessage } from "@/shared/ui";
import type { AccountPage } from "./form-texts";
import { useFormRequest } from "./use-form-request";
import type { FormRequest, FormRequestOutcome } from "./use-form-request";

const sendingText = "Sending…";
const successText = "The e-mail is on its way.";
const failedText = "The server failed to answer. Try again.";
const rateLimitedText = "Too many attempts. Wait a few minutes and try again.";

/**
 * What a server may write into a problem and a screen must never show.
 */
const serverTexts = { title: "The account service failed.", detail: "AccountStore threw at line 87." };

const traceId = "00-form-request-trace-04";

/**
 * The four request kinds: the kind, the error of the api module that stands for it, its English text, and the trace
 * id the line under it shows, when it shows one.
 */
const requestKinds = [
  ["failed", new ApiHttpError(500, { ...serverTexts, status: 500, traceId }), failedText, traceId],
  [
    "offline",
    new ApiNetworkError(),
    "The app cannot reach the server. Check your connection and try again.",
    undefined,
  ],
  ["timed-out", new ApiTimeoutError(), "The server did not answer in time. Try again.", undefined],
  [
    "invalid-response",
    new ApiValidationError([]),
    "The server sent an answer the app cannot read. Reload the page and try again.",
    undefined,
  ],
] as const;

/**
 * Makes the error of a refused request: a problem with a code, the server's own texts and a trace id.
 *
 * @param code - The problem code.
 * @param errors - The field errors of the problem, when it has some.
 * @returns The error the api module rejects with.
 */
const refusal = (code: ProblemCode, errors?: readonly ApiFieldError[]): ApiHttpError =>
  new ApiHttpError(code === "RateLimited" ? 429 : 400, {
    ...serverTexts,
    traceId,
    code,
    ...(errors === undefined ? {} : { errors: [...errors] }),
  });

type Outcome = FormRequestOutcome<unknown> | undefined;

/**
 * What the probe writes of the hook's answer beside the form message.
 */
interface ProbeState {
  readonly isSending: boolean;
  readonly fieldErrors: FormRequest["fieldErrors"];
  readonly alertKey: number | null;
}

interface ProbeProps {
  readonly page: AccountPage;
  readonly run: () => Promise<unknown>;
  readonly successText: string | undefined;
  readonly onOutcome: (outcome: Outcome) => void;
}

/**
 * A form reduced to the hook: one button sends, one clears, and the page shows the form message and the rest of
 * what the hook answers.
 *
 * @param props - The page of the texts, the call, the success text and the receiver of each outcome.
 * @returns The two buttons, the form message and the state line.
 */
const Probe = ({ page, run, successText: doneText, onOutcome }: ProbeProps) => {
  const { send, clear, isSending, message, fieldErrors } = useFormRequest(page);
  const state: ProbeState = { isSending, fieldErrors, alertKey: message.problem?.alertKey ?? null };

  return (
    <div>
      <button
        type="button"
        onClick={() => {
          void send(run, doneText).then(onOutcome);
        }}
      >
        Send
      </button>
      <button type="button" onClick={clear}>
        Clear
      </button>
      <FormMessage {...message} />
      <p data-testid="state">{JSON.stringify(state)}</p>
    </div>
  );
};

interface ProbeOptions {
  readonly run: () => Promise<unknown>;
  readonly page?: AccountPage;
  readonly successText?: string;
}

/**
 * Renders the probe and gives a test what it reads and clicks.
 *
 * @param options - The call, and the page and the success text when the test needs them.
 * @returns The page, the outcomes so far, the two clicks, and the readers of the status element and the state line.
 */
const renderProbe = async ({ run, page = "signIn", successText: doneText }: ProbeOptions) => {
  const outcomes: Outcome[] = [];
  const screen = await render(
    <Probe page={page} run={run} successText={doneText} onOutcome={(outcome) => outcomes.push(outcome)} />,
    { wrapper: I18nProvider },
  );

  return {
    screen,
    outcomes,
    send: () => screen.getByRole("button", { name: "Send" }).click(),
    clear: () => screen.getByRole("button", { name: "Clear" }).click(),
    statusText: () => screen.container.querySelector("[role='status']")?.textContent,
    alerts: () => [...screen.container.querySelectorAll("[role='alert']")],
    state: () => JSON.parse(screen.getByTestId("state").element().textContent) as ProbeState,
  };
};

/**
 * A call a test ends when it chooses.
 *
 * @returns The call, counted, and the two ways to end it.
 */
const heldCall = () => {
  const ends: { resolve: (value: unknown) => void; reject: (error: unknown) => void }[] = [];
  const run = vi.fn(
    () =>
      new Promise<unknown>((resolve, reject) => {
        ends.push({ resolve, reject });
      }),
  );

  return {
    run,
    resolve: (value: unknown) => ends.at(-1)?.resolve(value),
    reject: (error: unknown) => ends.at(-1)?.reject(error),
  };
};

test("at rest the hook shows nothing", async () => {
  const probe = await renderProbe({ run: () => Promise.resolve() });

  expect(probe.statusText()).toBe("");
  expect(probe.alerts()).toHaveLength(0);
  expect(probe.state()).toEqual({ isSending: false, fieldErrors: {}, alertKey: null });
  expect(probe.outcomes).toEqual([]);
});

test("the status element holds the sending text while the call runs and the success text after it", async () => {
  const call = heldCall();
  const probe = await renderProbe({ run: call.run, successText });

  await probe.send();

  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(sendingText);
  expect(probe.state().isSending).toBe(true);
  expect(probe.outcomes).toEqual([]);

  call.resolve({ answer: 7 });

  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(successText);
  expect(probe.state().isSending).toBe(false);
  expect(probe.alerts()).toHaveLength(0);
  expect(probe.outcomes).toEqual([{ kind: "ok", data: { answer: 7 } }]);
});

test("a call that went well with no success text leaves the status element empty", async () => {
  const probe = await renderProbe({ run: () => Promise.resolve("done") });

  await probe.send();

  await expect.poll(() => probe.outcomes).toEqual([{ kind: "ok", data: "done" }]);
  expect(probe.statusText()).toBe("");
  expect(probe.state()).toEqual({ isSending: false, fieldErrors: {}, alertKey: null });
});

test("a failure shows a problem with a new alert key each time", async () => {
  const probe = await renderProbe({ run: () => Promise.reject(refusal("RateLimited")) });

  await probe.send();
  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(rateLimitedText);
  const [firstAlert] = probe.alerts();
  const firstKey = probe.state().alertKey;

  await probe.send();
  await expect.poll(() => probe.outcomes).toHaveLength(2);
  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(rateLimitedText);

  expect(probe.alerts()).toHaveLength(1);
  expect(probe.alerts()[0]).not.toBe(firstAlert);
  expect(firstKey).not.toBeNull();
  expect(probe.state().alertKey).not.toBe(firstKey);
  expect(probe.statusText()).toBe("");
  expect(probe.outcomes).toEqual([
    { kind: "problem", code: "RateLimited" },
    { kind: "problem", code: "RateLimited" },
  ]);
});

test("a problem the app knows shows its text with no trace id line and no text of the server", async () => {
  const probe = await renderProbe({ run: () => Promise.reject(refusal("RateLimited")) });

  await probe.send();

  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(rateLimitedText);
  await expect.element(probe.screen.getByText(traceId)).not.toBeInTheDocument();
  await expect.element(probe.screen.getByText(serverTexts.title)).not.toBeInTheDocument();
  await expect.element(probe.screen.getByText(serverTexts.detail)).not.toBeInTheDocument();
});

test("a problem code with no text of its own shows the failed text, and the outcome still names the code", async () => {
  const probe = await renderProbe({ run: () => Promise.reject(refusal("NotSignedIn")) });

  await probe.send();

  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(probe.screen.getByText(traceId)).not.toBeInTheDocument();
  expect(probe.outcomes).toEqual([{ kind: "problem", code: "NotSignedIn" }]);
});

test.for(requestKinds)(
  "the request kind %s shows its text, with the trace id line only when there is a trace id",
  async ([, error, text, shownTraceId]) => {
    const probe = await renderProbe({ run: () => Promise.reject(error) });

    await probe.send();

    await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(text);
    expect(probe.screen.container.textContent.includes("Trace ID:")).toBe(shownTraceId !== undefined);
    expect(probe.screen.container.textContent.includes(`Trace ID: ${String(shownTraceId)}`)).toBe(
      shownTraceId !== undefined,
    );
    await expect.element(probe.screen.getByText(serverTexts.detail)).not.toBeInTheDocument();
    expect(probe.outcomes).toEqual([{ kind: "failed" }]);
  },
);

test.for([
  ["an error that is not of the api module", () => Promise.reject(new Error("A password: correct horse"))],
  ["a rejection with no error", () => Promise.reject(undefined as unknown as Error)],
  [
    "a call that throws before it starts",
    () => {
      throw new TypeError("The call could not start.");
    },
  ],
] as const)("%s shows the failed text and none of its own", async ([, run]) => {
  const probe = await renderProbe({ run });

  await probe.send();

  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
  expect(probe.alerts()[0]?.textContent).toBe(failedText);
  expect(probe.outcomes).toEqual([{ kind: "failed" }]);
});

test("a new send removes the old problem", async () => {
  const call = heldCall();
  const probe = await renderProbe({ run: call.run, page: "signUp" });

  await probe.send();
  call.reject(refusal("ValidationFailed", [{ field: "email", code: "InvalidEmail" }]));
  await expect.poll(() => probe.state().fieldErrors).toEqual({ email: { code: "InvalidEmail" } });

  await probe.send();
  call.reject(refusal("RateLimited"));
  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(rateLimitedText);
  expect(probe.state().fieldErrors).toEqual({});

  await probe.send();

  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(sendingText);
  expect(probe.alerts()).toHaveLength(0);
  expect(probe.state()).toEqual({ isSending: true, fieldErrors: {}, alertKey: null });
});

test("a send while one runs starts nothing", async () => {
  const call = heldCall();
  const probe = await renderProbe({ run: call.run, successText });

  await probe.send();
  await probe.send();

  await expect.poll(() => probe.outcomes).toEqual([undefined]);
  expect(call.run).toHaveBeenCalledTimes(1);
  expect(probe.state().isSending).toBe(true);

  call.resolve(undefined);
  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(successText);
  await probe.send();

  await expect.poll(() => call.run).toHaveBeenCalledTimes(2);
});

test("field errors of the server are given by field, with no message when every field is on the page", async () => {
  const errors: readonly ApiFieldError[] = [
    { field: "password", code: "TooShort", limit: 14 },
    { field: "email", code: "Required" },
    { field: "password", code: "Invalid" },
  ];
  const probe = await renderProbe({ run: () => Promise.reject(refusal("ValidationFailed", errors)), page: "signUp" });

  await probe.send();

  await expect.poll(() => probe.outcomes).toEqual([{ kind: "fieldErrors" }]);
  expect(probe.state()).toEqual({
    isSending: false,
    fieldErrors: { password: { code: "TooShort", limit: 14 }, email: { code: "Required" } },
    alertKey: null,
  });
  expect(probe.alerts()).toHaveLength(0);
  expect(probe.statusText()).toBe("");
});

test("an error for a field the page does not have becomes the failed text", async () => {
  const errors: readonly ApiFieldError[] = [
    { field: "email", code: "InvalidEmail" },
    { field: "language", code: "Invalid" },
  ];
  const probe = await renderProbe({ run: () => Promise.reject(refusal("ValidationFailed", errors)), page: "forgot" });

  await probe.send();

  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
  expect(probe.state().fieldErrors).toEqual({ email: { code: "InvalidEmail" } });
  expect(probe.outcomes).toEqual([{ kind: "fieldErrors" }]);
});

test("a refused request with no field of the page is a failed request", async () => {
  const errors: readonly ApiFieldError[] = [{ field: "password", code: "Required" }];
  const probe = await renderProbe({ run: () => Promise.reject(refusal("ValidationFailed", errors)), page: "forgot" });

  await probe.send();

  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
  expect(probe.state().fieldErrors).toEqual({});
  expect(probe.outcomes).toEqual([{ kind: "failed" }]);
});

test("clear removes the message and the field errors", async () => {
  const errors: readonly ApiFieldError[] = [
    { field: "email", code: "InvalidEmail" },
    { field: "language", code: "Invalid" },
  ];
  const call = heldCall();
  const probe = await renderProbe({ run: call.run, page: "forgot", successText });

  await probe.send();
  call.reject(refusal("ValidationFailed", errors));
  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
  await probe.clear();

  await expect.poll(() => probe.alerts()).toHaveLength(0);
  expect(probe.state()).toEqual({ isSending: false, fieldErrors: {}, alertKey: null });

  await probe.send();
  call.resolve(undefined);
  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(successText);
  await probe.clear();

  await expect.poll(() => probe.statusText()).toBe("");
});

test("clear while a call runs keeps the sending text", async () => {
  const call = heldCall();
  const probe = await renderProbe({ run: call.run });

  await probe.send();
  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(sendingText);
  await probe.clear();

  expect(probe.statusText()).toBe(sendingText);
  expect(probe.state().isSending).toBe(true);
});

afterEach(() => {
  window.localStorage.clear();
});

test("the sending text and a problem follow the language", async () => {
  const call = heldCall();
  const probe = await renderProbe({ run: call.run });

  await probe.send();
  await setLanguage("es");
  await expect.element(probe.screen.getByRole("status")).toHaveTextContent("Enviando…");

  call.reject(new ApiHttpError(500, { status: 500, traceId }));
  await expect
    .element(probe.screen.getByRole("alert"))
    .toHaveTextContent("El servidor no pudo responder. Vuelve a intentarlo.");
  await expect.element(probe.screen.getByText(`ID de seguimiento: ${traceId}`)).toBeVisible();

  const [alert] = probe.alerts();
  await setLanguage("en");

  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
  expect(probe.alerts()[0]).toBe(alert);
});
