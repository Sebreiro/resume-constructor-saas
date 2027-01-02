import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import { applyAccountMock, applyLibraryMock, mockFilledLibrary, sentAccountRequests, libraryReads } from "@/api";
import {
  libraryQueryOptions,
  markSessionStale,
  mockEmptyLibrary,
  sessionQueryOptions,
  signInMethodsQueryOptions,
  userDataKey,
} from "@/api";
import type { LibraryResponseDto } from "@/api";
import { loadFormattedTextEditor } from "@/shared/formatted-text";
import { waitForArrival } from "@/shared/testing";
import { countRequestsTo, holdAnswersOf, openAppAt } from "./app-harness";
import { queryClient } from "./query-client";
import { router } from "./router";

const sessionRoute = "/api/account/session";

/**
 * The tab of these tests knows Ada. Lin is the one who signed in after her in another tab of the same browser, so the
 * server answers this tab as Lin while the tab still holds the session answer of Ada.
 */
const ada = { session: "signed-in" } as const;

const lin = { session: "signed-in-as-another", waysIn: "both" } as const;

const adaAddress = "ada@example.test";

const linAddress = "lin@example.test";

const nameOfLin = "Lin Example";

const libraryOfLin: LibraryResponseDto = {
  ...mockEmptyLibrary,
  libraryId: "01980000-0000-7000-8000-000000000002",
  profile: { version: 1, fullName: nameOfLin, location: null },
  contacts: [],
  jobs: [],
};

const libraryTitle = "Your library";

const accountTitle = "Your account";

const loadingText = "Loading your library…";

const checkingText = "Checking your session…";

const failedText = "The server failed to answer. Try again.";

const main = page.getByRole("main");

const titleOf = (name: string) => main.getByRole("heading", { name, exact: true, level: 1 });

const header = page.getByRole("banner");

const pressInHeader = (name: string): Promise<void> => header.getByRole("link", { name, exact: true }).click();

const userItems = "ResumesLibraryAccountSign out";

/**
 * Opens a page of the app as Ada, and waits until the header knows her.
 *
 * @param address - The address of the page.
 * @returns A promise that settles when the page is open.
 */
const openAsAda = async (address: string): Promise<void> => {
  await applyAccountMock(ada);
  await applyLibraryMock({ library: mockFilledLibrary });
  await openAppAt(address);
  await expect.element(header.getByRole("link", { name: "Library", exact: true })).toBeVisible();
};

/**
 * Makes the server answer as Lin from now on, as it does after her sign-in in another tab.
 *
 * @returns A promise that settles when the server has changed.
 */
const signInLinElsewhere = async (): Promise<void> => {
  await applyAccountMock(lin);
  await applyLibraryMock({ library: libraryOfLin });
};

/**
 * Writes down every state of a part of the page from now on: its text after each change of the page, also of one that
 * lasts for a moment only.
 *
 * @param partOfPage - The element.
 * @returns The list of the texts, which grows with the page.
 */
const recordTextsOf = (partOfPage: Element): readonly string[] => {
  const texts = [partOfPage.textContent];
  const watcher = new MutationObserver(() => {
    texts.push(partOfPage.textContent);
  });
  watcher.observe(partOfPage, { subtree: true, childList: true, characterData: true });
  onTestFinished(() => {
    watcher.disconnect();
  });
  return texts;
};

/**
 * `readData` lets the data of the second account arrive while the session answer that names it is still held: it asks
 * with the query of the page, so the answer is in the cache the page reads from. The library page also waits for the
 * code of the editor, which is therefore loaded too: nothing but the session answer holds the page back.
 */
