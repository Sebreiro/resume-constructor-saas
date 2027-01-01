import type { QueryClient } from "@tanstack/react-query";
import { expect, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyAccountMock, sentAccountRequests, sessionQueryOptions } from "@/api";
import type { AccountCallAnswer, ApiFieldError } from "@/api";
import { expectRunningRequest, requestTests } from "./screen-cases";
import { renderScreen } from "./screen-harness";
import { SignInScreen } from "./sign-in-screen";

const emailLabel = "E-mail address";
const passwordLabel = "Password";
const showLabel = "Show password";
const submitLabel = "Sign in";
const sendAgainLabel = "Send the e-mail again";
const forgotLabel = "Forgot your password?";
const signUpLabel = "Sign up";
const signUpLine = "No account yet? Sign up";
const orWord = "or";

const emailRequiredText = "Enter your e-mail address.";
const emailInvalidText = "Enter a valid e-mail address, such as name@example.com.";
const passwordRequiredText = "Enter a password.";
const wrongText = "The e-mail address or the password is wrong. Check both and try again.";
const rateLimitedText = "Too many attempts. Wait a few minutes and try again.";
const failedText = "The server failed to answer. Try again.";
const notVerifiedText =
  "This e-mail address is not verified yet. Open the link in the e-mail we sent you, or send the e-mail again.";
const sentAgainText =
  "Done. If the address still needs verifying, a new e-mail is on its way. E-mails are sent at most once a minute.";

const cancelledText = "The Google sign-in was cancelled. Nothing was changed.";
const accountExistsText = [
  "An account with the e-mail address of this Google account already exists,",
  "and this Google account is not connected to it.",
  "Sign in with your password, or reset it, and then connect Google on the account page.",
].join(" ");

const address = "ada@example.test";
const adaPassword = "the password of Ada";

/**
 * The room the UI contract leaves between the form message, the button under it and the first link, in pixels.
 */
const gapPx = 16;

/**
 * The room the UI contract leaves between the page notice and the form, and between the title and the form of a
 * page with no notice, in pixels.
 */
const formGapPx = 24;

/**
 * How long a test waits before it counts the requests that arrived, so a request that should not have been sent
 * would have reached the mock worker.
 */
const arrivalMs = 100;

/**
 * What a test types into the two fields.
 */
interface Typed {
  /** The text of the e-mail field. */
  readonly email: string;

  /** The text of the password field. */
  readonly password: string;
}

const goodValues: Typed = { email: address, password: adaPassword };

const sessionOf = (queryClient: QueryClient): unknown => queryClient.getQueryData(sessionQueryOptions().queryKey);

const sentOf = (operation: "signIn" | "resendVerification"): readonly unknown[] =>
  sentAccountRequests()
    .filter((request) => request.operation === operation)
    .map((request) => request.body);

const waitForArrival = (): Promise<void> =>
  new Promise((resolve) => {
    setTimeout(resolve, arrivalMs);
  });

/**
 * Renders the sign-in page and gives a test its parts.
 *
 * @returns The page, the query client, the two fields, the two buttons, the form, and the readers of the status
 * element of the form, of the alerts and of the whole text of the page.
 */
const renderSignIn = async () => {
  const { screen, queryClient } = await renderScreen(<SignInScreen />, { path: "/sign-in" });
  const { container } = screen;

  return {
    screen,
    queryClient,
    email: screen.getByRole("textbox", { name: emailLabel }),
    password: screen.getByLabelText(passwordLabel, { exact: true }),
    submit: screen.getByRole("button", { name: submitLabel }),
    sendAgain: screen.getByRole("button", { name: sendAgainLabel }),
    form: page.elementLocator(container.querySelector("form") ?? container),
    statusElement: () => container.querySelector("form [role='status']"),
    alertTexts: () => [...container.querySelectorAll("[role='alert']")].map((alert) => alert.textContent),
    pageText: () => container.textContent,
  };
};

