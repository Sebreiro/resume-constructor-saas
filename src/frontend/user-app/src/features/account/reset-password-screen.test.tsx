import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { applyAccountMock, sentAccountRequests, sessionQueryOptions } from "@/api";
import type { AccountCallAnswer } from "@/api";
import { ResetPasswordScreen } from "./reset-password-screen";
import { requestTests } from "./screen-cases";
import { renderScreen } from "./screen-harness";

const accountId = "6f1c2a34-9b7e-4c1d-8a55-0e3f9d2b7c10";

const token = "CfDJ8-Kx_3aQ-9_zT0-reset_token";

const laterLink = {
  accountId: "3b8f1d6a-7c25-4e09-a4d3-6f0b9e1c5a72",
  token: "CfDJ8-Rt_6cV-1_later_reset_token",
} as const;

const pagePath = "/reset-password";

const linkAddress = `${pagePath}#id=${accountId}&token=${token}`;

/**
 * A password the browser's check accepts, with a blank at each end: a password is sent as typed.
 */
const goodPassword = " correct horse 42 ";

const texts = {
  formTitle: "Set a new password",
  fieldLabel: "New password",
  hint: "At least 12 characters.",
  showPassword: "Show password",
  submit: "Save the password",
  doneTitle: "Password changed",
  doneText: "Your new password is saved, and every device is signed out. Sign in with the new password.",
  goToSignIn: "Go to sign in",
  linkTitle: "This link does not work",
  linkText: "The link was already used, is too old, or is incomplete. Ask for a new one.",
  askNewLink: "Ask for a new link",
  required: "Enter a password.",
  tooShort: "The password needs 12 characters or more.",
  tooLong: "The password can have 128 characters at most.",
  failed: "The server failed to answer. Try again.",
  sending: "Sending…",
} as const;

/**
 * How long a test waits before it says that nothing happened, so a request or a change of view the page should not
 * have made would have shown.
 */
const settleMs = 150;

type Rendered = Awaited<ReturnType<typeof renderScreen>>;

const settle = (): Promise<void> =>
  new Promise((resolve) => {
    setTimeout(resolve, settleMs);
  });

const sentBodies = (): readonly unknown[] => sentAccountRequests().map((request) => request.body);

const sessionOf = ({ queryClient }: Rendered): unknown => queryClient.getQueryData(sessionQueryOptions().queryKey);

/**
 * Opens the page at an address and waits for its title. It expects that the fragment has left the address and that
 * the page sent no request by itself.
 *
 * @param address - The address; the address of a link when absent.
 * @returns The page, the router and the query client.
 */
const openPage = async (address: string = linkAddress): Promise<Rendered> => {
  const rendered = await renderScreen(<ResetPasswordScreen />, { path: address });

  await expect.element(rendered.screen.getByRole("heading", { level: 1 })).toBeVisible();
  await expect.poll(() => rendered.router.history.location.href).toBe(pagePath);
  expect(sentAccountRequests()).toEqual([]);

  return rendered;
};

/**
 * Opens the page with a link and gives a test the parts of the form view.
 *
 * @returns What {@link openPage} gives, the password field, the submit button and the form.
 */
const openForm = async () => {
  const rendered = await openPage();
  const { screen } = rendered;

  return {
    ...rendered,
    alerts: () => screen.getByRole("alert").elements(),
    field: screen.getByLabelText(texts.fieldLabel, { exact: true }),
    button: screen.getByRole("button", { name: texts.submit }),
    form: page.elementLocator(screen.container.querySelector("form") ?? screen.container),
  };
};

/**
 * Puts a password into the field, which takes focus, and presses Enter in it.
 *
 * @param field - The password field.
 * @param password - The password.
 * @returns A promise that settles after the key press.
 */
const submitPassword = async (field: Locator, password: string): Promise<void> => {
  await field.fill(password);
  await userEvent.keyboard("{Enter}");
};

/**
 * Opens the page with a link, types a password and submits the form. It does not wait for the answer.
 *
 * @param password - The password; a good one when absent.
 * @returns What {@link openForm} gives.
 */
const openAndSubmit = async (password: string = goodPassword) => {
  const form = await openForm();

  await submitPassword(form.field, password);

  return form;
};

/**
 * Expects one view of the page: its title as the one `h1`, with keyboard focus on it when the view took the place
 * of another.
 *
 * @param rendered - The page.
 * @param title - The title of the view.
 * @param hasFocus - Whether the title has keyboard focus.
 * @returns A promise that settles when the view is on the page.
 */
