import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import type { ReactNode } from "react";
import { expect, test, vi } from "vitest";
import { render, renderHook } from "vitest-browser-react";
import { page, userEvent } from "vitest/browser";
import { ApiHttpError, applyAccountMock, sentAccountRequests, toRequestDisplayState, useForgotPassword } from "@/api";
import type { ApiFieldError, ProblemCode } from "@/api";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import {
  expectRequestProblem,
  expectRunningRequest,
  mockedRequestKindCases,
  requestKindCases,
  requestTests,
} from "@/shared/testing";
import { renderScreen } from "@/shared/testing";
import { Button, PrimaryButton } from "@/shared/ui";
import { EmailField } from "./email-field";
import { EmailRequestForm } from "./email-request-form";
import type { EmailRequestFormProps } from "./email-request-form";

const fieldLabel = "E-mail address";
const submitLabel = "Send the link";
const successKey = "inbox.verifySent";

/**
 * The English text of {@link successKey}.
 */
const successText =
  "Done. If the address still needs verifying, a new e-mail is on its way. E-mails are sent at most once a minute.";

const requiredText = "Enter your e-mail address.";
const invalidText = "Enter a valid e-mail address, such as name@example.com.";
const rateLimitedText = "Too many attempts. Wait a few minutes and try again.";
const address = "ada@example.test";

/**
 * Makes the error of a refused request: a problem with a code and a trace id.
 *
 * @param code - The problem code.
 * @param errors - The field errors of the problem, when it has some.
 * @returns The error the api module rejects with.
 */
const refusal = (code: ProblemCode, errors: readonly ApiFieldError[] = []): ApiHttpError =>
  new ApiHttpError(400, { traceId: "00-email-form-trace-05", code, errors: [...errors] });

/**
 * Renders the form of the forgot-password page with a call of the test, and gives a test its parts.
 *
 * @param props - The props a test sets itself; a call that goes well when it sets none.
 * @returns The page, the call, the field, the button, the form, and the readers of the status element and the alerts.
 */
const renderForm = async (props: Partial<EmailRequestFormProps> = {}) => {
  const request = vi.fn<EmailRequestFormProps["request"]>(() => Promise.resolve());
  const screen = await render(
    <EmailRequestForm page="forgot" submitLabel={submitLabel} buttonKind="primary" request={request} {...props} />,
    { wrapper: I18nProvider },
  );
  const formElement = screen.container.querySelector("form") ?? screen.container;

  return {
    screen,
    request,
    field: screen.getByRole("textbox", { name: fieldLabel }),
    button: screen.getByRole("button", { name: props.submitLabel ?? submitLabel }),
    form: page.elementLocator(formElement),
    statusText: () => screen.container.querySelector("[role='status']")?.textContent,
    alerts: () => [...screen.container.querySelectorAll("[role='alert']")],
  };
};

/**
 * Types a text into the field and presses Enter in it.
 *
 * @param field - The e-mail field.
 * @param text - The text to type; the field is left as it is when the text is empty.
 * @returns A promise that settles after the key press.
 */
const enter = async (field: Awaited<ReturnType<typeof renderForm>>["field"], text = ""): Promise<void> => {
  await field.click();
  await userEvent.keyboard(text === "" ? "{Enter}" : `${text}{Enter}`);
};

/**
 * Renders the form and presses Enter in its empty field, which shows the error line of the field as an alert.
 *
 * @returns The parts of the form, as {@link renderForm} gives them.
 */
const renderWithEmptyEnter = async () => {
  const form = await renderForm();

  await enter(form.field);
  await expect.element(form.screen.getByRole("alert")).toHaveTextContent(requiredText);

  return form;
};

/**
 * A call that never ends, counted.
 *
 * @returns The call.
 */
const heldRequest = () => vi.fn<EmailRequestFormProps["request"]>(() => new Promise(() => undefined));

test.for(["username", "email"] as const)(
  "the e-mail field carries the attributes of the UI contract, with autoComplete %s",
  async (autoComplete) => {
    const screen = await render(<EmailField label={fieldLabel} autoComplete={autoComplete} />);
    const field = screen.getByRole("textbox", { name: fieldLabel });

    await expect.element(field).toHaveAttribute("type", "email");
    await expect.element(field).toHaveAttribute("inputmode", "email");
    await expect.element(field).toHaveAttribute("autocapitalize", "none");
    await expect.element(field).toHaveAttribute("spellcheck", "false");
    await expect.element(field).toHaveAttribute("autocomplete", autoComplete);
    await expect.element(field).toBeRequired();
  },
);