/**
 * Renders the page, fills the form and presses Enter in the password field. It does not wait for the answer.
 *
 * @param typed - What the two fields get; a good address and a password when absent.
 * @returns The parts of the page, and the three parts the shared request tests take.
 */
const signIn = async (typed: Typed = goodValues) => {
  const parts = await renderSignIn();

  await parts.email.fill(typed.email);
  await parts.password.fill(typed.password);
  await userEvent.keyboard("{Enter}");

  return {
    ...parts,
    block: parts.form,
    button: parts.submit,
    submitAgain: async (): Promise<void> => {
      await userEvent.keyboard("{Enter}");
    },
  };
};

/**
 * Signs in to the answer "address not verified" and waits for the button "Send the e-mail again".
 *
 * @param resendAnswer - What the request of the button answers; success when absent.
 * @returns The parts of the page, with the button on it.
 */
const signInUnverified = async (resendAnswer: AccountCallAnswer = "ok") => {
  await applyAccountMock({ calls: { signIn: "EmailNotVerified", resendVerification: resendAnswer } });
  const parts = await signIn();

  await expect.element(parts.sendAgain).toBeVisible();

  return parts;
};

test("first paint: two empty fields, no hint, no message, the two links, and focus not moved", async () => {
  const { screen, email, password, submit, sendAgain, form, statusElement, alertTexts } = await renderSignIn();
  const signUpLink = screen.getByRole("link", { name: signUpLabel });

  await expect.element(email).toHaveValue("");
  await expect.element(password).toHaveValue("");
  await expect.element(screen.getByRole("checkbox", { name: showLabel })).not.toBeChecked();
  await expect.element(submit).toHaveAttribute("type", "submit");
  await expect.element(form).toHaveAttribute("novalidate");
  await expect.element(form).toHaveAttribute("aria-busy", "false");
  await expect.element(screen.getByRole("link", { name: forgotLabel })).toBeVisible();
  await expect.element(signUpLink).toBeVisible();
  await expect.element(sendAgain).not.toBeInTheDocument();
  expect(signUpLink.element().parentElement?.textContent).toBe(signUpLine);
  expect(screen.getByText(/At least/u).elements()).toHaveLength(0);
  expect(statusElement()?.textContent).toBe("");
  expect(alertTexts()).toEqual([]);
  expect(document.activeElement).toBe(document.body);
});

test("the e-mail field has autoComplete username and the password field current-password", async () => {
  const { email, password } = await renderSignIn();

  await expect.element(email).toHaveAttribute("autocomplete", "username");
  await expect.element(email).toHaveAttribute("type", "email");
  await expect.element(password).toHaveAttribute("autocomplete", "current-password");
  await expect.element(password).toHaveAttribute("type", "password");
  await expect.element(password).toBeRequired();
  await expect.element(password).not.toHaveAttribute("maxlength");
});

test("a submit of the empty form sends nothing, marks both fields and moves focus to the e-mail field", async () => {
  const { email, password, submit, alertTexts } = await renderSignIn();

  await submit.click();

  await expect.element(email).toHaveAccessibleDescription(emailRequiredText);
  await expect.element(password).toHaveAccessibleDescription(passwordRequiredText);
  await expect.element(email).toHaveAttribute("aria-invalid", "true");
  await expect.element(password).toHaveAttribute("aria-invalid", "true");
  await expect.element(email).toHaveFocus();
  await waitForArrival();
  expect(alertTexts()).toEqual([]);
  expect(sentAccountRequests()).toEqual([]);
});

test("Enter in the empty e-mail field shows its error line as an alert, and a second Enter a new one", async () => {
  const { screen, email, alertTexts } = await renderSignIn();

  await email.click();
  await userEvent.keyboard("{Enter}");
  await expect.element(screen.getByRole("alert")).toHaveTextContent(emailRequiredText);
  const firstAlert = screen.getByRole("alert").element();
  await userEvent.keyboard("{Enter}");

  await expect.poll(() => screen.getByRole("alert").element()).not.toBe(firstAlert);
  await expect.element(email).toHaveFocus();
  expect(alertTexts()).toEqual([emailRequiredText]);
  expect(sentAccountRequests()).toEqual([]);
});