const expectView = async ({ screen }: Rendered, title: string, hasFocus: boolean): Promise<void> => {
  const heading = screen.getByRole("heading", { level: 1, name: title, exact: true });

  await expect.element(heading).toBeVisible();
  expect(screen.getByRole("heading", { level: 1 }).elements()).toHaveLength(1);
  expect(document.activeElement === heading.element()).toBe(hasFocus);
};

/**
 * Opens the page with a link and types a good password into the field, with no submit.
 *
 * @returns What {@link openForm} gives.
 */
const openTyped = async () => {
  const form = await openForm();

  await form.field.fill(goodPassword);

  return form;
};

/**
 * Opens the page with a link, submits a good password that gets the given answer, and waits for the view the
 * answer brings. The next reset call is accepted.
 *
 * @param answer - The answer of the reset call.
 * @param title - The title of the view after the answer.
 * @returns What {@link openForm} gives.
 */
const openAnswered = async (answer: AccountCallAnswer, title: string) => {
  await applyAccountMock({ calls: { resetPassword: answer } });
  const form = await openAndSubmit();

  await expectView(form, title, true);
  await applyAccountMock({ calls: { resetPassword: "ok" } });

  return form;
};

/**
 * Expects that no value of the link is where it must not be: in a text of the page, in the address, or in the
 * browser's storage.
 *
 * @param rendered - The page.
 */
const expectNoLinkValue = ({ router }: Rendered): void => {
  const places = [
    document.body.textContent,
    router.state.location.href,
    router.history.location.href,
    window.location.href,
    JSON.stringify(window.localStorage),
    JSON.stringify(window.sessionStorage),
  ];

  expect(places.filter((place) => place.includes(token) || place.includes(accountId))).toEqual([]);
};

test("with a token in the address the form view shows, and nothing is sent", async () => {
  const form = await openForm();
  const { screen, field, button } = form;

  await expectView(form, texts.formTitle, false);
  await expect.element(field).toHaveValue("");
  await expect.element(field).toHaveAccessibleDescription(texts.hint);
  await expect.element(screen.getByRole("checkbox", { name: texts.showPassword })).not.toBeChecked();
  await expect.element(button).toHaveAttribute("type", "submit");
  await expect.element(form.form).toHaveAttribute("novalidate");
  await settle();

  expect(form.alerts()).toHaveLength(0);
  expect(document.activeElement).toBe(document.body);
  expect(sentAccountRequests()).toEqual([]);
  expectNoLinkValue(form);
});

test("the field has autoComplete new-password and no maxLength", async () => {
  const { screen, field } = await openForm();

  await expect.element(field).toHaveAttribute("type", "password");
  await expect.element(field).toHaveAttribute("autocomplete", "new-password");
  await expect.element(field).not.toHaveAttribute("maxlength");

  await screen.getByRole("checkbox", { name: texts.showPassword }).click();

  await expect.element(field).toHaveAttribute("type", "text");
});

test("with no token the link view shows and nothing is sent", async () => {
  const rendered = await openPage(pagePath);
  const { screen } = rendered;

  await expectView(rendered, texts.linkTitle, false);
  await expect.element(screen.getByRole("alert")).toHaveTextContent(texts.linkText);
  expect(screen.container.querySelector("form")).toBeNull();
  await settle();
  expect(sentAccountRequests()).toEqual([]);

  await screen.getByRole("link", { name: texts.askNewLink, exact: true }).click();

  await expect.element(screen.getByText("/forgot-password", { exact: true })).toBeVisible();
});

test("a fragment with a token and no id shows the link view, and the token leaves the address", async () => {
  const rendered = await openPage(`${pagePath}#token=${token}`);

  await expectView(rendered, texts.linkTitle, false);
  expect(sentAccountRequests()).toEqual([]);
  expectNoLinkValue(rendered);
});

