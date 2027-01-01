import { expect, test, vi } from "vitest";
import { render } from "vitest-browser-react";
import { ApiHttpError } from "@/api";
import type { ApiFieldError, ProblemCode } from "@/api";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import { expectRequestProblem, requestKindCases } from "@/shared/testing";
import { FormMessage } from "@/shared/ui";
import type { AccountPage } from "./form-texts";
import { useFormRequest } from "./use-form-request";
import type { FormRequestOutcome, ProgressKey, SuccessKey } from "./use-form-request";

const sendingText = "Sending…";
const successKey = "inbox.verifySent";

/**
 * The English text of {@link successKey}.
 */
const successText =
  "Done. If the address still needs verifying, a new e-mail is on its way. E-mails are sent at most once a minute.";

const failedText = "The server failed to answer. Try again.";
const rateLimitedText = "Too many attempts. Wait a few minutes and try again.";

/**
 * What a server may write into a problem and a screen must never show.
 */
const serverTexts = { title: "The account service failed.", detail: "AccountStore threw at line 87." };

const traceId = "00-form-request-trace-04";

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
  readonly alertKey: number | null;
}

interface ProbeProps {
  readonly page: AccountPage;
  readonly progressKey: ProgressKey | undefined;
  readonly run: () => Promise<unknown>;
  readonly successKey: SuccessKey | undefined;
  readonly onOutcome: (outcome: Outcome) => void;
  readonly onCheck: () => boolean;
  readonly onStart: () => void;
}

/**
 * A form reduced to the hook: one button sends, one clears, one submits, and the page shows the form message and
 * the rest of what the hook answers.
 *
 * @param props - The page of the texts, the key of the progress text when the form names one, the call, the
 * key of the success text, the receiver of each outcome, and the check and the start of a submit.
 * @returns The three buttons, the form message and the state line.
 */
