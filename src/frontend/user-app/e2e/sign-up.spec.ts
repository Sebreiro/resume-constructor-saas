import type { Locator, Page } from "@playwright/test";
import {
  fillSignUpForm,
  mailSubjects,
  makeVerifiedAccount,
  newAddress,
  openMailLink,
  sendSignInForm,
  signIn,
  signUp,
  testPassword,
} from "./account.ts";
import { waitForMail } from "./caught-mail.ts";
import { expect, test } from "./fixtures.ts";

const signUpPath = "/api/account/sign-up";
const verifyEmailPath = "/verify-email";
const accountPath = "/account";

const english = {
  email: "E-mail address",
  password: "Password",
  consent: "I accept the Terms of Service and the Privacy Policy. Both open in a new tab.",
  consentError: "Accept the terms and the privacy policy to create an account.",
  submit: "Create account",
  signUpTitle: "Create your account",
  inboxTitle: "Check your inbox",
  verified: "Your e-mail address is verified. You can sign in now.",
  notVerified:
    "This e-mail address is not verified yet. Open the link in the e-mail we sent you, or send the e-mail again.",
  sendAgain: "Send the e-mail again",
  sentAgain:
    "Done. If the address still needs verifying, a new e-mail is on its way. E-mails are sent at most once a minute.",
  accountTitle: "Your account",
  draftNote: "This text is a draft. It is not the final legal text, and it will be replaced before the public launch.",
  versionLine: "Version 2026-12-draft",
} as const;

const spanish = {
  code: "es",
  languageName: "Español",
  email: "Correo electrónico",
  password: "Contraseña",
  consent: "Acepto los Términos del servicio y la Política de privacidad. Ambos se abren en una pestaña nueva.",
  submit: "Crear cuenta",
  inboxTitle: "Revisa tu bandeja de entrada",
  mailSubject: "Verifica tu correo electrónico",
  mailStart: "Abre este enlace para verificar el correo electrónico de tu cuenta de Resume Constructor:",
} as const;

const legalDocuments = [
  { name: "Terms of Service", path: "/terms" },
  { name: "Privacy Policy", path: "/privacy" },
] as const;

const inboxText = (address: string): string => `We sent an e-mail to ${address}. Open the link in it to continue.`;

const titleOf = (page: Page): Locator => page.getByRole("heading", { level: 1 });

const consentOf = (page: Page): Locator => page.getByRole("checkbox", { name: english.consent, exact: true });

const statusOf = (page: Page): Locator => page.getByRole("main").getByRole("status");

/**
 * Lists the requests of a page to the sign-up route, from now on.
 *
 * @param page - The page to listen to.
 * @returns The method of each request to the sign-up route, in order; the list grows while the page lives.
 */
const signUpRequestsOf = (page: Page): readonly string[] => {
  const methods: string[] = [];
  page.on("request", (request) => {
    if (new URL(request.url()).pathname === signUpPath) {
      methods.push(request.method());
    }
  });
  return methods;
};

test("a visitor cannot sign up without accepting the documents", async ({ page }) => {
  const address = newAddress();
  const sent = signUpRequestsOf(page);
  await fillSignUpForm(page, address);
  const submit = page.getByRole("button", { name: english.submit, exact: true });

  await submit.click();

  await expect(page.getByText(english.consentError, { exact: true })).toBeVisible();
  await expect(consentOf(page)).toBeFocused();
  await expect(consentOf(page)).not.toBeChecked();
  await expect(titleOf(page)).toHaveText(english.signUpTitle);
  expect(sent).toEqual([]);

  await consentOf(page).check();
  await submit.click();

  await expect(titleOf(page)).toHaveText(english.inboxTitle);
  expect(sent).toEqual(["POST"]);
  expect((await waitForMail(address)).subject).toBe(mailSubjects.verifyEmail);
});