test.for([
  { name: "the page with no link", prepare: () => openPage(pagePath), sentBefore: 0 },
  { name: "the form with a typed password", prepare: () => openTyped(), sentBefore: 0 },
  { name: "the done view", prepare: () => openAnswered("ok", texts.doneTitle), sentBefore: 1 },
  { name: "a link the server refused", prepare: () => openAnswered("LinkInvalid", texts.linkTitle), sentBefore: 1 },
] as const)(
  "a link pasted into $name shows the empty form, which sends the id and the token of that link",
  async ({ prepare, sentBefore }) => {
    const rendered = await prepare();
    const { screen, router } = rendered;
    const field = screen.getByLabelText(texts.fieldLabel, { exact: true });

    await router.navigate({ to: ".", hash: `id=${laterLink.accountId}&token=${laterLink.token}` });

    await expect.element(field).toHaveValue("");
    await expectView(rendered, texts.formTitle, false);
    await expect.poll(() => router.history.location.href).toBe(pagePath);
    expect(screen.getByRole("alert").elements()).toHaveLength(0);
    expect(sentAccountRequests()).toHaveLength(sentBefore);
    expect(document.body.textContent).not.toContain(laterLink.token);

    await submitPassword(field, goodPassword);

    await expectView(rendered, texts.doneTitle, true);
    expect(sentBodies().at(-1)).toEqual({ ...laterLink, newPassword: goodPassword });
    expect(sentAccountRequests()).toHaveLength(sentBefore + 1);
  },
);

test.for([
  { name: "the empty field", password: "", text: texts.required },
  { name: "11 characters", password: "a".repeat(11), text: texts.tooShort },
  { name: "129 characters", password: "a".repeat(129), text: texts.tooLong },
] as const)("a failed check sends nothing and marks the field: $name", async ({ password, text }) => {
  const form = await openAndSubmit(password);
  const { screen, field } = form;

  await expect.element(screen.getByRole("alert")).toHaveTextContent(text);
  await expect.element(field).toHaveAttribute("aria-invalid", "true");
  await expect.element(field).toHaveAccessibleDescription(`${text} ${texts.hint}`);
  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveValue(password);
  await settle();

  await expectView(form, texts.formTitle, false);
  expect(sentAccountRequests()).toEqual([]);
});

test("a second Enter in the empty field shows a new alert element", async () => {
  const { screen, alerts } = await openAndSubmit("");
  await expect.element(screen.getByRole("alert")).toHaveTextContent(texts.required);
  const [firstAlert] = alerts();

  await userEvent.keyboard("{Enter}");

  await expect.poll(() => alerts()[0]).not.toBe(firstAlert);
  await expect.element(screen.getByRole("alert")).toHaveTextContent(texts.required);
  expect(sentAccountRequests()).toEqual([]);
});

test("a press on the button with an empty field moves focus to the field, whose error line is no alert", async () => {
  const { screen, field, button, alerts } = await openForm();

  await button.click();

  await expect.element(screen.getByText(texts.required, { exact: true })).toBeVisible();
  await expect.element(field).toHaveFocus();
  expect(alerts()).toHaveLength(0);
  expect(sentAccountRequests()).toEqual([]);
});

test("a change of the field removes its error line", async () => {
  const { screen, field } = await openAndSubmit("short");
  await expect.element(screen.getByRole("alert")).toHaveTextContent(texts.tooShort);

  await userEvent.keyboard("e");

  await expect.element(screen.getByText(texts.tooShort, { exact: true })).not.toBeInTheDocument();
  await expect.element(field).not.toHaveAttribute("aria-invalid");
  await expect.element(field).toHaveValue("shorte");
});

test("a good password sends one request with the id and the token of the link and the password as typed", async () => {
  await applyAccountMock({ calls: { resetPassword: "loading" } });

  await openAndSubmit();

  await expect.poll(sentBodies).toEqual([{ accountId, token, newPassword: goodPassword }]);
  expect(sentAccountRequests().map((request) => request.operation)).toEqual(["resetPassword"]);
});

requestTests({
  operation: "resetPassword",
  start: async () => {
    const { form, button } = await openAndSubmit();

    return { block: form, button, submitAgain: () => userEvent.keyboard("{Enter}") };
  },
});

test("a field error of the server stays in the form view, on the field, with the server's limit", async () => {
  await applyAccountMock({ calls: { resetPassword: [{ field: "newPassword", code: "TooShort", limit: 16 }] } });

  const form = await openAndSubmit();
  const { screen, field, alerts } = form;

  await expect.element(screen.getByRole("alert")).toHaveTextContent("The password needs 16 characters or more.");
  await expect.element(field).toHaveAttribute("aria-invalid", "true");
  await expect.element(field).toHaveFocus();
  await expect.element(field).toHaveValue(goodPassword);
  await expectView(form, texts.formTitle, false);
  expect(alerts()).toHaveLength(1);
  expect(document.body.textContent).not.toMatch(/Trace ID/u);
});