const Probe = ({ page, progressKey, run, successKey: doneKey, onOutcome, onCheck, onStart }: ProbeProps) => {
  const { send, clear, submit, isSending, message } = useFormRequest(page, progressKey);
  const state: ProbeState = { isSending, alertKey: message.problem?.alertKey ?? null };

  return (
    <div>
      <button
        type="button"
        onClick={() => {
          void send(run, doneKey).then(onOutcome);
        }}
      >
        Send
      </button>
      <button type="button" onClick={clear}>
        Clear
      </button>
      <button
        type="button"
        onClick={() => {
          submit(onCheck, onStart);
        }}
      >
        Submit
      </button>
      <FormMessage {...message} />
      <p data-testid="state">{JSON.stringify(state)}</p>
    </div>
  );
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

interface ProbeOptions {
  readonly run?: () => Promise<unknown>;
  readonly page?: AccountPage;
  readonly progressKey?: ProgressKey;
  readonly successKey?: SuccessKey;
}

/**
 * Renders the probe and gives a test what it reads and clicks. Without a call of its own the probe sends a held
 * call, which the test ends through `call`.
 *
 * @param options - The call, the page, the keys of the progress text and of the success text, each when the test needs
 * it.
 * @returns The page, the held call, the outcomes so far, the two clicks, and the readers of the status element, the
 * alerts, the state line and the whole text of the page.
 */
const renderProbe = async ({ run, page = "signIn", progressKey, successKey: doneKey }: ProbeOptions = {}) => {
  const outcomes: Outcome[] = [];
  const call = heldCall();
  const check = vi.fn<() => boolean>(() => false);
  const start = vi.fn<() => void>();
  const screen = await render(
    <Probe
      page={page}
      progressKey={progressKey}
      run={run ?? call.run}
      successKey={doneKey}
      onOutcome={(outcome) => outcomes.push(outcome)}
      onCheck={check}
      onStart={start}
    />,
    { wrapper: I18nProvider },
  );

  return {
    screen,
    call,
    outcomes,
    check,
    start,
    submit: () => screen.getByRole("button", { name: "Submit" }).click(),
    send: () => screen.getByRole("button", { name: "Send" }).click(),
    clear: () => screen.getByRole("button", { name: "Clear" }).click(),
    statusText: () => screen.container.querySelector("[role='status']")?.textContent,
    alerts: () => [...screen.container.querySelectorAll("[role='alert']")],
    shownText: () => screen.container.textContent,
    state: () => JSON.parse(screen.getByTestId("state").element().textContent) as ProbeState,
  };
};

/**
 * Finds the trace id line of a refused request: the shared text with the trace id of {@link refusal}.
 *
 * @param probe - The rendered probe.
 * @returns The locator of the line.
 */
const traceIdLineOf = ({ screen }: Awaited<ReturnType<typeof renderProbe>>) =>
  screen.getByText(`Trace ID: ${traceId}`, { exact: true });

test("at rest the hook shows nothing", async () => {
  const probe = await renderProbe({ run: () => Promise.resolve() });

  expect(probe.statusText()).toBe("");
  expect(probe.alerts()).toHaveLength(0);
  expect(probe.state()).toEqual({ isSending: false, alertKey: null });
  expect(probe.outcomes).toEqual([]);
});

test("the status element holds the sending text while the call runs and the success text after it", async () => {
  const probe = await renderProbe({ successKey });

  await probe.send();

  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(sendingText);
  expect(probe.state().isSending).toBe(true);
  expect(probe.outcomes).toEqual([]);

  probe.call.resolve({ answer: 7 });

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
  expect(probe.state()).toEqual({ isSending: false, alertKey: null });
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
  expect(probe.alerts()[0]?.textContent).toBe(rateLimitedText);
  expect(probe.shownText()).not.toContain(traceId);
  expect(probe.shownText()).not.toContain("Trace ID");
});

test("a problem code with no text of its own shows the failed text and the trace id line", async () => {
  const probe = await renderProbe({ run: () => Promise.reject(refusal("NotSignedIn")) });

  await probe.send();

  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(traceIdLineOf(probe)).toBeVisible();
  expect(probe.alerts()[0]?.textContent).toBe(failedText);
  expect(probe.shownText()).not.toContain(serverTexts.title);
  expect(probe.shownText()).not.toContain(serverTexts.detail);
  expect(probe.outcomes).toEqual([{ kind: "problem", code: "NotSignedIn" }]);
});

test("a problem code with no text of its own and no trace id shows the failed text alone", async () => {
  const error = new ApiHttpError(401, { ...serverTexts, code: "NotSignedIn" });
  const probe = await renderProbe({ run: () => Promise.reject(error) });

  await probe.send();

  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
  expect(probe.shownText()).not.toContain("Trace ID");
  expect(probe.outcomes).toEqual([{ kind: "problem", code: "NotSignedIn" }]);
});

test.for(requestKindCases)(
  "the request kind $kind shows its text, with the trace id line only when there is a trace id",
  async (row) => {
    const probe = await renderProbe({ run: () => Promise.reject(row.error) });

    await probe.send();

    await expectRequestProblem(probe.screen, row);
    expect(probe.alerts()[0]?.textContent).toBe(row.text);
    expect(probe.outcomes).toEqual([{ kind: "failed" }]);
  },
);

test("a failed request shows no text of the server", async () => {
  const error = new ApiHttpError(500, { ...serverTexts, status: 500, traceId });
  const probe = await renderProbe({ run: () => Promise.reject(error) });

  await probe.send();

  await expect.element(probe.screen.getByText(`Trace ID: ${traceId}`)).toBeVisible();
  expect(probe.shownText()).not.toContain(serverTexts.title);
  expect(probe.shownText()).not.toContain(serverTexts.detail);
  expect(probe.shownText()).not.toContain("AccountStore");
});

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
  const probe = await renderProbe({ page: "signUp" });

  await probe.send();
  probe.call.reject(refusal("ValidationFailed", [{ field: "email", code: "InvalidEmail" }]));
  await expect
    .poll(() => probe.outcomes)
    .toEqual([{ kind: "fieldErrors", errors: { email: { code: "InvalidEmail" } }, traceId }]);

  await probe.send();
  probe.call.reject(refusal("RateLimited"));
  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(rateLimitedText);
  expect(probe.outcomes.at(-1)).toEqual({ kind: "problem", code: "RateLimited" });

  await probe.send();

  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(sendingText);
  expect(probe.alerts()).toHaveLength(0);
  expect(probe.state()).toEqual({ isSending: true, alertKey: null });
});

