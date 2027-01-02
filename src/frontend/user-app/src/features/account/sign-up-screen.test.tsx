import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyAccountMock, sentAccountRequests } from "@/api";
import type { AccountCallAnswer } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { documentVersions } from "@/shared/legal";
import { expectRunningRequest, mockedRequestKindCases, renderScreen, requestTests } from "@/shared/testing";
import { SignUpForm } from "./sign-up-form";
import { SignUpScreen } from "./sign-up-screen";

/**
 * The English texts of the page that the tests look for.
 */
const texts = {
  title: "Create your account",
  emailLabel: "E-mail address",
  passwordLabel: "Password",
  showLabel: "Show password",
  hint: "At least 12 characters.",
  consent: "I accept the Terms of Service and the Privacy Policy. Both open in a new tab.",
  submit: "Create account",
  emailRequired: "Enter your e-mail address.",
  emailInvalid: "Enter a valid e-mail address, such as name@example.com.",
  passwordRequired: "Enter a password.",
  consentRequired: "Accept the terms and the privacy policy to create an account.",
  failed: "The server failed to answer. Try again.",
  inboxTitle: "Check your inbox",
  sendAgain: "Send the e-mail again",
  otherAddress: "Use another address",
  verifySent:
    "Done. If the address still needs verifying, a new e-mail is on its way. E-mails are sent at most once a minute.",
} as const;

/**
 * The Spanish texts a test looks for after it switched the language.
 */
const spanish = {
  title: "Crea tu cuenta",
  submit: "Crear cuenta",
  inboxTitle: "Revisa tu bandeja de entrada",
} as const;

/**
 * Values the browser's checks and the mocked server accept.
 */
const good = { email: "ada@example.test", password: "correct horse battery" } as const;

const documentsChangedText =
  "The terms or the privacy policy changed while this page was open. " +
  "Reload the page, read them again and create your account.";

const narrowWidth = 320;

/**
 * How long a test waits before it counts the requests, so a request that should not have been sent would have
 * reached the mock worker.
 */
const arrivalMs = 100;

type Screen = Awaited<ReturnType<typeof renderScreen>>["screen"];

const inboxText = (email: string): string => `We sent an e-mail to ${email}. Open the link in it to continue.`;

/**
 * Finds the parts of the sign-up form on a rendered page.
 *
 * @param screen - The rendered page.
 * @returns The two fields, the two checkboxes, the button, the alerts, the form, and the status element of the
 * form, which is the one status element of the page while the page shows no form.
 */
const partsOf = (screen: Screen) => {
  const form = () => page.elementLocator(screen.container.querySelector("form") ?? screen.container);

  return {
    email: screen.getByRole("textbox", { name: texts.emailLabel, exact: true }),
    password: screen.getByLabelText(texts.passwordLabel, { exact: true }),
    showPassword: screen.getByRole("checkbox", { name: texts.showLabel, exact: true }),
    consent: screen.getByRole("checkbox", { name: texts.consent, exact: true }),
    button: screen.getByRole("button", { name: texts.submit, exact: true }),
    status: () => form().getByRole("status"),
    alert: screen.getByRole("alert"),
    form,
  };
};

type Parts = ReturnType<typeof partsOf>;

/**
 * Renders the sign-up page.
 *
 * @returns The page, the router and the parts of the form.
 */
const renderSignUp = async () => {
  const { screen, router } = await renderScreen(<SignUpScreen />, { path: "/sign-up" });

  return { screen, router, ...partsOf(screen) };
};

/**
 * Fills the form.
 *
 * @param parts - The fields and the consent box.
 * @param values - The values a test sets itself; good values and a ticked box when it sets none.
 * @returns A promise that settles when the form is filled.
 */
const fill = async (
  parts: Pick<Parts, "email" | "password" | "consent">,
  values: { readonly email?: string; readonly password?: string; readonly tick?: boolean } = {},
): Promise<void> => {
  const { email, password, tick } = { ...good, tick: true, ...values };

  await parts.email.fill(email);
  await parts.password.fill(password);
  if (tick) {
    await parts.consent.click();
  }
};

/**
 * Renders the page, fills its form with good values and presses the submit button. It does not wait for the answer.
 *
 * @returns The page and its parts, the busy block, and the function that submits again with Enter in a field.
 */
