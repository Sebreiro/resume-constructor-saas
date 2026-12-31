import { createMemoryHistory } from "@tanstack/react-router";
import { beforeEach, expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { applyAccountMock, sentAccountRequests, sessionQueryOptions } from "@/api";
import type { AccountCallAnswer, SessionResponseDto } from "@/api";
import { hasSavedLanguage, initI18n, setLanguage } from "@/shared/i18n";
import { App } from "./app";
import { queryClient } from "./query-client";
import { router } from "./router";

const accountNav = page.getByRole("banner").getByRole("navigation");

/**
 * What a test reads from the page to tell its language: the `lang` attribute of the page, the label of the language
 * select with its value, and the first link of the header's navigation.
 */
const pageIn = {
  en: { lang: "en", selectName: "Language", visitorLink: "Sign in", accountLink: "Account" },
  es: { lang: "es", selectName: "Idioma", visitorLink: "Iniciar sesión", accountLink: "Cuenta" },
} as const;

/**
 * The key the app saves the language choice of the browser under.
 */
const savedLanguageKey = "resume-constructor.language";

const sessionKey = sessionQueryOptions().queryKey;

const savedLanguage = (): string | null => window.localStorage.getItem(savedLanguageKey);

/**
 * Every test starts as a browser with no saved language choice, whatever a test before it left behind: a signed-in
 * session of any shell test saves the language of its account.
 */
beforeEach(() => {
  window.localStorage.removeItem(savedLanguageKey);
});

/**
 * The session answer of a signed-in user whose account holds a language. The session mock of the api module knows
 * one account, in English, so a test of another language puts the answer into the session cache itself.
 *
 * @param language - The language code the account holds.
 * @returns The session answer.
 */
const accountIn = (language: string): SessionResponseDto => ({
  state: "SignedIn",
  email: "ana@example.test",
  language,
});

/**
 * Opens the app on the terms page with an empty query cache and a history of its own, and removes the saved language
 * choice when the test has ended. With a session answer, the cache holds it before the app is mounted, as for a user
 * who was signed in before the page was opened; without one, the app asks the mock worker.
 *
 * @param session - The session answer the cache starts with; none when absent.
 * @returns A promise that settles when the header's navigation is on the page.
 */
const openApp = async (session?: SessionResponseDto): Promise<void> => {
  onTestFinished(() => {
    window.localStorage.clear();
  });
  queryClient.clear();
  if (session !== undefined) {
    queryClient.setQueryData(sessionKey, session);
  }
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: ["/terms"] }) });
  await render(<App />);
  await router.load();
  await expect.element(accountNav).toBeVisible();
};

/**
 * Makes the session answer say signed in, as it does after a sign-in on this page.
 *
 * @param language - The language code the account holds.
 */
const signInAs = (language: string): void => {
  queryClient.setQueryData(sessionKey, accountIn(language));
};

/**
 * Expects the whole page in one language, for a visitor or for a signed-in user.
 *
 * @param language - The expected language.
 * @param link - Which first link the navigation holds.
 * @returns A promise that settles when the page was checked.
 */
const expectPageIn = async (language: "en" | "es", link: "visitorLink" | "accountLink"): Promise<void> => {
  const expected = pageIn[language];

  await expect.element(accountNav.getByRole("link", { name: expected[link], exact: true })).toBeVisible();
  await expect.element(page.getByRole("combobox", { name: expected.selectName, exact: true })).toHaveValue(language);
  expect(document.documentElement.lang).toBe(expected.lang);
};

/**
 * Chooses Spanish in the language select of the header.
 *
 * @returns A promise that settles when the option was chosen.
 */
const chooseSpanish = (): Promise<void> =>
  userEvent.selectOptions(page.getByRole("combobox", { name: pageIn.en.selectName, exact: true }), "es");

test("after sign-in the app takes the account's language when the browser has no saved choice", async () => {
  await openApp();
  await expectPageIn("en", "visitorLink");
  expect(hasSavedLanguage()).toBe(false);

  signInAs("es");

  await expectPageIn("es", "accountLink");
  expect(savedLanguage()).toBe("es");
});

test("after sign-in the app keeps the browser's language when a choice is saved", async () => {
  await setLanguage("en");
  await openApp();

  signInAs("es");

  await expectPageIn("en", "accountLink");
  expect(savedLanguage()).toBe("en");
});

test("an account language the app does not have changes nothing", async () => {
  await openApp();

  signInAs("de");

  await expectPageIn("en", "accountLink");
  expect(hasSavedLanguage()).toBe(false);
});

test("a sign-in through the form brings the account's language to a browser with no saved choice", async () => {
  await initI18n("es");
  await openApp();
  await expectPageIn("es", "visitorLink");
  await router.navigate({ to: "/sign-in" });
  const form = page.getByRole("main");
  await applyAccountMock({ session: "signed-in" });

  await form.getByRole("textbox", { name: "Correo electrónico" }).fill("ada@example.test");
  await form.getByLabelText("Contraseña", { exact: true }).fill("the password of Ada");
  await form.getByRole("button", { name: "Iniciar sesión", exact: true }).click();

  await expectPageIn("en", "accountLink");
  expect(savedLanguage()).toBe("en");
  expect(sentAccountRequests().map((request) => request.operation)).toEqual(["signIn"]);
});

test.for([
  { saved: undefined, shown: "es", name: "takes the account's language with no saved choice" },
  { saved: "en", shown: "en", name: "keeps a saved choice" },
] as const)("a page opened by a user who is already signed in $name", async ({ saved, shown }) => {
  if (saved !== undefined) {
    await setLanguage(saved);
  }

  await openApp(accountIn("es"));

  await expectPageIn(shown, "accountLink");
  expect(savedLanguage()).toBe(shown);
  expect(sentAccountRequests()).toEqual([]);
});

test("a signed-in user who chooses a language saves it to the account", async () => {
  await applyAccountMock({ session: "signed-in" });
  await openApp();
  await expectPageIn("en", "accountLink");
  expect(sentAccountRequests()).toEqual([]);

  await chooseSpanish();

  await expect.poll(sentAccountRequests).toEqual([{ operation: "setLanguage", body: { language: "es" } }]);
  expect(savedLanguage()).toBe("es");
  await expectPageIn("es", "accountLink");
});

test("a visitor who chooses a language sends no request", async () => {
  await openApp();

  await chooseSpanish();

  await expectPageIn("es", "visitorLink");
  expect(savedLanguage()).toBe("es");
  expect(sentAccountRequests()).toEqual([]);
});

test.for<AccountCallAnswer>(["failed", "offline", "invalid-response", "RateLimited"])(
  "when the save fails nothing is shown, and the page and the browser keep the new language: %s",
  async (answer) => {
    await applyAccountMock({ session: "signed-in", calls: { setLanguage: answer } });
    await openApp();
    await expectPageIn("en", "accountLink");

    await chooseSpanish();

    await expect.poll(sentAccountRequests).toHaveLength(1);
    await expect.poll(() => queryClient.isMutating()).toBe(0);
    await expectPageIn("es", "accountLink");
    expect(savedLanguage()).toBe("es");
    expect(page.getByRole("alert").elements()).toHaveLength(0);
    expect(document.body.textContent).not.toMatch(/servidor|Trace ID|ID de seguimiento|mock-trace/u);
  },
);