test("a send while one runs starts nothing", async () => {
  const probe = await renderProbe({ successKey });

  await probe.send();
  await probe.send();

  await expect.poll(() => probe.outcomes).toEqual([undefined]);
  expect(probe.call.run).toHaveBeenCalledTimes(1);
  expect(probe.state().isSending).toBe(true);

  probe.call.resolve(undefined);
  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(successText);
  await probe.send();

  await expect.poll(() => probe.call.run).toHaveBeenCalledTimes(2);
});

test("field errors of the server are in the outcome, with no message when every field is on the page", async () => {
  const errors: readonly ApiFieldError[] = [
    { field: "password", code: "TooShort", limit: 14 },
    { field: "email", code: "Required" },
    { field: "password", code: "Invalid" },
  ];
  const probe = await renderProbe({ run: () => Promise.reject(refusal("ValidationFailed", errors)), page: "signUp" });

  await probe.send();

  await expect
    .poll(() => probe.outcomes)
    .toEqual([
      {
        kind: "fieldErrors",
        errors: { password: { code: "TooShort", limit: 14 }, email: { code: "Required" } },
        traceId,
      },
    ]);
  expect(probe.state()).toEqual({ isSending: false, alertKey: null });
  expect(probe.alerts()).toHaveLength(0);
  expect(probe.statusText()).toBe("");
});

/**
 * The refused requests the forgot page, whose one field is the e-mail field, has no field for: each with the field
 * errors of the answer and the outcome of the call.
 */
const refusedCases: readonly {
  readonly name: string;
  readonly errors: readonly ApiFieldError[];
  readonly outcome: Outcome;
}[] = [
  {
    name: "an error for a field the page does not have",
    errors: [
      { field: "email", code: "InvalidEmail" },
      { field: "language", code: "Invalid" },
    ],
    outcome: { kind: "fieldErrors", errors: { email: { code: "InvalidEmail" } }, traceId },
  },
  { name: "no field of the page", errors: [{ field: "password", code: "Required" }], outcome: { kind: "failed" } },
  { name: "no field error at all", errors: [], outcome: { kind: "failed" } },
];

test.for(refusedCases)(
  "a refused request with $name shows the failed text with the trace id line",
  async ({ errors, outcome }) => {
    const probe = await renderProbe({ run: () => Promise.reject(refusal("ValidationFailed", errors)), page: "forgot" });

    await probe.send();

    await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
    await expect.element(traceIdLineOf(probe)).toBeVisible();
    expect(probe.outcomes).toEqual([outcome]);
  },
);

test("clear removes the message", async () => {
  const errors: readonly ApiFieldError[] = [
    { field: "email", code: "InvalidEmail" },
    { field: "language", code: "Invalid" },
  ];
  const probe = await renderProbe({ page: "forgot", successKey });

  await probe.send();
  probe.call.reject(refusal("ValidationFailed", errors));
  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(traceIdLineOf(probe)).toBeVisible();
  await probe.clear();

  await expect.poll(() => probe.alerts()).toHaveLength(0);
  expect(probe.shownText()).not.toContain(traceId);
  expect(probe.state()).toEqual({ isSending: false, alertKey: null });

  await probe.send();
  probe.call.resolve(undefined);
  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(successText);
  await probe.clear();

  await expect.poll(() => probe.statusText()).toBe("");
});