test("a malformed address with a password marks the e-mail field alone and sends nothing", async () => {
  const { email, password } = await signIn({ email: "ada@example", password: adaPassword });

  await expect.element(email).toHaveAccessibleDescription(emailInvalidText);
  await expect.element(email).toHaveFocus();
  await expect.element(password).not.toHaveAttribute("aria-invalid");
  await waitForArrival();
  expect(sentAccountRequests()).toEqual([]);
});

test("a good address with an empty password marks the password field alone, as an alert", async () => {
  const { screen, email, password } = await signIn({ email: address, password: "" });

  await expect.element(screen.getByRole("alert")).toHaveTextContent(passwordRequiredText);
  await expect.element(password).toHaveFocus();
  await expect.element(email).not.toHaveAttribute("aria-invalid");
  await waitForArrival();
  expect(sentAccountRequests()).toEqual([]);
});

test("a change of a field removes its error line and leaves the line of the other field", async () => {
  const { screen, email, password, submit } = await renderSignIn();

  await submit.click();
  await expect.element(email).toHaveAccessibleDescription(emailRequiredText);
  await userEvent.keyboard("a");

  await expect.element(email).not.toHaveAttribute("aria-invalid");
  await expect.element(screen.getByText(emailRequiredText)).not.toBeInTheDocument();
  await expect.element(password).toHaveAccessibleDescription(passwordRequiredText);
});

test("a password of one character is sent: the page has no length rule", async () => {
  await signIn({ email: address, password: "x" });

  await expect.poll(() => sentOf("signIn")).toEqual([{ email: address, password: "x" }]);
});

test("a good form sends one request with the trimmed address and the password as typed", async () => {
  const typedPassword = "  a password between blanks  ";
  const { email, alertTexts } = await signIn({ email: `  ${address} `, password: typedPassword });

  await expect
    .poll(() => sentAccountRequests())
    .toEqual([{ operation: "signIn", body: { email: address, password: typedPassword } }]);
  await expect.element(email).not.toHaveAttribute("aria-invalid");
  expect(alertTexts()).toEqual([]);
});

test("a long password is sent whole and never shown on the page", async () => {
  const longPassword = "a long pasted password ".repeat(20);
  await applyAccountMock({ calls: { signIn: "InvalidCredentials" } });
  const { screen, password, pageText } = await signIn({ email: address, password: longPassword });

  await expect.element(screen.getByRole("alert")).toHaveTextContent(wrongText);
  await expect.element(password).toHaveValue(longPassword);
  expect(sentOf("signIn")).toEqual([{ email: address, password: longPassword }]);
  expect(pageText()).not.toContain(longPassword);
});

requestTests({ operation: "signIn", start: signIn });

test("after a successful sign-in the session data is signed in and the page shows no success text", async () => {
  const { queryClient, form, statusElement, alertTexts } = await signIn();

  await expect
    .poll(() => sessionOf(queryClient))
    .toEqual({ state: "SignedIn", email: "ada@example.test", language: "en" });
  await expect.element(form).toHaveAttribute("aria-busy", "false");
  expect(statusElement()?.textContent).toBe("");
  expect(alertTexts()).toEqual([]);
});

test("after a successful sign-in and the leave of the page, no call of the page keeps the password", async () => {
  const { screen, queryClient } = await signIn();
  await expect.poll(() => sessionOf(queryClient)).toMatchObject({ state: "SignedIn" });

  await screen.unmount();

  await expect.poll(() => queryClient.getMutationCache().getAll()).toEqual([]);
  expect(
    JSON.stringify(
      queryClient
        .getQueryCache()
        .getAll()
        .map((query) => query.state.data),
    ),
  ).not.toContain(adaPassword);
});