test("the e-mail field takes what a text field takes", async () => {
  const screen = await render(
    <EmailField label={fieldLabel} autoComplete="email" error={invalidText} errorAlertKey={1} defaultValue="ada" />,
  );
  const field = screen.getByRole("textbox", { name: fieldLabel });

  await expect.element(field).toHaveValue("ada");
  await expect.element(field).toHaveAttribute("aria-invalid", "true");
  await expect.element(screen.getByRole("alert")).toHaveTextContent(invalidText);
  await expect.element(field).toHaveAttribute("type", "email");
});

test("first paint: one empty e-mail field, the button, an empty form message, and focus not moved", async () => {
  const { screen, field, button, form, statusText, alerts } = await renderForm();

  await expect.element(field).toHaveValue("");
  await expect.element(field).toHaveAttribute("autocomplete", "email");
  await expect.element(field).not.toHaveAttribute("aria-invalid");
  await expect.element(button).toHaveAttribute("type", "submit");
  await expect.element(form).toHaveAttribute("novalidate");
  await expect.element(form).toHaveAttribute("aria-busy", "false");
  await expect.element(button).toHaveAttribute("aria-disabled", "false");
  expect(screen.getByRole("textbox").elements()).toHaveLength(1);
  expect(screen.getByRole("button").elements()).toHaveLength(1);
  expect(statusText()).toBe("");
  expect(alerts()).toHaveLength(0);
  expect(document.activeElement).toBe(document.body);
});

test("the given address fills the field", async () => {
  const { field, request, alerts } = await renderForm({ initialAddress: address });

  await expect.element(field).toHaveValue(address);
  expect(alerts()).toHaveLength(0);
  expect(request).not.toHaveBeenCalled();
});

test("Enter in the empty field sends nothing, keeps focus there and shows the error line as an alert", async () => {
  const { field, request, alerts } = await renderWithEmptyEnter();

  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveAttribute("aria-invalid", "true");
  await expect.element(field).toHaveAccessibleDescription(requiredText);
  expect(alerts()).toHaveLength(1);
  expect(request).not.toHaveBeenCalled();
});

test("a second Enter shows a new alert element", async () => {
  const { screen, request, alerts } = await renderWithEmptyEnter();
  const [firstAlert] = alerts();
  await userEvent.keyboard("{Enter}");

  await expect.poll(() => alerts()[0]).not.toBe(firstAlert);
  await expect.element(screen.getByRole("alert")).toHaveTextContent(requiredText);
  expect(alerts()).toHaveLength(1);
  expect(request).not.toHaveBeenCalled();
});

test("a press on the button with an empty field moves focus to the field, whose error line is no alert", async () => {
  const { screen, field, button, request, alerts } = await renderForm();

  await button.click();

  await expect.element(screen.getByText(requiredText)).toBeVisible();
  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveAccessibleDescription(requiredText);
  expect(alerts()).toHaveLength(0);
  expect(request).not.toHaveBeenCalled();
});

test.for(["ada", "ada@example", "ada lovelace@example.test"] as const)(
  "the malformed address '%s' shows the invalid text and sends nothing",
  async (text) => {
    const { screen, field, request } = await renderForm();

    await enter(field, text);

    await expect.element(screen.getByRole("alert")).toHaveTextContent(invalidText);
    await expect.element(field).toHaveValue(text);
    expect(request).not.toHaveBeenCalled();
  },
);

test("an address of blanks only is an empty field", async () => {
  const { screen, field, request } = await renderForm({ initialAddress: "  \t " });

  await enter(field);

  await expect.element(screen.getByRole("alert")).toHaveTextContent(requiredText);
  expect(request).not.toHaveBeenCalled();
});

test("a change of the field removes its error line", async () => {
  const { screen, field } = await renderForm();

  await enter(field, "ada");
  await expect.element(screen.getByRole("alert")).toHaveTextContent(invalidText);
  await userEvent.keyboard("@");

  await expect.element(screen.getByText(invalidText)).not.toBeInTheDocument();
  await expect.element(field).not.toHaveAttribute("aria-invalid");
});

test("a good address starts one call with the address it was typed as", async () => {
  const request = heldRequest();
  const { field, alerts } = await renderForm({ request });

  await enter(field, address);

  await expect.poll(() => request.mock.calls).toEqual([[address]]);
  await expect.element(field).toHaveValue(address);
  expect(alerts()).toHaveLength(0);
});

test("the call gets the address without the blanks around it", async () => {
  const request = heldRequest();
  const { field } = await renderForm({ request, initialAddress: `  ${address} \t` });

  await enter(field);

  await expect.poll(() => request.mock.calls).toEqual([[address]]);
});