test("the server's link code shows the link view, and the title has focus", async () => {
  await applyAccountMock({ calls: { resetPassword: "LinkInvalid" } });

  const form = await openAndSubmit();
  const { screen } = form;

  await expect.element(screen.getByRole("alert")).toHaveTextContent(texts.linkText);
  await expectView(form, texts.linkTitle, true);
  await expect.element(screen.getByRole("link", { name: texts.askNewLink, exact: true })).toBeVisible();
  expect(screen.container.querySelector("form")).toBeNull();
  expect(document.body.textContent).not.toMatch(/Trace ID/u);
  expect(sentAccountRequests()).toHaveLength(1);
});

test("the form keeps the password after a failure, and the next submit sends it again", async () => {
  await applyAccountMock({ calls: { resetPassword: "failed" } });
  const form = await openAndSubmit();
  const { screen, field } = form;

  await expect.element(screen.getByRole("alert")).toHaveTextContent(texts.failed);
  await expect.element(field).toHaveValue(goodPassword);
  await expectView(form, texts.formTitle, false);

  await applyAccountMock({ calls: { resetPassword: "ok" } });
  await userEvent.keyboard("{Enter}");

  await expectView(form, texts.doneTitle, true);
  expect(sentBodies()).toEqual(Array.from({ length: 2 }, () => ({ accountId, token, newPassword: goodPassword })));
});

test("a failed check after a problem removes the problem", async () => {
  await applyAccountMock({ calls: { resetPassword: "failed" } });
  const { screen, field } = await openAndSubmit();
  await expect.element(screen.getByRole("alert")).toHaveTextContent(texts.failed);

  await submitPassword(field, "short");

  await expect.element(screen.getByRole("alert")).toHaveTextContent(texts.tooShort);
  expect(document.body.textContent).not.toContain(texts.failed);
  expect(sentAccountRequests()).toHaveLength(1);
});

test("success shows the done view when the session was asked again", async () => {
  await applyAccountMock({ session: "signed-in" });
  const form = await openForm();
  const { screen, queryClient, field } = form;
  await queryClient.query(sessionQueryOptions());
  expect(sessionOf(form)).toEqual({ state: "SignedIn", email: "ada@example.test", language: "en" });

  await submitPassword(field, goodPassword);

  await expectView(form, texts.doneTitle, true);
  await expect.element(screen.getByText(texts.doneText, { exact: true })).toBeVisible();
  expect(sessionOf(form)).toEqual({ state: "SignedOut" });
  expect(screen.container.querySelector("form")).toBeNull();
  expect(form.alerts()).toHaveLength(0);

  await screen.getByRole("link", { name: texts.goToSignIn, exact: true }).click();

  await expect.element(screen.getByText("/sign-in", { exact: true })).toBeVisible();
});

test("the done view waits for the answer of the session request", async () => {
  await applyAccountMock({ session: "loading" });
  const form = await openAndSubmit();

  await expect.poll(() => sentAccountRequests()).toHaveLength(1);
  await settle();

  await expectView(form, texts.formTitle, false);
  await expect.element(page.getByRole("status").filter({ hasText: texts.sending })).toBeVisible();
  await expect.element(form.form).toHaveAttribute("aria-busy", "true");
});

test("success shows the done view also when the session request fails", async () => {
  await applyAccountMock({ session: "signed-in" });
  const form = await openForm();
  await form.queryClient.query(sessionQueryOptions());
  await applyAccountMock({ session: "failed" });

  await submitPassword(form.field, goodPassword);

  await expectView(form, texts.doneTitle, true);
  await expect.element(form.screen.getByRole("link", { name: texts.goToSignIn, exact: true })).toBeVisible();
  expect(sessionOf(form)).toEqual({ state: "SignedOut" });
});

test.for([
  { name: "a reset that went well", answer: "ok" },
  { name: "a link the server refuses", answer: "LinkInvalid" },
  { name: "a failed request", answer: "failed" },
  { name: "a request with no connection", answer: "offline" },
  { name: "a refused password", answer: [{ field: "newPassword", code: "TooLong", limit: 128 }] },
] as const satisfies readonly { readonly name: string; readonly answer: AccountCallAnswer }[])(
  "the token is in no message and not in the address after $name",
  async ({ answer }) => {
    await applyAccountMock({ calls: { resetPassword: answer } });
    const form = await openAndSubmit();

    await expect.poll(() => sentAccountRequests()).toHaveLength(1);
    await expect.poll(() => form.screen.container.querySelector("form[aria-busy='true']")).toBeNull();
    await settle();

    expectNoLinkValue(form);
  },
);
