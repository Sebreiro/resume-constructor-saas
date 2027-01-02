import type { Page } from "@playwright/test";
import { expectFocusOn, makeVerifiedAccount, signOut, submitSignInForm, testPassword } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { openFilledLibrary } from "./library-content.ts";
import type { LibraryContent } from "./library-content.ts";
import {
  addContact,
  addJob,
  emptyParts,
  itemNamed,
  libraryPath,
  libraryTexts,
  expectLibrary,
  openLibrary,
  partOf,
  saveForm,
  sectionNames,
} from "./library.ts";

/**
 * What the first user keeps in the library. Every text stands nowhere else in the app.
 */
const first = {
  name: "Олена Ковальчук 🚀",
  email: "olena.first@example.test",
  link: "https://olena.example.test/talks",
  label: "Виступи",
  company: "Löwenzahn Werke",
  role: "Leitende Ingenieurin",
  summary: "Підсумок для керівниці",
  qualification: "Diplom in Feinmechanik",
  institution: "Musterschule Nord",
  skillGroup: "Werkzeugkunde",
  skill: "Feilen von Hand",
  language: "Plattdeutsch",
  project: "Mondkalender",
  certification: "Schweißerpass",
  ownSection: "Ehrenamt",
  ownItem: "Dorffest am See",
} as const;

/**
 * The sections beside the profile and the work experience, each with a text of the first user.
 */
const firstSections: LibraryContent = {
  summaries: [{ runs: [{ text: first.summary, bold: true }] }],
  education: [{ qualification: first.qualification, institution: first.institution }],
  skillGroups: [{ name: first.skillGroup, skills: [first.skill] }],
  languages: [{ name: first.language, level: "Native" }],
  projects: [{ name: first.project }],
  certifications: [{ name: first.certification }],
  ownSections: [{ title: first.ownSection, items: [{ title: first.ownItem }] }],
};

const secondEmail = "lin.second@example.test";

const contactField = "E-mail address";

/**
 * A text that only the page of a user without contacts shows: of the two users, the second one.
 */
const ofSecondUser = libraryTexts.noContacts;

/**
 * Writes down every text of the first user that a page shows from now on, also one that stands there for a moment. It
 * watches the page that is open, and every page that is loaded anew after it. It writes down {@link ofSecondUser} too,
 * so a list with that text alone shows that it did watch.
 *
 * @param page - The page to watch.
 * @returns A function that reads the texts the loaded page has shown.
 */
const watchForTexts = async (page: Page): Promise<() => Promise<readonly string[]>> => {
  const watch = (words: readonly string[]): void => {
    const seen = new Set<string>();
    Object.assign(window, { seenTexts: seen });
    new MutationObserver(() => {
      const text = document.documentElement.textContent;
      words.filter((word) => text.includes(word)).forEach((word) => seen.add(word));
    }).observe(document, { childList: true, subtree: true, characterData: true });
  };
  const words = [...Object.values(first), ofSecondUser];
  await page.addInitScript(watch, words);
  await page.evaluate(watch, words);

  return () => page.evaluate(() => [...(window as unknown as { readonly seenTexts: Set<string> }).seenTexts]);
};

/**
 * Sees the nine headings, and that each part says that it is empty.
 *
 * @param page - The page to look at.
 * @param filled - The headings of the parts that hold an item, also one inside them; every part is empty when absent.
 */
const expectEmptyLibrary = async (page: Page, filled: readonly string[] = []): Promise<void> => {
  await expect(page.getByRole("main").getByRole("heading", { level: 2 })).toHaveText([...sectionNames]);
  for (const [part, text] of emptyParts.filter(([name]) => !filled.includes(name))) {
    await expect(partOf(page, part).getByText(text, { exact: true })).toBeVisible();
    await expect(partOf(page, part).getByRole("listitem")).toHaveCount(0);
  }
};

test("the next user of a browser sees an empty library and no word of the one before", async ({ page }) => {
  const secondAddress = await makeVerifiedAccount(page);
  await openFilledLibrary(page, firstSections);
  await page.getByRole("button", { name: "Add your profile", exact: true }).press("Enter");
  await page.getByLabel("Full name", { exact: true }).fill(first.name);
  await saveForm(page);
  await addContact(page, { kind: "E-mail", field: contactField, value: first.email });
  await addContact(page, { kind: "Other", field: "Link address", value: first.link, label: first.label });
  await addJob(page, { company: first.company, title: first.role, startYear: "2021" });
  await page.reload();
  await expectLibrary(page);
  await expect(partOf(page, libraryTexts.contacts).getByRole("listitem")).toHaveCount(2);
  for (const word of Object.values(first)) {
    await expect(page.getByRole("main"), "the page shows each text of the first user").toContainText(word);
  }

  await signOut(page);
  await expect(page.getByRole("main")).not.toContainText(first.name);
  const seen = await watchForTexts(page);
  const pageLoad = await page.evaluate(() => performance.timeOrigin);
  await submitSignInForm(page, secondAddress, testPassword);

  await expect(page).toHaveURL(libraryPath);
  await expectEmptyLibrary(page);
  expect(await seen()).toEqual([ofSecondUser]);
  expect(await page.evaluate(() => performance.timeOrigin), "the app was not loaded anew").toBe(pageLoad);
  await openLibrary(page);
  await expectEmptyLibrary(page);
  expect(await seen()).toEqual([ofSecondUser]);
});

test("after another user signed in, a page that is still open shows the library of the new one only", async ({
  page,
  context,
}) => {
  const secondAddress = await makeVerifiedAccount(page);
  const firstAddress = await openFilledLibrary(page, {
    ...firstSections,
    contacts: [{ type: "Email", value: first.email }],
  });
  const otherPage = await context.newPage();
  await openLibrary(otherPage);
  await signOut(otherPage);
  await submitSignInForm(otherPage, secondAddress, testPassword);
  await expectLibrary(otherPage);
  await addContact(otherPage, { kind: "E-mail", field: contactField, value: secondEmail });

  await itemNamed(page, `E-mail ${first.email}`).button(libraryTexts.delete).press("Enter");
  await page.getByRole("button", { name: "Delete the contact", exact: true }).press("Enter");

  await expectFocusOn(page, { landmark: "main", role: "heading", name: libraryTexts.title });
  const items = partOf(page, libraryTexts.contacts).getByRole("listitem");
  await expect(items).toHaveCount(1);
  await expect(items).toContainText(secondEmail);
  const main = page.getByRole("main");
  await expectEmptyLibrary(page, [libraryTexts.profile, libraryTexts.contacts]);
  await expect(page.getByText(libraryTexts.noName, { exact: true })).toBeVisible();
  for (const word of Object.values(first)) {
    await expect(main).not.toContainText(word);
  }
  await expect(main.getByRole("alert")).toHaveCount(0);
  await expect(main.getByRole("status").filter({ hasText: /\S/u })).toHaveCount(0);

  await signOut(page);
  await submitSignInForm(page, firstAddress, testPassword);
  await expectLibrary(page);
  await expect(items).toHaveCount(1);
  await expect(items).toContainText(first.email);
  await expect(main).toContainText(first.ownItem);
});