test("the success text, when one is given, is written into the status element", async () => {
  const onSent = vi.fn<(email: string) => void>();
  const { screen, field, alerts } = await renderForm({ successKey, onSent, initialAddress: ` ${address} ` });

  await enter(field);

  await expect.element(screen.getByRole("status")).toHaveTextContent(successText);
  expect(onSent.mock.calls).toEqual([[address]]);
  expect(alerts()).toHaveLength(0);
});

test("without a success text the status element stays empty, and onSent is still called", async () => {
  const onSent = vi.fn<(email: string) => void>();
  const { field, form, statusText } = await renderForm({ onSent });

  await enter(field, address);

  await expect.poll(() => onSent.mock.calls).toEqual([[address]]);
  await expect.element(form).toHaveAttribute("aria-busy", "false");
  expect(statusText()).toBe("");
});

test("onSent is not called for a call that went wrong", async () => {
  const onSent = vi.fn<(email: string) => void>();
  const request = vi.fn<EmailRequestFormProps["request"]>(() => Promise.reject(refusal("RateLimited")));
  const { screen, field } = await renderForm({ request, onSent, successKey });

  await enter(field, address);

  await expect.element(screen.getByRole("alert")).toHaveTextContent(rateLimitedText);
  await expect.element(screen.getByText(/Trace ID/)).not.toBeInTheDocument();
  await expect.element(field).toHaveValue(address);
  expect(onSent).not.toHaveBeenCalled();
});

test("a field error of the server shows on the field, as an alert while focus is in the field", async () => {
  const errors: readonly ApiFieldError[] = [{ field: "email", code: "InvalidEmail" }];
  const request = vi.fn<EmailRequestFormProps["request"]>(() => Promise.reject(refusal("ValidationFailed", errors)));
  const { screen, field, alerts } = await renderForm({ request });

  await enter(field, address);

  await expect.element(screen.getByRole("alert")).toHaveTextContent(invalidText);
  await expect.element(field).toHaveAttribute("aria-invalid", "true");
  await expect.element(field).toHaveAccessibleDescription(invalidText);
  await expect.element(field).toHaveFocus();
  expect(alerts()).toHaveLength(1);
});

test("a field error of the server after a press on the button moves focus to the field", async () => {
  const errors: readonly ApiFieldError[] = [{ field: "email", code: "InvalidEmail" }];
  const request = vi.fn<EmailRequestFormProps["request"]>(() => Promise.reject(refusal("ValidationFailed", errors)));
  const { field, button, alerts } = await renderForm({ request, initialAddress: address });

  await button.click();

  await expect.element(field).toHaveAccessibleDescription(invalidText);
  await expect.element(field).toHaveFocus();
  expect(alerts()).toHaveLength(0);
  expect(request).toHaveBeenCalledTimes(1);
});

test("a failed check after a problem removes the problem", async () => {
  const request = vi.fn<EmailRequestFormProps["request"]>(() => Promise.reject(refusal("RateLimited")));
  const { screen, field } = await renderForm({ request });

  await enter(field, address);
  await expect.element(screen.getByRole("alert")).toHaveTextContent(rateLimitedText);
  await field.fill("ada");
  await userEvent.keyboard("{Enter}");

  await expect.element(screen.getByRole("alert")).toHaveTextContent(invalidText);
  await expect.element(screen.getByText(rateLimitedText)).not.toBeInTheDocument();
  expect(request).toHaveBeenCalledTimes(1);
});

test("the button is the primary one or the tonal one, as asked", async () => {
  const references = await render(
    <>
      <PrimaryButton>primary</PrimaryButton>
      <Button variant="tonal">tonal</Button>
    </>,
  );
  const classOf = (name: string) => references.getByRole("button", { name }).element().getAttribute("class");
  const primary = await renderForm();
  const tonal = await renderForm({ buttonKind: "tonal", submitLabel: "Send the e-mail again" });

  expect(classOf("primary")).not.toBe(classOf("tonal"));
  expect(primary.button.element().getAttribute("class")).toContain(classOf("primary"));
  expect(tonal.button.element().getAttribute("class")).toContain(classOf("tonal"));
  expect(tonal.button.element().getAttribute("class")).not.toContain(classOf("primary"));
});

test("while the request runs the form shows it, and a second Enter or press starts nothing", async () => {
  const request = heldRequest();
  const { field, button, form } = await renderForm({ request });

  await enter(field, address);
  await expectRunningRequest({ block: form, button });
  await userEvent.keyboard("{Enter}");
  await button.click({ force: true });

  await expectRunningRequest({ block: form, button });
  expect(request).toHaveBeenCalledTimes(1);
});