const startSignUp = async () => {
  const parts = await renderSignUp();

  await fill(parts);
  await parts.button.click();

  return {
    ...parts,
    block: parts.form(),
    submitAgain: async (): Promise<void> => {
      await parts.password.click();
      await userEvent.keyboard("{Enter}");
    },
  };
};

/**
 * Sets the answer of the sign-up call, then sends a good form.
 *
 * @param answer - What the mocked server answers.
 * @returns What {@link startSignUp} returns.
 */
const startSignUpWith = async (answer: AccountCallAnswer) => {
  await applyAccountMock({ calls: { signUp: answer } });

  return startSignUp();
};

/**
 * Waits until a request that should not have been sent would have arrived, and expects that none did.
 *
 * @returns A promise that settles after the wait.
 */
const expectNothingSent = async (): Promise<void> => {
  await new Promise((resolve) => {
    setTimeout(resolve, arrivalMs);
  });

  expect(sentAccountRequests()).toEqual([]);
};

/**
 * Expects that the form still holds the good values a test typed, and that no text of the page shows the password.
 *
 * @param parts - The page and the parts of the form.
 * @returns A promise that settles when the values are checked.
 */
const expectTypedKept = async ({ screen, email, password, consent }: Parts & { readonly screen: Screen }) => {
  await expect.element(email).toHaveValue(good.email);
  await expect.element(password).toHaveValue(good.password);
  await expect.element(consent).toBeChecked();
  expect(screen.container.textContent).not.toContain(good.password);
};

test("first paint: empty fields, the box not ticked, no error line, an empty message, focus not moved", async () => {
  const { email, password, showPassword, consent, button, status, alert, form } = await renderSignUp();

  await expect.element(email).toHaveValue("");
  await expect.element(email).toHaveAttribute("autocomplete", "username");
  await expect.element(password).toHaveValue("");
  await expect.element(password).toHaveAttribute("type", "password");
  await expect.element(password).toHaveAttribute("autocomplete", "new-password");
  await expect.element(password).toHaveAccessibleDescription(texts.hint);
  await expect.element(password).toBeRequired();
  await expect.element(password).not.toHaveAttribute("maxlength");
  await expect.element(consent).not.toBeChecked();
  await expect.element(showPassword).not.toBeChecked();
  await expect.element(button).toHaveAttribute("type", "submit");
  await expect.element(form()).toHaveAttribute("novalidate");
  await expect.element(form()).toHaveAttribute("aria-busy", "false");
  expect(form().element().querySelectorAll("[aria-invalid]")).toHaveLength(0);
  expect(status().element().textContent).toBe("");
  expect(alert.elements()).toHaveLength(0);
  expect(document.activeElement).toBe(document.body);
  expect(sentAccountRequests()).toEqual([]);
});

test("a submit of the empty form sends nothing and marks three fields, with focus on the e-mail field", async () => {
  const { screen, email, password, consent, button, alert } = await renderSignUp();

  await button.click();

  await expect.element(email).toHaveAccessibleDescription(texts.emailRequired);
  await expect.element(password).toHaveAccessibleDescription(`${texts.passwordRequired} ${texts.hint}`);
  await expect.element(consent).toHaveAccessibleDescription(texts.consentRequired);
  await expect.element(screen.getByText(texts.consentRequired, { exact: true })).toBeVisible();
  await expect.element(email).toHaveFocus();
  expect(screen.container.querySelectorAll("[aria-invalid='true']")).toHaveLength(3);
  expect(alert.elements()).toHaveLength(0);
  await expectNothingSent();
});

test("a submit without the tick sends nothing and shows the consent error, with focus on the checkbox", async () => {
  const parts = await renderSignUp();
  const { screen, consent, button } = parts;

  await fill(parts, { tick: false });
  await button.click();

  await expect.element(consent).toHaveAccessibleDescription(texts.consentRequired);
  await expect.element(consent).toHaveFocus();
  await expect.element(consent).not.toBeChecked();
  expect(screen.container.querySelectorAll("[aria-invalid='true']")).toHaveLength(1);
  await expectNothingSent();
});