test.for([
  {
    from: "/account",
    link: "Library",
    title: libraryTitle,
    waiting: loadingText,
    readData: () => Promise.all([queryClient.query(libraryQueryOptions()), loadFormattedTextEditor()]),
    ofLin: nameOfLin,
  },
  {
    from: "/",
    link: "Account",
    title: accountTitle,
    waiting: checkingText,
    readData: () => queryClient.query(signInMethodsQueryOptions()),
    ofLin: linAddress,
  },
])(
  "the page behind '$link' shows nothing of either account before the session answer names the one of now",
  async ({ from, link, title, waiting, readData, ofLin }) => {
    await openAsAda(from);
    await signInLinElsewhere();
    const session = holdAnswersOf(sessionRoute);
    const states = recordTextsOf(main.element());

    await pressInHeader(link);

    await expect.element(titleOf(title)).toHaveFocus();
    await readData();
    await expect.poll(session.heldCount).toBe(1);
    await waitForArrival();
    const waitingStates = states.filter((text) => text.startsWith(title));
    expect(new Set(waitingStates.map((text) => text.endsWith(waiting)))).toEqual(new Set([true]));
    expect(session.heldCount()).toBe(1);

    session.letThrough();

    await expect.element(main.getByText(ofLin, { exact: true })).toBeVisible();
    await waitForArrival();
    const opened = states.filter((text) => text.startsWith(title)).join("\n");
    expect(opened).not.toMatch(/ada@example\.test|Ada Pérez/u);
    expect(session.heldCount()).toBe(1);
  },
);

test.for(["/library", "/account"])("a first load of %s asks the session once", async (address) => {
  const requests = countRequestsTo(sessionRoute);

  await openAsAda(address);
  await waitForArrival();

  expect(requests()).toBe(1);
});

test("each opening of a page asks the session once, and a page that is drawn again does not", async () => {
  await openAsAda("/account");
  await expect.element(main.getByText(adaAddress, { exact: true })).toBeVisible();
  const requests = countRequestsTo(sessionRoute);

  await pressInHeader("Library");
  await expect.element(main.getByText("Ada Pérez", { exact: true })).toBeVisible();
  expect(requests()).toBe(1);

  await header.getByRole("combobox").selectOptions("es");
  await expect.element(titleOf("Tu biblioteca")).toBeVisible();
  await router.navigate({ to: "/library", hash: "part" });
  await waitForArrival();
  expect(requests()).toBe(1);

  await pressInHeader("Cuenta");
  await expect.element(main.getByText(adaAddress, { exact: true })).toBeVisible();
  await router.navigate({ to: "/account", search: { google: "connected" } });
  await waitForArrival();
  expect(requests()).toBe(2);
});

test("the answer of the same account drops nothing, replaces nothing and moves no focus", async () => {
  const kept = [...userDataKey, "an answer that outlives its page"];
  await openAsAda("/terms");
  queryClient.setQueryData(kept, "of Ada");
  const session = holdAnswersOf(sessionRoute);
  await pressInHeader("Library");
  await expect.element(titleOf(libraryTitle)).toHaveFocus();
  const title = titleOf(libraryTitle).element();
  const product = header.getByRole("link").first();
  product.element().focus();
  await expect.poll(session.heldCount).toBe(1);

  session.letThrough();

  await expect.element(main.getByText("Ada Pérez", { exact: true })).toBeVisible();
  expect(queryClient.getQueryData(kept)).toBe("of Ada");
  expect(title.isConnected).toBe(true);
  await expect.element(product).toHaveFocus();
  expect(libraryReads()).toBe(1);
});

/**
 * Opens the library as Ada and types another name into the form of her profile, without a save.
 *
 * @returns The check that the same field is still on the page with the typed name.
 */
const typeNameAsAda = async () => {
  await openAsAda("/library");
  await main.getByRole("button", { name: "Edit Profile", exact: true }).click();
  const name = main.getByRole("textbox", { name: "Full name", exact: true });
  await name.fill("Ada Lovelace");
  const field = name.element();

  return {
    expectTypedName: async (): Promise<void> => {
      await expect.element(name).toHaveValue("Ada Lovelace");
      expect(name.element()).toBe(field);
    },
  };
};

test("an open form keeps its text when the session is asked again for the same account", async () => {
  const { expectTypedName } = await typeNameAsAda();

  await markSessionStale(queryClient);
  await waitForArrival();

  await expectTypedName();
});

