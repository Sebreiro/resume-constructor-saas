import { createMemoryHistory } from "@tanstack/react-router";
import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import {
  applyAccountMock,
  applyLibraryMock,
  markSessionStale,
  mockFilledLibrary,
  resetMockScenarios,
  sessionQueryOptions,
} from "@/api";
import type { AccountSessionMock } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { App } from "./app";
import { queryClient } from "./query-client";
import { router } from "./router";

const sessionKey = sessionQueryOptions().queryKey;

const productName = "Resume Constructor";

/**
 * How a test names the language select in a list of the header's controls: the select has no text of its own.
 */
const languageSelect = "the language select";

/**
 * The controls of the header for a visitor and for a signed-in user, in each language, in reading order.
 */
const controlsOf = {
  en: {
    "signed-out": [productName, "Sign in", "Sign up", languageSelect],
    "signed-in": [productName, "Resumes", "Library", "Account", "Sign out", languageSelect],
  },
  es: {
    "signed-out": [productName, "Iniciar sesión", "Crear cuenta", languageSelect],
    "signed-in": [productName, "Currículums", "Biblioteca", "Cuenta", "Cerrar sesión", languageSelect],
  },
} as const;

const bothSessions = ["signed-out", "signed-in"] as const;

const banner = page.getByRole("banner");

const nav = banner.getByRole("navigation");

/**
 * Opens the app at an address with a session answer. The header is part of every page, so the test reads it from the
 * real app. The app's query client and router are the only ones: the cache is emptied and the router gets a history
 * of its own before the app is mounted.
 *
 * @param address - The address the app opens.
 * @param session - What the session route answers; a visitor when absent.
 * @returns A promise that settles when the header is on the page.
 */
const openHeader = async (address: string, session: AccountSessionMock = "signed-out"): Promise<void> => {
  await applyAccountMock({ session });
  queryClient.clear();
  router.update({ ...router.options, history: createMemoryHistory({ initialEntries: [address] }) });
  await render(<App />);
  await router.load();
  await expect.element(banner.getByText(productName, { exact: true })).toBeVisible();
};

/**
 * Names a control of the header: the text of a link or a button, and a fixed name for the select.
 *
 * @param control - The element, or `null` when there is none.
 * @returns The name.
 */
const nameOfControl = (control: Element | null): string | null | undefined =>
  control instanceof HTMLSelectElement ? languageSelect : control?.textContent;

/**
 * Lists the links, the buttons and the select of the header, in the order of the page.
 *
 * @returns The names of the controls.
 */
const headerControls = () => [...banner.element().querySelectorAll("a, button, select")].map(nameOfControl);

/**
 * Lists the links of the header with what marks the open page: the attribute and the underline.
 *
 * @returns The text, the `aria-current` value and the text decoration of each link.
 */
const headerLinks = () =>
  [...banner.element().querySelectorAll("a")].map((link) => [
    link.textContent,
    link.getAttribute("aria-current"),
    getComputedStyle(link).textDecorationLine,
  ]);

/**
 * Puts the pointer on the page content. The pointer of the test browser stays where the last test left it, which
 * may be on a link of the header, and a link under the pointer is underlined.
 *
 * @returns A promise that settles when the pointer is on the `main` landmark.
 */
const movePointerOffHeader = (): Promise<void> => userEvent.hover(page.getByRole("main"));

const isFetchingSession = (): boolean => queryClient.getQueryState(sessionKey)?.fetchStatus === "fetching";

test("the product name is a link to the start page: a press on another page shows the start screen", async () => {
  await openHeader("/terms");
  const name = banner.getByRole("link", { name: productName, exact: true });
  await expect.element(name).toHaveAttribute("href", "/");

  await name.click();

  await expect.element(page.getByRole("heading", { level: 1, name: "One library, many resumes" })).toBeVisible();
  expect(router.state.location.pathname).toBe("/");
});

test("a visitor sees 'Sign in' and 'Sign up' inside a navigation element, before the language select", async () => {
  await openHeader("/");

  await expect.element(nav.getByRole("link", { name: "Sign in", exact: true })).toHaveAttribute("href", "/sign-in");
  await expect.element(nav.getByRole("link", { name: "Sign up", exact: true })).toHaveAttribute("href", "/sign-up");
  expect(headerControls()).toEqual(controlsOf.en["signed-out"]);
  expect(nav.element().tagName).toBe("NAV");
  expect(nav.element().textContent).toBe("Sign inSign up");
  expect(nav.element().querySelector("select, button")).toBeNull();
  expect(banner.getByRole("combobox", { name: "Language", exact: true }).element().closest("nav")).toBeNull();
});