test.for([
  { length: 11, text: "The password needs 12 characters or more." },
  { length: 129, text: "The password can have 128 characters at most." },
] as const)("a password of $length characters shows its length text and sends nothing", async ({ length, text }) => {
  const parts = await renderSignUp();
  const typed = "p".repeat(length);

  await fill(parts, { password: typed });
  await parts.button.click();

  await expect.element(parts.password).toHaveAccessibleDescription(`${text} ${texts.hint}`);
  await expect.element(parts.password).toHaveFocus();
  await expect.element(parts.password).toHaveValue(typed);
  await expectNothingSent();
});

test("an error line leaves when its field changes, and the others stay", async () => {
  const { screen, email, password, consent, button } = await renderSignUp();
  const invalidCount = (): number => screen.container.querySelectorAll("[aria-invalid='true']").length;

  await button.click();
  await expect.poll(invalidCount).toBe(3);
  await userEvent.keyboard("a");

  await expect.element(email).not.toHaveAttribute("aria-invalid");
  await expect.element(password).toHaveAccessibleDescription(`${texts.passwordRequired} ${texts.hint}`);
  await expect.element(consent).toHaveAccessibleDescription(texts.consentRequired);
  expect(screen.container.textContent).not.toContain(texts.emailRequired);

  await consent.click();

  await expect.element(consent).not.toHaveAttribute("aria-invalid");
  expect(screen.container.textContent).not.toContain(texts.consentRequired);
  expect(invalidCount()).toBe(1);
});

test.for([
  {
    name: "the e-mail field of the empty form",
    field: "email",
    text: texts.emailRequired,
    prepare: (): Promise<void> => Promise.resolve(),
  },
  {
    name: "the consent box that is not ticked, under two good fields",
    field: "consent",
    text: texts.consentRequired,
    prepare: (parts: Pick<Parts, "email" | "password" | "consent">) => fill(parts, { tick: false }),
  },
] as const)(
  "a failed submit with focus already on the first failed field shows an alert, and a second one a new alert: $name",
  async ({ field, text, prepare }) => {
    const parts = await renderSignUp();
    const { alert } = parts;
    await prepare(parts);

    parts[field].element().focus();
    await userEvent.keyboard("{Enter}");
    await expect.element(alert).toHaveTextContent(text);
    const [firstAlert] = alert.elements();
    await userEvent.keyboard("{Enter}");

    await expect.poll(() => firstAlert?.isConnected).toBe(false);
    await expect.element(alert).toHaveTextContent(text);
    await expect.element(parts[field]).toHaveFocus();
    await expect.element(parts[field]).toHaveAccessibleDescription(text);
    expect(alert.elements()).toHaveLength(1);
    await expectNothingSent();
  },
);

test("a good form sends one request: the trimmed address, the password as typed, the rest of the body", async () => {
  const onSent = vi.fn<(email: string) => void>();
  const typed = "  a password with blanks  ";
  const { screen } = await renderScreen(
    <SignUpForm initialAddress={`  ${good.email} \t`} initialConsent onSent={onSent} />,
    { path: "/sign-up" },
  );
  const { password, button, consent } = partsOf(screen);

  await expect.element(consent).toBeChecked();
  await password.fill(typed);
  await button.click();

  await expect.poll(() => onSent.mock.calls).toEqual([[good.email]]);
  expect(sentAccountRequests()).toEqual([
    {
      operation: "signUp",
      body: {
        email: good.email,
        password: typed,
        acceptsDocuments: true,
        termsVersion: documentVersions.terms,
        privacyVersion: documentVersions.privacy,
        language: "en",
      },
    },
  ]);
});

test("the Spanish interface sends the language es", async () => {
  const parts = await renderSignUp();
  const { screen } = parts;

  await fill(parts);
  await setLanguage("es");
  await screen.getByRole("button", { name: spanish.submit, exact: true }).click();

  await expect.element(screen.getByRole("heading", { level: 1, name: spanish.inboxTitle, exact: true })).toBeVisible();
  expect(sentAccountRequests().map(({ body }) => body)).toEqual([expect.objectContaining({ language: "es" })]);
});

requestTests({ operation: "signUp", start: startSignUp });