test("a submit with a passed check starts the request and leaves the message", async () => {
  const probe = await renderProbe({ run: () => Promise.reject(refusal("RateLimited")) });
  await probe.send();
  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(rateLimitedText);

  await probe.submit();

  expect(probe.check).toHaveBeenCalledTimes(1);
  expect(probe.start).toHaveBeenCalledTimes(1);
  expect(probe.alerts()).toHaveLength(1);
});

test("a submit with a failed check removes the message and starts nothing", async () => {
  const probe = await renderProbe({ run: () => Promise.reject(refusal("RateLimited")) });
  probe.check.mockReturnValue(true);
  await probe.send();
  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(rateLimitedText);

  await probe.submit();

  await expect.poll(() => probe.alerts()).toHaveLength(0);
  expect(probe.check).toHaveBeenCalledTimes(1);
  expect(probe.start).not.toHaveBeenCalled();
});

test("a submit while a call runs checks nothing and starts nothing", async () => {
  const probe = await renderProbe();
  probe.check.mockReturnValue(true);
  await probe.send();
  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(sendingText);

  await probe.submit();

  expect(probe.check).not.toHaveBeenCalled();
  expect(probe.start).not.toHaveBeenCalled();
  expect(probe.statusText()).toBe(sendingText);
});

test("clear while a call runs keeps the sending text", async () => {
  const probe = await renderProbe();

  await probe.send();
  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(sendingText);
  await probe.clear();

  expect(probe.statusText()).toBe(sendingText);
  expect(probe.state().isSending).toBe(true);
});

test("the sending text and a problem follow the language", async () => {
  const probe = await renderProbe();

  await probe.send();
  await setLanguage("es");
  await expect.element(probe.screen.getByRole("status")).toHaveTextContent("Enviando…");

  probe.call.reject(new ApiHttpError(500, { status: 500, traceId }));
  await expect
    .element(probe.screen.getByRole("alert"))
    .toHaveTextContent("El servidor no pudo responder. Vuelve a intentarlo.");
  await expect.element(probe.screen.getByText(`ID de seguimiento: ${traceId}`)).toBeVisible();

  const [alert] = probe.alerts();
  await setLanguage("en");

  await expect.element(probe.screen.getByRole("alert")).toHaveTextContent(failedText);
  expect(probe.alerts()[0]).toBe(alert);
});

test("the success text follows the language", async () => {
  const spanish =
    "Listo. Si el correo aún no está verificado, un nuevo mensaje va en camino. " +
    "Se envía como máximo un mensaje por minuto.";
  const probe = await renderProbe({ run: () => Promise.resolve(), successKey });
  await probe.send();
  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(successText);

  await setLanguage("es");

  await expect.poll(() => probe.statusText()).toBe(spanish);
});

test("a form that names a progress text of its own shows it while its call runs", async () => {
  const probe = await renderProbe({ progressKey: "google.opening", successKey });

  await probe.send();

  await expect.element(probe.screen.getByRole("status")).toHaveTextContent("Opening Google…");
  expect(probe.statusText()).toBe("Opening Google…");
  expect(probe.state().isSending).toBe(true);

  await probe.clear();

  expect(probe.statusText()).toBe("Opening Google…");

  probe.call.resolve(undefined);

  await expect.element(probe.screen.getByRole("status")).toHaveTextContent(successText);
});

test("a progress text of the form's own follows the language", async () => {
  const probe = await renderProbe({ progressKey: "google.opening" });

  await probe.send();
  await setLanguage("es");

  await expect.element(probe.screen.getByRole("status")).toHaveTextContent("Abriendo Google…");

  await setLanguage("en");

  await expect.element(probe.screen.getByRole("status")).toHaveTextContent("Opening Google…");
});