test("both documents open from the sign-up form in a new tab", async ({ page }) => {
  const address = newAddress();
  await fillSignUpForm(page, address);

  for (const legalDocument of legalDocuments) {
    const opened = page.context().waitForEvent("page");
    await page.getByRole("main").getByRole("link", { name: legalDocument.name, exact: true }).click();
    const tab = await opened;

    await expect(tab).toHaveURL(legalDocument.path);
    await expect(titleOf(tab)).toHaveText(legalDocument.name);
    await expect(tab.getByRole("note")).toHaveText(english.draftNote);
    await expect(tab.getByText(english.versionLine, { exact: true })).toBeVisible();
    await tab.close();
  }

  await expect(titleOf(page)).toHaveText(english.signUpTitle);
  await expect(page.getByLabel(english.email, { exact: true })).toHaveValue(address);
  await expect(page.getByLabel(english.password, { exact: true })).toHaveValue(testPassword);
  await expect(consentOf(page)).not.toBeChecked();
});

test("a visitor signs up and is told to open the e-mail", async ({ page }) => {
  const address = newAddress();

  await signUp(page, address);

  await expect(titleOf(page)).toHaveText(english.inboxTitle);
  await expect(page.getByText(inboxText(address), { exact: true })).toBeVisible();
  const mail = await waitForMail(address);
  expect(mail.recipient).toBe(address);
  expect(mail.subject).toBe(mailSubjects.verifyEmail);
  expect(mail.language).toBe("en");
});

test("the link of the verification e-mail verifies the address", async ({ page }) => {
  const address = newAddress();
  await signUp(page, address);

  await openMailLink(page, address, mailSubjects.verifyEmail);

  await expect(statusOf(page)).toHaveText(english.verified);
  await expect(page).toHaveURL(verifyEmailPath);
  expect(new URL(page.url()).hash).toBe("");

  await signIn(page, address, testPassword);

  await expect(page).toHaveURL(accountPath);
  await expect(titleOf(page)).toHaveText(english.accountTitle);
  await expect(page.getByRole("main").getByText(address, { exact: true })).toBeVisible();
});

test("before the verification, sign-in says the address is not verified and can send the e-mail again", async ({
  page,
}) => {
  const address = newAddress();
  await signUp(page, address);
  const first = await waitForMail(address);

  await sendSignInForm(page, address, testPassword);

  await expect(page.getByRole("main").getByRole("alert")).toHaveText(english.notVerified);
  await expect(page).toHaveURL("/sign-in");

  await page.getByRole("button", { name: english.sendAgain, exact: true }).click();

  await expect(statusOf(page)).toHaveText(english.sentAgain);
  const second = await openMailLink(page, address, mailSubjects.verifyEmail, { newerThan: first.fileName });
  expect(second.fileName > first.fileName).toBe(true);
  await expect(statusOf(page)).toHaveText(english.verified);

  await signIn(page, address, testPassword);

  await expect(page.getByRole("main").getByText(address, { exact: true })).toBeVisible();
});

test("a sign-up in Spanish gets the Spanish e-mail", async ({ page }) => {
  const address = newAddress();
  await page.goto("/sign-up");
  await page.getByRole("combobox", { name: "Language", exact: true }).selectOption({ label: spanish.languageName });
  await page.getByLabel(spanish.email, { exact: true }).fill(address);
  await page.getByLabel(spanish.password, { exact: true }).fill(testPassword);
  await page.getByRole("checkbox", { name: spanish.consent, exact: true }).check();

  await page.getByRole("button", { name: spanish.submit, exact: true }).click();

  await expect(titleOf(page)).toHaveText(spanish.inboxTitle);
  const mail = await waitForMail(address);
  expect(mail.language).toBe(spanish.code);
  expect(mail.subject).toBe(spanish.mailSubject);
  expect(mail.body.startsWith(spanish.mailStart)).toBe(true);
});

test("a used verification link opened again still says verified", async ({ page }) => {
  const address = await makeVerifiedAccount(page);
  const secondTab = await page.context().newPage();

  await openMailLink(secondTab, address, mailSubjects.verifyEmail);

  await expect(statusOf(secondTab)).toHaveText(english.verified);
  await expect(secondTab).toHaveURL(verifyEmailPath);
});
