import type { Locator, Page, Route } from "@playwright/test";
import { expectFocusOn } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { openFilledLibrary } from "./library-content.ts";
import type { LibraryContent } from "./library-content.ts";
import { inMain, itemNamed, libraryPath, libraryTexts, partOf, sectionNames } from "./library.ts";

const email = "olena@example.test";

/**
 * A library whose every section is higher than the window of {@link lowWindow}, so each heading can come to its top.
 */
const longLibrary: LibraryContent = {
  profile: { fullName: "Olena Kovalchuk" },
  contacts: [
    { type: "Email", value: email },
    { type: "Phone", value: "+351 900 000 000" },
  ],
  jobs: ["Example Works", "Sample Yard"].map((company) => ({
    company,
    roles: [{ title: `Engineer at ${company}`, start: "2020" }],
  })),
};

/**
 * A window lower than each section of the library.
 */
const lowWindow = { width: 800, height: 320 } as const;

/**
 * The room above a heading that came to the top of the window.
 */
const roomAbove = 16;

const headingOf = (page: Page, name: string): Locator =>
  page.getByRole("main").getByRole("heading", { level: 2, name, exact: true });

const linkTo = (page: Page, name: string): Locator =>
  page
    .getByRole("navigation", { name: "Sections of your library", exact: true })
    .getByRole("link", { name, exact: true });

/**
 * Sees that the heading of a section stands at the top of the window, with the room of the design above it. A browser
 * scrolls by whole pixels, so the room can differ by less than one.
 *
 * @param page - The page of the test.
 * @param name - The text of the heading.
 */
const expectAtTop = async (page: Page, name: string): Promise<void> => {
  const readTop = () => headingOf(page, name).evaluate((heading) => heading.getBoundingClientRect().top);

  await expect.poll(readTop, `the room above the heading "${name}"`).toBeGreaterThan(roomAbove - 1);
  await expect.poll(readTop, `the room above the heading "${name}"`).toBeLessThan(roomAbove + 1);
};

/**
 * Waits until the page was drawn twice, so a move of focus or of the page that comes one drawing late is seen.
 */
const waitForTwoDrawings = (page: Page): Promise<void> =>
  page.evaluate(
    () =>
      new Promise<void>((resolve) => {
        requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(resolve)));
      }),
  );

const expectFocusOnHeading = (page: Page, name: string): Promise<void> =>
  expectFocusOn(page, { landmark: "main", role: "heading", name });

/**
 * Opens a long library in a low window and types another address into the form of a contact.
 *
 * @param page - The page of the test.
 * @returns The field, and the check that the form is still open with the typed text, and that nothing was asked.
 */
const openChangedForm = async (page: Page) => {
  await openFilledLibrary(page, longLibrary);
  await page.setViewportSize(lowWindow);
  await itemNamed(page, `E-mail ${email}`).button(libraryTexts.edit).press("Enter");
  const field = page.getByLabel("E-mail address", { exact: true });
  await field.fill("grace@example.test");

  return {
    field,
    expectFormKept: async (): Promise<void> => {
      await expect(field).toHaveValue("grace@example.test");
      await expect(page.getByRole("main").getByRole("alert")).toHaveCount(0);
    },
  };
};

test("a link to a section brings its heading up, a changed form stays open, and the way out is still held", async ({
  page,
}) => {
  const { expectFormKept } = await openChangedForm(page);

  await linkTo(page, libraryTexts.work).click();

  await expect(page).toHaveURL(`${libraryPath}#experience`);
  await expectFocusOnHeading(page, libraryTexts.work);
  await expectAtTop(page, libraryTexts.work);
  await expectFormKept();

  await page.getByRole("banner").getByRole("link", { name: "Account", exact: true }).click();
  await expect(partOf(page, libraryTexts.contacts).getByRole("alert")).toHaveText(libraryTexts.finishFirst);
  await expect(page).toHaveURL(`${libraryPath}#experience`);
});