test("while the request runs the fields stay editable", async () => {
  const { email, password, consent, block, button } = await startSignUpWith("loading");
  const other = { email: "grace@example.test", password: "another long password" } as const;

  await expectRunningRequest({ block, button });
  await expect.poll(sentAccountRequests).toHaveLength(1);
  await email.fill(other.email);
  await password.fill(other.password);
  await consent.click();

  await expect.element(email).toHaveValue(other.email);
  await expect.element(password).toHaveValue(other.password);
  await expect.element(consent).not.toBeChecked();
  await expectRunningRequest({ block, button });
  expect(sentAccountRequests()).toHaveLength(1);
});

test("success shows the inbox view with the address, and the title has focus", async () => {
  const { screen, alert } = await startSignUp();

  await expect.element(screen.getByRole("heading", { level: 1, name: texts.inboxTitle, exact: true })).toHaveFocus();
  await expect.element(screen.getByText(inboxText(good.email), { exact: true })).toBeVisible();
  expect(screen.getByRole("heading", { level: 1 }).elements()).toHaveLength(1);
  expect(screen.container.querySelector("form")).toBeNull();
  expect(alert.elements()).toHaveLength(0);
  expect(screen.container.textContent).not.toContain(good.password);
});

test("the result of a sign-up is the same for every address", async () => {
  const pages: string[] = [];

  for (const email of [good.email, "someone-with-an-account@example.test"]) {
    const parts = await renderSignUp();
    await fill(parts, { email });
    await parts.button.click();
    await expect.element(parts.screen.getByText(inboxText(email), { exact: true })).toBeVisible();
    pages.push(parts.screen.container.textContent.replace(email, "the address"));
    await parts.screen.unmount();
  }

  expect(pages[0]).toContain("the address");
  expect(pages[1]).toBe(pages[0]);
});

test("field errors of the server show on their fields with the server's limit, and focus is on the first", async () => {
  const parts = await startSignUpWith([
    { field: "password", code: "TooShort", limit: 16 },
    { field: "email", code: "InvalidEmail" },
  ]);
  const { screen, email, password, consent, status, alert } = parts;

  await expect.element(email).toHaveAccessibleDescription(texts.emailInvalid);
  await expect.element(password).toHaveAccessibleDescription(`The password needs 16 characters or more. ${texts.hint}`);
  await expect.element(email).toHaveFocus();
  await expect.element(consent).not.toHaveAttribute("aria-invalid");
  await expectTypedKept(parts);
  expect(alert.elements()).toHaveLength(0);
  expect(status().element().textContent).toBe("");
  expect(screen.container.textContent).not.toContain("Trace ID");
});

test("a field error of the server on the field that has focus is an alert", async () => {
  await applyAccountMock({ calls: { signUp: [{ field: "password", code: "TooLong", limit: 64 }] } });
  const parts = await renderSignUp();
  const { password, alert } = parts;

  await fill(parts);
  await password.click();
  await userEvent.keyboard("{Enter}");

  await expect.element(alert).toHaveTextContent("The password can have 64 characters at most.");
  await expect.element(password).toHaveFocus();
  await expect.element(password).toHaveAttribute("aria-invalid", "true");
  expect(alert.elements()).toHaveLength(1);
});

test("a field error for a field the form does not have shows the failed text in the form message", async () => {
  const parts = await startSignUpWith([{ field: "newPassword", code: "Required" }]);
  const { screen, alert } = parts;

  await expect.element(alert).toHaveTextContent(texts.failed);
  await expectTypedKept(parts);
  expect(screen.container.querySelectorAll("[aria-invalid='true']")).toHaveLength(0);
  expect(screen.container.textContent).toContain("Trace ID: 00-mock-trace-02");
});

test.for([
  {
    code: "DocumentsChanged",
    text: documentsChangedText,
  },
  { code: "RateLimited", text: "Too many attempts. Wait a few minutes and try again." },
] as const)("the problem $code shows its text with no trace id line", async ({ code, text }) => {
  const parts = await startSignUpWith(code);
  const { screen, button, status, alert, form } = parts;

  await expect.element(alert).toHaveTextContent(text);
  await expect.element(form()).toHaveAttribute("aria-busy", "false");
  await expect.element(button).toHaveAttribute("aria-disabled", "false");
  await expect.element(button).toHaveFocus();
  await expectTypedKept(parts);
  expect(alert.elements()).toHaveLength(1);
  expect(status().element().textContent).toBe("");
  expect(screen.container.textContent).not.toContain("Trace ID");
  expect(screen.container.textContent).not.toContain("00-mock-trace-02");
});