test("an accepted sign-in whose session request fails shows the failed text, and the next submit works", async () => {
  await applyAccountMock({ session: "failed" });
  const { screen, queryClient, email, password, form, submit, submitAgain, alertTexts } = await signIn();

  await expect.element(screen.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(screen.getByText("Trace ID: 00-mock-trace-01", { exact: true })).toBeVisible();
  await expect.element(form).toHaveAttribute("aria-busy", "false");
  await expect.element(submit).toHaveAttribute("aria-disabled", "false");
  await expect.element(email).toHaveValue(address);
  await expect.element(password).toHaveValue(adaPassword);
  expect(alertTexts()).toEqual([failedText]);
  expect(sessionOf(queryClient)).toBeUndefined();
  expect(queryClient.getQueryState(sessionQueryOptions().queryKey)).toMatchObject({ status: "error" });

  await applyAccountMock({ session: "signed-in" });
  await submitAgain();

  await expect.poll(() => sessionOf(queryClient)).toMatchObject({ state: "SignedIn" });
  await expect.element(form).toHaveAttribute("aria-busy", "false");
  expect(alertTexts()).toEqual([]);
  expect(sentOf("signIn")).toHaveLength(2);
});

test("'wrong address or password' shows its one text, with no trace id line, and leaves the session", async () => {
  await applyAccountMock({ session: "signed-out", calls: { signIn: "InvalidCredentials" } });
  const { screen, queryClient, email, password, alertTexts } = await renderSignIn();
  await queryClient.query(sessionQueryOptions());
  await applyAccountMock({ session: "signed-in" });

  await email.fill(address);
  await password.fill("a wrong password");
  await userEvent.keyboard("{Enter}");

  await expect.element(screen.getByRole("alert")).toHaveTextContent(wrongText);
  await expect.element(email).not.toHaveAttribute("aria-invalid");
  await expect.element(password).not.toHaveAttribute("aria-invalid");
  await waitForArrival();
  expect(alertTexts()).toEqual([wrongText]);
  expect(screen.getByText(/Trace ID/u).elements()).toHaveLength(0);
  expect(sessionOf(queryClient)).toEqual({ state: "SignedOut" });
  expect(queryClient.getQueryState(sessionQueryOptions().queryKey)?.isInvalidated).toBe(false);
});

test("after a failure the fields keep what was typed", async () => {
  await applyAccountMock({ calls: { signIn: "InvalidCredentials" } });
  const { screen, email, password, form } = await signIn();

  await expect.element(screen.getByRole("alert")).toHaveTextContent(wrongText);
  await expect.element(email).toHaveValue(address);
  await expect.element(password).toHaveValue(adaPassword);
  await expect.element(form).toHaveAttribute("aria-busy", "false");
});

test.for([
  { name: "a client over the limit", answer: "RateLimited" },
  { name: "a locked account", answer: { code: "RateLimited", retryAfterSeconds: 900 } },
] as const)("'too many attempts' shows its one text, for $name", async ({ answer }) => {
  await applyAccountMock({ calls: { signIn: answer } });
  const { screen, sendAgain, alertTexts } = await signIn();

  await expect.element(screen.getByRole("alert")).toHaveTextContent(rateLimitedText);
  await expect.element(sendAgain).not.toBeInTheDocument();
  expect(alertTexts()).toEqual([rateLimitedText]);
  expect(screen.getByText(/Trace ID/u).elements()).toHaveLength(0);
});

test("a refusal the page has no text for shows the failed text, and the trace id line under the alert", async () => {
  await applyAccountMock({ calls: { signIn: "RequestHeaderMissing" } });
  const { screen, form, email, password, sendAgain, alertTexts } = await signIn();
  const line = form.getByText("Trace ID: 00-mock-trace-02", { exact: true });

  await expect.element(form.getByRole("alert")).toHaveTextContent(failedText);
  await expect.element(line).toBeVisible();
  await expect.element(sendAgain).not.toBeInTheDocument();
  await expect.element(email).not.toHaveAttribute("aria-invalid");
  await expect.element(password).not.toHaveAttribute("aria-invalid");
  const alert = form.getByRole("alert").element();

  expect(alertTexts()).toEqual([failedText]);
  expect(alert.compareDocumentPosition(line.element())).toBe(Node.DOCUMENT_POSITION_FOLLOWING);
  expect(line.element().getBoundingClientRect().top).toBeGreaterThanOrEqual(alert.getBoundingClientRect().bottom);
  expect(screen.getByText(/Trace ID/u).elements()).toHaveLength(1);
});

test("'address not verified' shows its text and the button, under the form message and above the word or", async () => {
  const { screen, sendAgain, alertTexts } = await signInUnverified();
  const messageBlock = screen.getByRole("alert").element().parentElement;
  const button = sendAgain.element();
  const word = screen.getByText(orWord, { exact: true }).element();
  const firstLink = screen.getByRole("link", { name: forgotLabel }).element();
  const follows = (later: Element, earlier: Element | null | undefined): boolean =>
    earlier !== null &&
    earlier !== undefined &&
    (earlier.compareDocumentPosition(later) & Node.DOCUMENT_POSITION_FOLLOWING) !== 0;

  expect(alertTexts()).toEqual([notVerifiedText]);
  expect(screen.getByText(/Trace ID/u).elements()).toHaveLength(0);
  expect(follows(button, messageBlock)).toBe(true);
  expect(follows(word, button)).toBe(true);
  expect(follows(firstLink, word)).toBe(true);
  expect(button.getBoundingClientRect().top - (messageBlock?.getBoundingClientRect().bottom ?? 0)).toBeCloseTo(
    gapPx,
    1,
  );
  expect(word.getBoundingClientRect().top - button.getBoundingClientRect().bottom).toBeCloseTo(gapPx, 1);
  expect(button.getAttribute("type")).toBe("button");
});

test("the button sends the address of the answered submit, and the field is not changed", async () => {
  const { email, sendAgain } = await signInUnverified();

  await sendAgain.click();

  await expect.poll(() => sentOf("resendVerification")).toEqual([{ email: address }]);
  await expect.element(email).toHaveValue(address);
  expect(sentOf("signIn")).toHaveLength(1);
});

test("the result of the button is written into the same status element, and the button keeps focus", async () => {
  const { form, sendAgain, statusElement, alertTexts } = await signInUnverified();
  const statusBefore = statusElement();

  await sendAgain.click();

  await expect.element(form.getByRole("status")).toHaveTextContent(sentAgainText);
  await expect.element(sendAgain).toHaveFocus();
  await expect.element(sendAgain).toHaveAttribute("aria-disabled", "false");
  expect(statusElement()).toBe(statusBefore);
  expect(alertTexts()).toEqual([]);
});

test("a problem of the button's request is shown in the form message, and the button stays", async () => {
  const { screen, sendAgain, alertTexts } = await signInUnverified("RateLimited");

  await sendAgain.click();

  await expect.element(screen.getByRole("alert")).toHaveTextContent(rateLimitedText);
  await expect.element(sendAgain).toHaveFocus();
  expect(alertTexts()).toEqual([rateLimitedText]);
});

test("while the button's request runs it has aria-disabled, and a second press sends nothing", async () => {
  const { form, sendAgain } = await signInUnverified("loading");

  await sendAgain.click();
  await expectRunningRequest({ block: form, button: sendAgain });
  await expect.poll(() => sentOf("resendVerification")).toHaveLength(1);
  await sendAgain.click({ force: true });
  await userEvent.keyboard("{Enter}");
  await waitForArrival();

  await expectRunningRequest({ block: form, button: sendAgain });
  await expect.element(sendAgain).toHaveFocus();
  expect(sentOf("resendVerification")).toHaveLength(1);
  expect(sentOf("signIn")).toHaveLength(1);
});

test("the button leaves when the e-mail field changes", async () => {
  const { email, sendAgain } = await signInUnverified();

  await email.click();
  await userEvent.keyboard("x");

  await expect.element(sendAgain).not.toBeInTheDocument();
  await expect.element(email).toHaveValue(`${address}x`);
});

test("the button stays when the password field changes", async () => {
  const { password, sendAgain } = await signInUnverified();

  await password.click();
  await userEvent.keyboard("x");

  await expect.element(password).toHaveValue(`${adaPassword}x`);
  await expect.element(sendAgain).toBeVisible();
});

test("the button leaves on the next submit of the form", async () => {
  const { screen, sendAgain, submitAgain } = await signInUnverified();
  await applyAccountMock({ calls: { signIn: "InvalidCredentials" } });

  await submitAgain();

  await expect.element(screen.getByRole("alert")).toHaveTextContent(wrongText);
  await expect.element(sendAgain).not.toBeInTheDocument();
  expect(sentOf("signIn")).toHaveLength(2);
});

test("field errors of the server show on their fields, and focus moves to the first of them", async () => {
  const errors: readonly ApiFieldError[] = [
    { field: "email", code: "InvalidEmail" },
    { field: "password", code: "Required" },
  ];
  await applyAccountMock({ calls: { signIn: errors } });
  const { screen, email, password, statusElement, alertTexts } = await signIn();

  await expect.element(email).toHaveAccessibleDescription(emailInvalidText);
  await expect.element(password).toHaveAccessibleDescription(passwordRequiredText);
  await expect.element(email).toHaveFocus();
  expect(alertTexts()).toEqual([]);
  expect(statusElement()?.textContent).toBe("");
  expect(screen.getByText(/Trace ID/u).elements()).toHaveLength(0);
});

test("a field error of the server on the field that has focus is an alert", async () => {
  await applyAccountMock({ calls: { signIn: [{ field: "password", code: "Required" }] } });
  const { screen, email, password } = await signIn();

  await expect.element(screen.getByRole("alert")).toHaveTextContent(passwordRequiredText);
  await expect.element(password).toHaveFocus();
  await expect.element(email).not.toHaveAttribute("aria-invalid");
});

test.for([
  { name: forgotLabel, path: "/forgot-password" },
  { name: signUpLabel, path: "/sign-up" },
] as const)("the link '$name' goes to $path", async ({ name, path }) => {
  const { screen, router } = await renderScreen(<SignInScreen />, { path: "/sign-in" });

  await screen.getByRole("link", { name }).click();

  await expect.element(screen.getByText(path, { exact: true })).toBeVisible();
  expect(router.state.location.pathname).toBe(path);
});

/**
 * Renders the sign-in page as its route renders it after a trip to Google: with the `google` value of the address
 * and the callback that removes the value.
 *
 * @param google - The value of the address; nothing for an address with no value.
 * @returns The page, the callback, the form, and the readers of the title, of the status elements and of the alerts.
 */
const renderAfterTrip = async (google: string | undefined) => {
  const onGoogleRead = vi.fn<() => void>();
  const { screen } = await renderScreen(<SignInScreen google={google} onGoogleRead={onGoogleRead} />, {
    path: "/sign-in",
  });
  const formElement = screen.container.querySelector("form") ?? screen.container;
  const textsOf = (role: string): readonly string[] =>
    screen
      .getByRole(role)
      .elements()
      .map((element) => element.textContent);

  return {
    screen,
    onGoogleRead,
    formElement,
    form: page.elementLocator(formElement),
    underTitlePx: (part: Element): number =>
      part.getBoundingClientRect().top -
      screen.getByRole("heading", { level: 1 }).element().getBoundingClientRect().bottom,
    statusTexts: () => textsOf("status"),
    alertTexts: () => textsOf("alert"),
  };
};

test("without a result of a trip the page holds no notice: the form is 24 px under the title", async () => {
  const { onGoogleRead, formElement, underTitlePx, statusTexts, alertTexts } = await renderAfterTrip(undefined);

  await waitForArrival();

  expect(statusTexts()).toEqual(["", ""]);
  expect(alertTexts()).toEqual([]);
  expect(underTitlePx(formElement)).toBeCloseTo(formGapPx, 1);
  expect(onGoogleRead).not.toHaveBeenCalled();
});

test("a refused trip is an alert outside the form, 16 px under the title and 24 px above the form", async () => {
  const { screen, onGoogleRead, formElement, underTitlePx, statusTexts } = await renderAfterTrip("account-exists");

  await expect.element(screen.getByRole("alert")).toHaveTextContent(accountExistsText);
  const alert = screen.getByRole("alert").element();

  expect(formElement.contains(alert)).toBe(false);
  expect(alert.compareDocumentPosition(formElement)).toBe(Node.DOCUMENT_POSITION_FOLLOWING);
  expect(underTitlePx(alert)).toBeCloseTo(gapPx, 1);
  expect(formElement.getBoundingClientRect().top - alert.getBoundingClientRect().bottom).toBeCloseTo(formGapPx, 1);
  expect(statusTexts()).toEqual(["", "", ""]);
  expect(screen.getByText(/Trace ID/u).elements()).toHaveLength(0);
  expect(document.activeElement).toBe(document.body);
  expect(onGoogleRead).toHaveBeenCalledOnce();
});

test("a cancelled trip is written into the status element of the notice, above the form, and is no alert", async () => {
  const { screen, formElement, statusTexts, alertTexts } = await renderAfterTrip("cancelled");
  const notice = screen.getByText(cancelledText, { exact: true });

  await expect.element(notice).toHaveAttribute("role", "status");
  await expect.element(notice).toHaveAttribute("data-tone", "progress");
  expect(formElement.contains(notice.element())).toBe(false);
  expect(statusTexts()).toEqual([cancelledText, "", ""]);
  expect(alertTexts()).toEqual([]);
});

test("a value that is no code of the page shows nothing, takes no room and is reported as read", async () => {
  const { onGoogleRead, formElement, underTitlePx, statusTexts, alertTexts } = await renderAfterTrip("connected");

  await expect.poll(() => onGoogleRead.mock.calls).toHaveLength(1);
  await waitForArrival();

  expect(statusTexts()).toEqual(["", "", ""]);
  expect(alertTexts()).toEqual([]);
  expect(underTitlePx(formElement)).toBeCloseTo(formGapPx, 1);
});

test("the notice stays while the visitor types and is refused, and the form's message is in the form", async () => {
  await applyAccountMock({ calls: { signIn: "InvalidCredentials" } });
  const { screen, form, alertTexts } = await renderAfterTrip("account-exists");
  const notice = screen.getByText(accountExistsText, { exact: true });
  await expect.element(notice).toBeVisible();
  const noticeElement = notice.element();

  await screen.getByRole("textbox", { name: emailLabel }).fill(address);
  await screen.getByLabelText(passwordLabel, { exact: true }).fill(adaPassword);
  expect(alertTexts()).toEqual([accountExistsText]);
  await userEvent.keyboard("{Enter}");

  await expect.element(form.getByRole("alert")).toHaveTextContent(wrongText);
  expect(alertTexts()).toEqual([accountExistsText, wrongText]);
  expect(noticeElement.isConnected).toBe(true);
  expect(sentOf("signIn")).toEqual([{ email: address, password: adaPassword }]);
});

test("a page that is given a value and no callback writes the text all the same", async () => {
  const { screen } = await renderScreen(<SignInScreen google="failed" />, { path: "/sign-in" });

  await expect.element(screen.getByRole("alert")).toHaveTextContent("The sign-in with Google did not work. Try again.");
});