test("on a page with every section each of the nine links brings its heading as near to the top as it gets", async ({
  page,
}) => {
  await openFilledLibrary(page, {
    ...longLibrary,
    summaries: [{ runs: [{ text: "Builds quiet systems", bold: false }] }],
    education: [{ qualification: "BSc in Physics", institution: "Example University" }],
    skillGroups: [{ name: "Design tools", skills: ["Drawing", "Sketching"] }],
    languages: [{ name: "Ukrainian", level: "Native" }],
    projects: [{ name: "Route planner" }],
    certifications: [{ name: "First aid" }],
    ownSections: [{ title: "Volunteering", items: [{ title: "Festival" }] }],
  });
  await page.setViewportSize(lowWindow);
  const readGap = (name: string) => (): Promise<number> =>
    headingOf(page, name).evaluate((heading, room) => {
      const { scrollHeight, clientHeight } = document.documentElement;
      const rest = Math.max(0, scrollHeight - clientHeight - window.scrollY);
      return Math.min(Math.abs(heading.getBoundingClientRect().top - room), rest);
    }, roomAbove);

  for (const name of sectionNames) {
    await linkTo(page, name).press("Enter");

    await expectFocusOnHeading(page, name);
    await expect(headingOf(page, name)).toBeInViewport({ ratio: 1 });
    await expect.poll(readGap(name), `the way the page could still bring "${name}" up`).toBeLessThan(1);
  }
});

test("a second press on the same link does the same again", async ({ page }) => {
  await openFilledLibrary(page, longLibrary);
  await page.setViewportSize(lowWindow);

  for (let press = 0; press < 2; press += 1) {
    await linkTo(page, libraryTexts.work).press("Enter");
    await expectFocusOnHeading(page, libraryTexts.work);
    await expectAtTop(page, libraryTexts.work);

    await page.evaluate(() => {
      window.scrollTo({ top: 0, behavior: "instant" });
    });
  }
});

test("'Back' and 'Forward' bring the place up again, move no focus and ask nothing about a changed form", async ({
  page,
}) => {
  const { field, expectFormKept } = await openChangedForm(page);
  await linkTo(page, libraryTexts.profile).click();
  await expectAtTop(page, libraryTexts.profile);
  await linkTo(page, libraryTexts.work).click();
  await expectAtTop(page, libraryTexts.work);
  await field.focus();
  await expect(field).toBeInViewport();

  await page.goBack();
  await expect(page).toHaveURL(`${libraryPath}#profile`);
  await expectAtTop(page, libraryTexts.profile);
  await expect(field).toBeFocused();

  await page.goForward();
  await expect(page).toHaveURL(`${libraryPath}#experience`);
  await expectAtTop(page, libraryTexts.work);
  await expect(field).toBeFocused();

  await page.goBack();
  await page.goBack();
  await expect(page).toHaveURL(libraryPath);
  await expect.poll(() => page.evaluate(() => window.scrollY)).toBe(0);
  await expect(field).toBeFocused();
  await expectFormKept();
});

test("an address with a section opens the page there, and a typed section counts as a press", async ({ page }) => {
  await openFilledLibrary(page, longLibrary);
  await page.setViewportSize(lowWindow);

  await page.goto("about:blank");
  await page.goto(`${libraryPath}#experience`);
  await expectFocusOnHeading(page, libraryTexts.work);
  await expectAtTop(page, libraryTexts.work);

  await page.goto(`${libraryPath}#profile`);
  await expectFocusOnHeading(page, libraryTexts.profile);
  await expectAtTop(page, libraryTexts.profile);

  await page.reload();
  await expectFocusOnHeading(page, libraryTexts.profile);
  await expectAtTop(page, libraryTexts.profile);
});