test.for([
  { link: "Library", title: libraryTitle, shown: "Ada Pérez" },
  { link: "Account", title: accountTitle, shown: adaAddress },
])("a session request that fails at the opening of '$link' is handled as on a first load", async (row) => {
  await openAsAda("/terms");
  await applyAccountMock({ session: "failed" });

  await pressInHeader(row.link);

  await expect.element(main.getByRole("alert"), { timeout: 8000 }).toHaveTextContent(failedText);
  expect(main.element().textContent).not.toContain(row.shown);
  expect(libraryReads()).toBe(0);

  await applyAccountMock(ada);
  await main.getByRole("button", { name: "Try again", exact: true }).click();

  await expect.element(main.getByText(row.shown, { exact: true })).toBeVisible();
  await expect.element(titleOf(row.title)).toHaveFocus();
});

test("the header keeps its items while a page asks the session, and after that request failed", async () => {
  await openAsAda("/terms");
  const session = holdAnswersOf(sessionRoute);
  await applyAccountMock({ session: "failed" });
  const states = recordTextsOf(header.getByRole("navigation").element());

  await pressInHeader("Library");
  await expect.poll(session.heldCount).toBe(1);
  await header.getByRole("combobox").selectOptions("es");
  await expect.poll(() => sentAccountRequests().map(({ operation }) => operation)).toEqual(["setLanguage"]);
  await header.getByRole("combobox").selectOptions("en");
  session.letThrough();
  await expect.poll(session.heldCount, { timeout: 8000 }).toBe(2);
  session.letThrough();
  await expect.poll(session.heldCount, { timeout: 8000 }).toBe(3);
  session.letThrough();

  await expect.element(main.getByRole("alert")).toHaveTextContent(failedText);
  expect(new Set(states)).toEqual(new Set([userItems, "CurrículumsBibliotecaCuentaCerrar sesión"]));
  expect(header.getByRole("navigation").element().textContent).toBe(userItems);
});

test("a tab that knows a visitor opens the page of the user who signed in in another tab", async () => {
  await applyAccountMock({ session: "signed-out" });
  await openAppAt("/terms");
  await expect.element(header.getByRole("link", { name: "Sign in", exact: true })).toBeVisible();
  await signInLinElsewhere();

  await router.navigate({ to: "/library" });

  await expect.element(main.getByText(nameOfLin, { exact: true })).toBeVisible();
  expect(header.getByRole("navigation").element().textContent).toBe(userItems);
});

/**
 * Tells the app that its tab is shown again, as the browser does after the user was in another tab.
 */
const showTabAgain = (): void => {
  document.dispatchEvent(new Event("visibilitychange", { bubbles: true }));
};

test("a tab that is shown again after a sign-out in another tab shows nothing of the user any more", async () => {
  await openAsAda("/library");
  await expect.element(main.getByText("Ada Pérez", { exact: true })).toBeVisible();
  await applyAccountMock({ session: "signed-out" });

  showTabAgain();

  await expect.element(titleOf("Sign in")).toBeVisible();
  expect(document.body.textContent).not.toMatch(/ada@example\.test|Ada Pérez/u);
});

test("a tab that is shown again after another user signed in shows the library of that user", async () => {
  await openAsAda("/library");
  await expect.element(main.getByText("Ada Pérez", { exact: true })).toBeVisible();
  await signInLinElsewhere();

  showTabAgain();

  await expect.element(main.getByText(nameOfLin, { exact: true })).toBeVisible();
  expect(document.body.textContent).not.toMatch(/ada@example\.test|Ada Pérez/u);
});

test.for([ada, { session: "failed" }] as const)(
  "a tab that is shown again keeps an open form and its text when the session answer is $session",
  async (account) => {
    const { expectTypedName } = await typeNameAsAda();
    await applyAccountMock(account);
    const requests = countRequestsTo(sessionRoute);

    showTabAgain();

    await expect.poll(() => queryClient.isFetching({ queryKey: sessionQueryOptions().queryKey })).toBe(1);
    await expect
      .poll(() => queryClient.isFetching({ queryKey: sessionQueryOptions().queryKey }), { timeout: 8000 })
      .toBe(0);
    expect(requests()).toBeGreaterThan(0);
    await expectTypedName();
    expect(libraryReads()).toBe(1);
  },
);