test("a signed-in user sees 'Resumes', 'Library', 'Account' and 'Sign out'", async () => {
  await openHeader("/", "signed-in");

  await expect.element(nav.getByRole("link", { name: "Resumes", exact: true })).toHaveAttribute("href", "/resumes");
  await expect.element(nav.getByRole("link", { name: "Library", exact: true })).toHaveAttribute("href", "/library");
  await expect.element(nav.getByRole("link", { name: "Account", exact: true })).toHaveAttribute("href", "/account");
  const signOut = nav.getByRole("button", { name: "Sign out", exact: true });
  await expect.element(signOut).toBeVisible();
  expect(headerControls()).toEqual(controlsOf.en["signed-in"]);
  expect([signOut.element().tagName, signOut.element().getAttribute("type")]).toEqual(["BUTTON", "button"]);
  expect(banner.element().textContent).not.toContain("ada@example.test");
  expect(banner.getByRole("combobox").element().closest("nav")).toBeNull();
});

test("while the session request is held, no navigation is rendered and the header keeps its height", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1280, 900);
  await openHeader("/", "loading");
  await expect.poll(isFetchingSession).toBe(true);
  const heightWithoutNav = banner.element().getBoundingClientRect().height;

  expect(nav.elements()).toHaveLength(0);
  expect(headerControls()).toEqual([productName, languageSelect]);

  resetMockScenarios();

  await expect.element(nav).toBeVisible();
  expect(banner.element().getBoundingClientRect().height).toBe(heightWithoutNav);
  expect(heightWithoutNav).toBe(57);
});

test("with a failed session request the visitor's links show", async () => {
  await openHeader("/", "failed");

  expect(nav.elements()).toHaveLength(0);
  await expect.poll(() => queryClient.getQueryState(sessionKey)?.status, { timeout: 5000 }).toBe("error");

  await expect.element(nav.getByRole("link", { name: "Sign in", exact: true })).toBeVisible();
  expect(headerControls()).toEqual(controlsOf.en["signed-out"]);
  expect(banner.getByRole("alert").elements()).toHaveLength(0);
});

/**
 * A link of the header that is not the link of the open page, as {@link headerLinks} lists it.
 *
 * @param text - The text of the link.
 * @returns The text, no `aria-current` value and no underline.
 */
const plain = (text: string) => [text, null, "none"] as const;

/**
 * The link of the open page, as {@link headerLinks} lists it.
 *
 * @param text - The text of the link.
 * @returns The text, the `aria-current` value `page` and the underline.
 */
const current = (text: string) => [text, "page", "underline"] as const;

test.for([
  { address: "/sign-in", session: "signed-out", links: [plain(productName), current("Sign in"), plain("Sign up")] },
  {
    address: "/sign-in?returnTo=%2Fterms",
    session: "signed-out",
    links: [plain(productName), current("Sign in"), plain("Sign up")],
  },
  { address: "/sign-up", session: "signed-out", links: [plain(productName), plain("Sign in"), current("Sign up")] },
  {
    address: "/sign-up/google",
    session: "signed-out",
    links: [plain(productName), plain("Sign in"), plain("Sign up")],
  },
  {
    address: "/resumes",
    session: "signed-in",
    links: [plain(productName), current("Resumes"), plain("Library"), plain("Account")],
  },
  {
    address: "/resumes/0d5b8a71-3c2e-4f90-b6a4-7e1f2c9d8a03",
    session: "signed-in",
    links: [plain(productName), current("Resumes"), plain("Library"), plain("Account")],
  },
  {
    address: "/library",
    session: "signed-in",
    links: [plain(productName), plain("Resumes"), current("Library"), plain("Account")],
  },
  {
    address: "/account",
    session: "signed-in",
    links: [plain(productName), plain("Resumes"), plain("Library"), current("Account")],
  },
  {
    address: "/terms",
    session: "signed-in",
    links: [plain(productName), plain("Resumes"), plain("Library"), plain("Account")],
  },
] as const)(
  "on $address the link of the open page has aria-current=page and is underlined, and the others are not",
  async ({ address, session, links }) => {
    await openHeader(address, session);
    await expect.element(nav).toBeVisible();
    await movePointerOffHeader();

    expect(headerLinks()).toEqual(links);
  },
);

test("a link of the header is underlined under the pointer", async () => {
  await openHeader("/terms");
  const signUp = nav.getByRole("link", { name: "Sign up", exact: true });
  const name = banner.getByRole("link", { name: productName, exact: true });

  await userEvent.hover(signUp);
  const underSignUp = headerLinks();
  await userEvent.hover(name);
  const underName = headerLinks();
  await movePointerOffHeader();

  expect(underSignUp.map(([, , decoration]) => decoration)).toEqual(["none", "none", "underline"]);
  expect(underName.map(([, , decoration]) => decoration)).toEqual(["underline", "none", "none"]);
  expect(headerLinks().map(([, , decoration]) => decoration)).toEqual(["none", "none", "none"]);
});