test("while the request runs the field stays editable, and a submit of a bad value shows nothing", async () => {
  const request = heldRequest();
  const { field, button, form, alerts } = await renderForm({ request });

  await enter(field, address);
  await expectRunningRequest({ block: form, button });
  await field.fill("ada");
  await userEvent.keyboard("{Enter}");

  await expect.element(field).toHaveValue("ada");
  await expectRunningRequest({ block: form, button });
  expect(alerts()).toHaveLength(0);
  expect(request).toHaveBeenCalledTimes(1);
});

test.for(requestKindCases)("the request kind $kind shows its text in the form message", async (row) => {
  const request = vi.fn<EmailRequestFormProps["request"]>(() => Promise.reject(row.error));
  const { screen, field, form } = await renderForm({ request, successKey });

  await enter(field, address);

  await expectRequestProblem(screen, row);
  await expect.element(form).toHaveAttribute("aria-busy", "false");
  await expect.element(field).toHaveValue(address);
});

test("the texts of the form follow the language", async () => {
  const { screen } = await renderWithEmptyEnter();

  await setLanguage("es");

  await expect.element(screen.getByRole("alert")).toHaveTextContent("Escribe tu correo electrónico.");
  await expect.element(screen.getByRole("textbox", { name: "Correo electrónico" })).toHaveFocus();
});

test("the request kinds are the four of the shared mapper, each with the error that stands for it", () => {
  expect(requestKindCases.map((row) => row.kind)).toEqual(["failed", "offline", "timed-out", "invalid-response"]);
  expect(requestKindCases.map((row) => toRequestDisplayState(row.error).kind)).toEqual(
    requestKindCases.map((row) => row.kind),
  );
  expect(requestKindCases.filter((row) => row.traceId !== undefined).map((row) => row.kind)).toEqual(["failed"]);
});

test("the rows that have a mock are failed, offline and invalid response", () => {
  expect(mockedRequestKindCases.map((row) => row.answer)).toEqual(["failed", "offline", "invalid-response"]);
  expect(mockedRequestKindCases.map((row) => row.kind)).toEqual(["failed", "offline", "invalid-response"]);
  expect(requestKindCases.filter((row) => row.answer === undefined).map((row) => row.kind)).toEqual(["timed-out"]);
});

test.for(mockedRequestKindCases)(
  "the call answer of the kind $kind makes a real call reject with the error of its row",
  async (row) => {
    const client = new QueryClient();
    const { result } = await renderHook(useForgotPassword, {
      wrapper: ({ children }: { readonly children: ReactNode }) => (
        <QueryClientProvider client={client}>{children}</QueryClientProvider>
      ),
    });
    await applyAccountMock({ calls: { forgotPassword: row.answer } });

    const rejection: unknown = await result.current
      .mutateAsync({ data: { email: address } })
      .catch((error: unknown) => error);

    expect(rejection).toBeInstanceOf(row.error.constructor);
    expect(toRequestDisplayState(rejection)).toEqual(toRequestDisplayState(row.error));
    expect(toRequestDisplayState(rejection)).toEqual(
      row.traceId === undefined ? { kind: row.kind } : { kind: row.kind, traceId: row.traceId },
    );
  },
);

/**
 * The forgot-password form as a page builds it: the shared form with the real call of the api module.
 *
 * @returns The form.
 */
const ForgotForm = () => {
  const { mutateAsync } = useForgotPassword();

  return (
    <EmailRequestForm
      page="forgot"
      submitLabel={submitLabel}
      buttonKind="primary"
      request={(email) => mutateAsync({ data: { email } })}
    />
  );
};

/**
 * Renders the form with the real call inside the harness, types a good address and presses Enter.
 *
 * @returns The form, the button, and the second Enter.
 */
const startForgot = async () => {
  const { screen } = await renderScreen(<ForgotForm />, { path: "/forgot-password" });
  const field = screen.getByRole("textbox", { name: fieldLabel });

  await enter(field, address);

  return {
    block: page.elementLocator(screen.container.querySelector("form") ?? screen.container),
    button: screen.getByRole("button", { name: submitLabel }),
    submitAgain: () => enter(field),
  };
};

requestTests({ operation: "forgotPassword", start: startForgot });

test("the real call of the form sends the trimmed address", async () => {
  await startForgot();

  await expect.poll(() => sentAccountRequests()).toEqual([{ operation: "forgotPassword", body: { email: address } }]);
});