test.for(mockedRequestKindCases)(
  "after a request of the kind $kind the fields keep what was typed",
  async ({ answer }) => {
    const parts = await startSignUpWith(answer);

    await expect.element(parts.alert).toBeVisible();
    await expectTypedKept(parts);
    await expect.element(parts.form()).toHaveAttribute("aria-busy", "false");
  },
);

test("the consent sentence has two links that open in a new tab, and a click on one ticks no box", async () => {
  onTestFinished(() => {
    window.history.replaceState(null, "", window.location.pathname + window.location.search);
  });
  const { screen, consent } = await renderSignUp();
  const terms = screen.getByRole("link", { name: "Terms of Service", exact: true });
  const privacy = screen.getByRole("link", { name: "Privacy Policy", exact: true });

  await expect.element(terms).toHaveAttribute("href", "/terms");
  await expect.element(privacy).toHaveAttribute("href", "/privacy");
  for (const link of [terms, privacy]) {
    await expect.element(link).toHaveAttribute("target", "_blank");
    await expect.element(link).toHaveAttribute("rel", "noopener noreferrer");
    link.element().removeAttribute("target");
    link.element().setAttribute("href", "#a-document-link-was-followed");
    await link.click();
  }

  expect(window.location.hash).toBe("#a-document-link-was-followed");
  await expect.element(consent).not.toBeChecked();
});

test("'Show password' makes the password readable and hides it again", async () => {
  const { password, showPassword } = await renderSignUp();

  await password.fill(good.password);
  await showPassword.click();

  await expect.element(password).toHaveAttribute("type", "text");
  await expect.element(password).toHaveValue(good.password);

  await showPassword.click();

  await expect.element(password).toHaveAttribute("type", "password");
  await expect.element(password).toHaveValue(good.password);
});

test("in the inbox view, 'Send the e-mail again' asks for the verification e-mail for that address", async () => {
  const { screen, status } = await startSignUp();

  await screen.getByRole("button", { name: texts.sendAgain, exact: true }).click();

  await expect.poll(() => status().element().textContent).toBe(texts.verifySent);
  expect(sentAccountRequests().map(({ operation }) => operation)).toEqual(["signUp", "resendVerification"]);
  expect(sentAccountRequests()[1]?.body).toEqual({ email: good.email });
});

test("'Use another address' brings the form back with the address kept and the password empty", async () => {
  const { screen, email, password, consent, status, alert } = await startSignUp();

  await screen.getByRole("button", { name: texts.otherAddress, exact: true }).click();

  await expect.element(screen.getByRole("heading", { level: 1, name: texts.title, exact: true })).toHaveFocus();
  await expect.element(email).toHaveValue(good.email);
  await expect.element(password).toHaveValue("");
  await expect.element(consent).toBeChecked();
  expect(status().element().textContent).toBe("");
  expect(alert.elements()).toHaveLength(0);
  expect(sentAccountRequests()).toHaveLength(1);
});

test("the line under the form links to the sign-in page", async () => {
  const { screen, router } = await renderSignUp();
  const link = screen.getByRole("link", { name: "Sign in", exact: true });

  await expect.element(screen.getByText(/Already have an account\?/u)).toBeVisible();
  await expect.element(link).toHaveAttribute("href", "/sign-in");
  await expect.element(link).not.toHaveAttribute("target");
  await link.click();

  await expect.element(screen.getByText("/sign-in", { exact: true })).toBeVisible();
  expect(router.state.location.pathname).toBe("/sign-in");
});

test("at a width of 320 px, in both languages, the page has no horizontal scroll bar", async () => {
  await page.viewport(narrowWidth, 700);
  onTestFinished(async () => {
    await page.viewport(414, 896);
  });
  const { screen, button, form } = await renderSignUp();

  await button.click();
  for (const [language, title] of [
    ["en", texts.title],
    ["es", spanish.title],
  ] as const) {
    await setLanguage(language);
    await expect.element(screen.getByRole("heading", { level: 1, name: title, exact: true })).toBeVisible();

    expect(screen.container.querySelectorAll("[aria-invalid='true']")).toHaveLength(3);
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(narrowWidth);
    expect(form().element().getBoundingClientRect().right).toBeLessThanOrEqual(narrowWidth);
  }
});