test("after sign-in on the sign-in page the header shows the items of a user without a reload", async () => {
  await openHeader("/sign-in");
  await expect.element(nav.getByRole("link", { name: "Sign up", exact: true })).toBeVisible();
  const address = window.location.href;
  const form = page.getByRole("main");

  await form.getByRole("textbox", { name: "E-mail address" }).fill("ada@example.test");
  await form.getByLabelText("Password", { exact: true }).fill("the password of Ada");
  await form.getByRole("button", { name: "Sign in", exact: true }).click();

  await expect.element(nav.getByRole("button", { name: "Sign out", exact: true })).toBeVisible();
  expect(headerControls()).toEqual(controlsOf.en["signed-in"]);
  expect(window.location.href).toBe(address);
});

test.for(bothSessions)("while the session is asked again, the items stay: %s", async (session) => {
  await openHeader("/terms", session);
  await expect.element(nav).toBeVisible();
  await applyAccountMock({ session: "loading" });

  void markSessionStale(queryClient);

  await expect.poll(isFetchingSession).toBe(true);
  expect(headerControls()).toEqual(controlsOf.en[session]);
});

test.for(["/library#experience", "/library"])(
  "'Library' on the library page at %s goes to its top and its title, and leaves a changed form open",
  async (address) => {
    onTestFinished(() => page.viewport(414, 896));
    await page.viewport(414, 300);
    await applyLibraryMock({ library: mockFilledLibrary });
    await openHeader(address, "signed-in");
    await page.getByRole("button", { name: "Edit Profile", exact: true }).click();
    const name = page.getByRole("textbox", { name: "Full name", exact: true });
    await name.fill("Ada Lovelace");
    window.scrollTo({ top: document.body.scrollHeight, behavior: "instant" });

    for (const press of ["first", "second"]) {
      await nav.getByRole("link", { name: "Library", exact: true }).click();

      const title = page.getByRole("heading", { level: 1, name: "Your library", exact: true });
      await expect.element(title, { message: `the ${press} press` }).toHaveFocus();
      await expect.poll(() => router.state.location.href).toBe("/library");
      await expect.poll(() => window.scrollY).toBe(0);
      (document.activeElement as HTMLElement | null)?.blur();
    }

    await expect.element(name).toHaveValue("Ada Lovelace");
    await expect.element(page.getByRole("alert")).not.toBeInTheDocument();
  },
);

test.for((["en", "es"] as const).flatMap((language) => bothSessions.map((session) => ({ language, session }))))(
  "at 320 px the header wraps and the page does not scroll sideways: $language, $session",
  async ({ language, session }) => {
    onTestFinished(async () => {
      await page.viewport(414, 896);
    });
    await page.viewport(320, 700);
    await setLanguage(language);
    await openHeader("/", session);
    await expect.element(nav).toBeVisible();
    const nameBox = banner.getByText(productName, { exact: true }).element().getBoundingClientRect();
    const groupBox = (nav.element().parentElement ?? nav.element()).getBoundingClientRect();
    const itemBoxes = [...nav.element().children].map((item) => item.getBoundingClientRect());
    const rightEdges = [...banner.element().querySelectorAll("a, button, select")].map(
      (control) => control.getBoundingClientRect().right,
    );

    expect(headerControls()).toEqual(controlsOf[language][session]);
    expect(nameBox.height).toBeLessThan(40);
    expect(groupBox.top - nameBox.bottom).toBeCloseTo(8, 1);
    expect([nameBox.left, groupBox.left]).toEqual([24, 24]);
    expect(itemBoxes).toHaveLength(controlsOf[language][session].length - 2);
    expect(itemBoxes.map((box) => box.height)).toEqual(itemBoxes.map(() => 40));
    expect(Math.max(...rightEdges)).toBeLessThanOrEqual(320 - 24);
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
  },
);

test.for(bothSessions)("the header texts are Spanish in the Spanish interface: %s", async (session) => {
  await setLanguage("es");
  await openHeader("/", session);
  await expect.element(nav).toBeVisible();

  expect(headerControls()).toEqual(controlsOf.es[session]);
  await expect.element(banner.getByRole("combobox", { name: "Idioma", exact: true })).toHaveValue("es");
});

test.for(bothSessions)(
  "the tab order of the header is the product name, the account items, the language select: %s",
  async (session) => {
    await openHeader("/terms", session);
    await expect.element(nav).toBeVisible();

    for (const control of controlsOf.en[session]) {
      await userEvent.tab();

      expect(nameOfControl(document.activeElement)).toBe(control);
    }
  },
);