test("'Library' in the header goes to the top, its title and the address without a section", async ({ page }) => {
  const { expectFormKept } = await openChangedForm(page);
  await linkTo(page, libraryTexts.work).click();
  await expectAtTop(page, libraryTexts.work);

  for (let press = 0; press < 2; press += 1) {
    await page.getByRole("banner").getByRole("link", { name: "Library", exact: true }).press("Enter");

    await expectFocusOn(page, { landmark: "main", role: "heading", name: libraryTexts.title });
    await expect(page).toHaveURL(libraryPath);
    await expect.poll(() => page.evaluate(() => window.scrollY)).toBe(0);
    await page.evaluate(() => {
      window.scrollTo({ top: document.body.scrollHeight, behavior: "instant" });
    });
  }
  await expectFormKept();
});

test("'Library' in the header leaves the question before a delete open and asks nothing", async ({ page }) => {
  const question = inMain("group", "Delete this contact? You cannot undo this.");
  const main = page.getByRole("main");
  await openFilledLibrary(page, longLibrary);
  await page.setViewportSize(lowWindow);
  await linkTo(page, libraryTexts.profile).press("Enter");
  await expect(page).toHaveURL(`${libraryPath}#profile`);
  await itemNamed(page, `E-mail ${email}`).button(libraryTexts.delete).press("Enter");
  await expectFocusOn(page, question);

  await page.getByRole("banner").getByRole("link", { name: "Library", exact: true }).press("Enter");

  await expectFocusOn(page, inMain("heading", libraryTexts.title));
  await expect(page).toHaveURL(libraryPath);
  await expect.poll(() => page.evaluate(() => window.scrollY)).toBe(0);
  await expect(main.getByRole("group", { name: question.name, exact: true })).toBeVisible();
  await expect(main.getByRole("alert")).toHaveCount(0);

  await page.getByRole("button", { name: "Delete the contact", exact: true }).press("Enter");
  await expect(partOf(page, libraryTexts.contacts).getByRole("listitem")).toHaveCount(1);
});

test("a form that closes gives focus to a button above the window, and the page stays with it", async ({ page }) => {
  await openFilledLibrary(page, longLibrary);
  await page.setViewportSize(lowWindow);
  const edit = itemNamed(page, "Engineer at Example Works").button(libraryTexts.edit);
  await edit.press("Enter");
  const cancel = page.getByRole("button", { name: libraryTexts.cancel, exact: true });
  await cancel.focus();
  await cancel.evaluate((button) => {
    button.scrollIntoView({ block: "start", behavior: "instant" });
  });
  await expect(cancel).toBeInViewport();

  await cancel.press("Enter");

  await expect(edit).toBeFocused();
  await waitForTwoDrawings(page);
  await expect(edit).toBeInViewport();
});

/**
 * How the save of {@link openChangedForm} ends after the user went to another section, and what the page shows then.
 */
const endings = [
  {
    name: "ends well",
    end: (route: Route) => route.continue(),
    expectTold: (page: Page) => expect(page.getByText("Saved.", { exact: true })).toBeAttached(),
  },
  {
    name: "fails",
    end: (route: Route) => route.abort(),
    expectTold: (page: Page) =>
      expect(partOf(page, libraryTexts.contacts).getByRole("form").getByRole("alert")).toBeAttached(),
  },
] as const;

for (const { name, end, expectTold } of endings) {
  test(`a save that ${name} leaves focus and the view at the section the user went to`, async ({ page }) => {
    const { field } = await openChangedForm(page);
    const sent = new Promise<Route>((resolve) => {
      void page.route(/\/api\/library\/contacts\//u, resolve);
    });
    await field.press("Enter");
    const held = await sent;
    await linkTo(page, libraryTexts.work).click();
    await expectFocusOnHeading(page, libraryTexts.work);
    await expectAtTop(page, libraryTexts.work);

    await end(held);

    await expectTold(page);
    await waitForTwoDrawings(page);
    await expectFocusOnHeading(page, libraryTexts.work);
    await expectAtTop(page, libraryTexts.work);
  });
}
