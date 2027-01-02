import type { Locator, Page } from "@playwright/test";
import { expectFocusOn, makeVerifiedAccount, signOut, submitSignInForm, testPassword } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { openFilledLibrary } from "./library-content.ts";
import type { LibraryContent } from "./library-content.ts";
import {
  addBullet,
  addContact,
  bulletArea,
  bulletField,
  bulletsOf,
  deleteItem,
  expectText,
  inMain,
  itemNamed,
  libraryPath,
  libraryTexts,
  openLibrary,
  openNewBullet,
  partOf,
  pressDelete,
  saveForm,
} from "./library.ts";
import type { ReadText } from "./library.ts";

const messages = {
  itemGone:
    "This is no longer in your library, so your text cannot be saved. Copy what you still need, then press Cancel.",
  parentGone:
    "This belongs to something that is no longer in your library, so your text cannot be saved. " +
    "Copy what you still need, then press Cancel.",
  deleteChanged: "This was changed in another tab or on another device. Read it again above before you delete it.",
  lastRole:
    "This is the only role of the job, so it cannot be deleted. Delete the whole job, or add another role first.",
  listChanged:
    "This list was changed in another tab or on another device. It is now shown as it is saved. " +
    "Move the item again if you still want to.",
  deleted: "Deleted.",
} as const;

const emailField = "E-mail address";

const [company, title, earlierTitle] = ["Example Works", "Senior engineer", "Engineer"] as const;

const ledATeam = [
  { text: "Led a ", bold: false },
  { text: "team", bold: true },
  { text: " of people", bold: false },
] as const;

const teamText = "Led a team of people";

/**
 * Gives the stored bullet as a person reads it, with its one bold word.
 *
 * @param more - The words that were typed at its end.
 * @returns The text, its bold word and no link.
 */
const teamBullet = (more = ""): ReadText => ({ text: `${teamText}${more}`, bold: ["team"], links: [] });

const jobWithBullet = {
  jobs: [{ company, roles: [{ title, start: "2020", bullets: [ledATeam] }] }],
} as const;

/**
 * The form that is open on the page.
 *
 * @param page - The page of the test.
 * @returns The form.
 */
const formOf = (page: Page): Locator => page.getByRole("main").getByRole("form");

/**
 * The stored item a conflict shows in the open form.
 *
 * @param page - The page of the test.
 * @returns The block.
 */
const savedNowOf = (page: Page): Locator =>
  formOf(page).getByRole("group", { name: libraryTexts.savedNow, exact: true });

const contactsOf = (page: Page): Locator => partOf(page, libraryTexts.contacts).getByRole("listitem");

/**
 * Fills a library and opens it in two tabs of one browser.
 *
 * @param page - The first tab.
 * @param content - What the library holds.
 * @returns The second tab.
 */
const openInTwoTabs = async (page: Page, content: LibraryContent): Promise<Page> => {
  await openFilledLibrary(page, content);
  const otherPage = await page.context().newPage();
  await openLibrary(otherPage);

  return otherPage;
};

/**
 * Opens the form of a stored e-mail address and types another one. Nothing is saved.
 *
 * @param page - The page of the test.
 * @param from - The stored address.
 * @param to - The address to type.
 */
const typeEmail = async (page: Page, from: string, to: string): Promise<void> => {
  await itemNamed(page, `E-mail ${from}`).button(libraryTexts.edit).press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "combobox", name: "Kind" });
  await page.getByLabel(emailField, { exact: true }).fill(to);
};

/**
 * Opens the form of the first bullet and types more words at its end. Nothing is saved.
 *
 * @param page - The page of the test.
 * @param more - The words.
 */
const typeAtBullet = async (page: Page, more: string): Promise<void> => {
  await itemNamed(page, "Bullet 1").button(libraryTexts.edit).press("Enter");
  await expectFocusOn(page, bulletField.area);
  await page.keyboard.type(more);
};

/**
 * Sees that the open form keeps what was typed for an item that is gone and cannot be saved, and closes it with
 * "Cancel".
 *
 * @param page - The page of the test.
 * @param message - What the form says.
 */
const cancelGoneForm = async (page: Page, message: string): Promise<void> => {
  const save = formOf(page).getByRole("button", { name: libraryTexts.save, exact: true });

  await expect(formOf(page).getByRole("alert")).toHaveText(message);
  await expect(save).toHaveAttribute("aria-disabled", "true");
  await expect(savedNowOf(page)).toHaveCount(0);
  await formOf(page).getByRole("button", { name: libraryTexts.cancel, exact: true }).press("Enter");
  await expect(formOf(page)).toHaveCount(0);
};

test("a contact that was changed in the other tab is never saved over unseen, whichever text is kept", async ({
  page,
}) => {
  const otherPage = await openInTwoTabs(page, { contacts: [{ type: "Email", value: "first@example.test" }] });
  const saved = savedNowOf(page);
  const alert = formOf(page).getByRole("alert");

  await typeEmail(page, "first@example.test", "mine@example.test");
  await typeEmail(otherPage, "first@example.test", "theirs@example.test");
  await saveForm(otherPage);
  await page.keyboard.press("Enter");
  await expect(alert).toHaveText(libraryTexts.changed);
  await expect(saved).toContainText("theirs@example.test");
  await expect(page.getByLabel(emailField, { exact: true })).toHaveValue("mine@example.test");
  await page.keyboard.press("Enter");
  await expect(saved).toContainText("theirs@example.test");
  await saved.getByRole("button", { name: libraryTexts.useSaved, exact: true }).press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "button", name: "Edit E-mail theirs@example.test" });
  await expect(contactsOf(page)).toHaveCount(1);

  await typeEmail(page, "theirs@example.test", "mine@example.test");
  await typeEmail(otherPage, "theirs@example.test", "second@example.test");
  await saveForm(otherPage);
  await page.keyboard.press("Enter");
  await expect(saved).toContainText("second@example.test");
  await typeEmail(otherPage, "second@example.test", "third@example.test");
  await saveForm(otherPage);
  const saveMine = saved.getByRole("button", { name: libraryTexts.saveMine, exact: true });
  await saveMine.press("Enter");
  await expect(saved).toContainText("third@example.test");
  await expect(alert).toHaveText(libraryTexts.changed);
  await expectFocusOn(page, { landmark: "main", role: "button", name: libraryTexts.saveMine });
  await saveMine.press("Enter");

  await expectFocusOn(page, { landmark: "main", role: "button", name: "Edit E-mail mine@example.test" });
  await otherPage.reload();
  await expect(contactsOf(otherPage)).toHaveCount(1);
  await expect(contactsOf(otherPage)).toContainText("mine@example.test");
});

test("a bullet that was changed in the other tab keeps its bold words, whichever text is kept", async ({ page }) => {
  const otherPage = await openInTwoTabs(page, jobWithBullet);
  let stored = "";

  for (const { button, theirs, mine, keepsMine } of [
    { button: libraryTexts.useSaved, theirs: " in Kyiv", mine: " in Riga", keepsMine: false },
    { button: libraryTexts.saveMine, theirs: " and Lisbon", mine: " and Porto", keepsMine: true },
  ] as const) {
    await typeAtBullet(page, mine);
    await typeAtBullet(otherPage, theirs);
    await saveForm(otherPage);
    await page.keyboard.press("Enter");

    await expect(formOf(page).getByRole("alert")).toHaveText(libraryTexts.changed);
    await expectText(savedNowOf(page).getByRole("paragraph").last(), teamBullet(stored + theirs));
    await expectText(bulletArea(page), teamBullet(stored + mine));
    await savedNowOf(page).getByRole("button", { name: button, exact: true }).press("Enter");

    await expectFocusOn(page, { landmark: "main", role: "button", name: "Edit Bullet 1" });
    stored += keepsMine ? mine : theirs;
    await otherPage.reload();
    for (const tab of [page, otherPage]) {
      await expectText(bulletsOf(tab).getByRole("paragraph"), teamBullet(stored));
    }
  }
});

test("the same change in both tabs leaves nothing to choose", async ({ page }) => {
  const otherPage = await openInTwoTabs(page, jobWithBullet);

  await typeAtBullet(page, " in Kyiv");
  await typeAtBullet(otherPage, " in Kyiv");
  await saveForm(otherPage);
  await saveForm(page);

  await expectFocusOn(page, { landmark: "main", role: "button", name: "Edit Bullet 1" });
  await expect(page.getByRole("main").getByRole("alert")).toHaveCount(0);
  await expectText(bulletsOf(page).getByRole("paragraph"), teamBullet(" in Kyiv"));
});

test("the form of an item that the other tab deleted keeps its text until Cancel, also out of a conflict", async ({
  page,
}) => {
  const otherPage = await openInTwoTabs(page, {
    ...jobWithBullet,
    contacts: [{ type: "Email", value: "first@example.test" }],
  });

  await typeEmail(page, "first@example.test", "mine@example.test");
  await deleteItem(otherPage, "E-mail first@example.test", "Delete the contact");
  await page.keyboard.press("Enter");
  await expect(formOf(page).getByRole("alert")).toHaveText(messages.itemGone);
  await expect(page.getByLabel(emailField, { exact: true })).toHaveValue("mine@example.test");
  await cancelGoneForm(page, messages.itemGone);
  await expect(page.getByText(libraryTexts.noContacts, { exact: true })).toBeVisible();

  await typeAtBullet(page, " in Riga");
  await typeAtBullet(otherPage, " in Kyiv");
  await saveForm(otherPage);
  await page.keyboard.press("Enter");
  await expect(savedNowOf(page)).toContainText(`${teamText} in Kyiv`);
  await deleteItem(otherPage, "Bullet 1", "Delete the bullet");
  await savedNowOf(page).getByRole("button", { name: libraryTexts.saveMine, exact: true }).press("Enter");
  await expect(formOf(page).getByRole("alert")).toHaveText(messages.itemGone);
  await expectFocusOn(page, { landmark: "main", role: "button", name: libraryTexts.save });
  await expectText(bulletArea(page), teamBullet(" in Riga"));
  await cancelGoneForm(page, messages.itemGone);
  await expect(bulletsOf(page)).toHaveCount(0);
});

test("a bullet for a role and a role for a job that the other tab deleted keep their text until Cancel", async ({
  page,
}) => {
  const otherPage = await openInTwoTabs(page, {
    jobs: [
      {
        company,
        roles: [
          { title, start: "2020" },
          { title: earlierTitle, start: "2018", end: "2019" },
        ],
      },
    ],
  });
  const roles = partOf(page, libraryTexts.work).getByRole("heading", { level: 4 });

  await openNewBullet(page, earlierTitle);
  await page.keyboard.type("Led a team");
  await deleteItem(otherPage, earlierTitle, "Delete the role");
  await page.keyboard.press("Enter");
  await expect(formOf(page).getByRole("alert")).toHaveText(messages.parentGone);
  await expect(bulletArea(page)).toHaveText("Led a team");
  await cancelGoneForm(page, messages.parentGone);
  await expect(roles).toHaveText([title]);

  await itemNamed(page, company).button(libraryTexts.addRole).press("Enter");
  await page.getByLabel("Role title", { exact: true }).fill("Director");
  await page.getByLabel("Start year", { exact: true }).fill("2022");
  await page.getByLabel("I work here now", { exact: true }).press("Space");
  await deleteItem(otherPage, company, "Delete the job");
  await page.getByLabel("Role title", { exact: true }).press("Enter");
  await expect(formOf(page).getByRole("alert")).toHaveText(messages.parentGone);
  await expect(page.getByLabel("Role title", { exact: true })).toHaveValue("Director");
  await cancelGoneForm(page, messages.parentGone);
  await expect(page.getByText(libraryTexts.noJobs, { exact: true })).toBeVisible();
});

test("a skill for a group that the other tab deleted keeps its text until Cancel", async ({ page }) => {
  const group = "Design tools";
  const otherPage = await openInTwoTabs(page, { skillGroups: [{ name: group, skills: ["Drawing"] }] });
  const skill = page.getByLabel("Skill", { exact: true });

  await itemNamed(page, group).button(libraryTexts.addSkill).press("Enter");
  await expectFocusOn(page, inMain("textbox", "Skill"));
  await page.keyboard.type("Sketching");
  await deleteItem(otherPage, group, "Delete the group");
  await page.keyboard.press("Enter");
  await expect(formOf(page).getByRole("alert")).toHaveText(messages.parentGone);
  await expect(skill).toHaveValue("Sketching");
  await cancelGoneForm(page, messages.parentGone);

  await expectFocusOn(page, inMain("heading", libraryTexts.skills));
  await expect(page.getByText(libraryTexts.noSkills, { exact: true })).toBeVisible();
  await expect(page.getByRole("main")).not.toContainText("Sketching");
});

test("a delete asks again when the item was changed, and is done when it is already gone", async ({ page }) => {
  const otherPage = await openInTwoTabs(page, {
    ...jobWithBullet,
    contacts: [{ type: "Email", value: "first@example.test" }],
  });
  const main = page.getByRole("main");

  await typeAtBullet(otherPage, " in Kyiv");
  await saveForm(otherPage);
  await pressDelete(page, "Bullet 1", "Delete the bullet");
  await expect(main.getByRole("alert")).toHaveText(messages.deleteChanged);
  await expect(bulletsOf(page)).toContainText(`${teamText} in Kyiv`);
  await page.getByRole("button", { name: "Delete the bullet", exact: true }).press("Enter");
  await expect(bulletsOf(page)).toHaveCount(0);
  await otherPage.reload();
  await expect(partOf(otherPage, libraryTexts.work).getByText("No bullets yet.")).toBeVisible();

  await deleteItem(otherPage, "E-mail first@example.test", "Delete the contact");
  await deleteItem(page, "E-mail first@example.test", "Delete the contact");
  await expect(page.getByText(libraryTexts.noContacts, { exact: true })).toBeVisible();
  await expect(main.getByRole("status").filter({ hasText: messages.deleted })).toHaveCount(1);
  await expect(main.getByRole("alert")).toHaveCount(0);
});

test("a move in a list that the other tab changed shows the stored list and says so", async ({ page }) => {
  const otherPage = await openInTwoTabs(page, {
    contacts: [
      { type: "Email", value: "first@example.test" },
      { type: "Email", value: "second@example.test" },
    ],
    jobs: [
      {
        company,
        roles: [
          { title, start: "2020", bullets: [ledATeam, [{ text: "Wrote a guide", bold: false }]] },
          { title: earlierTitle, start: "2018", end: "2019" },
        ],
      },
    ],
  });
  const contacts = partOf(page, libraryTexts.contacts);
  const move = (item: string) => itemNamed(page, item).button(libraryTexts.moveUp).press("Enter");

  await addContact(otherPage, { kind: "E-mail", field: emailField, value: "third@example.test" });
  await move("E-mail second@example.test");
  await expect(contactsOf(page).nth(1).getByRole("alert")).toHaveText(messages.listChanged);
  await expect(contactsOf(page)).toContainText(["first@", "second@", "third@"]);
  await move("E-mail second@example.test");
  await expect(contactsOf(page)).toContainText(["second@", "first@", "third@"]);
  await expect(page.getByRole("main").getByRole("alert")).toHaveCount(0);

  await otherPage.reload();
  await deleteItem(otherPage, "E-mail third@example.test", "Delete the contact");
  await move("E-mail third@example.test");
  await expect(contacts.getByRole("alert")).toHaveText(messages.listChanged);
  await expect(contactsOf(page).getByRole("alert")).toHaveCount(0);
  await expect(contactsOf(page)).toContainText(["second@", "first@"]);

  await deleteItem(otherPage, title, "Delete the role");
  await move("Bullet 2");
  const card = page.getByRole("group", { name: company, exact: true });
  await expect(card.getByRole("alert")).toHaveText(messages.listChanged);
  await expect(card.getByRole("heading", { level: 4 })).toHaveText([earlierTitle]);
  await expect(page.getByRole("main").getByRole("alert")).toHaveCount(1);
});

test("the role that the other tab left as the only one of its job cannot be deleted", async ({ page }) => {
  const otherPage = await openInTwoTabs(page, {
    jobs: [
      {
        company,
        roles: [
          { title, start: "2020" },
          { title: earlierTitle, start: "2018", end: "2019" },
        ],
      },
    ],
  });
  const roles = partOf(page, libraryTexts.work).getByRole("heading", { level: 4 });

  await deleteItem(otherPage, earlierTitle, "Delete the role");
  await pressDelete(page, title, "Delete the role");

  await expect(page.getByRole("main").getByRole("alert")).toHaveText(messages.lastRole);
  await expect(page.getByRole("button", { name: "Delete the role", exact: true })).toHaveAttribute(
    "aria-disabled",
    "true",
  );
  await page.getByRole("button", { name: "Keep it", exact: true }).press("Enter");
  await expect(roles).toHaveText([title]);
  await page.reload();
  await expect(roles).toHaveText([title]);
});

test("a first profile that both tabs write is saved once, with the other one shown before it is replaced", async ({
  page,
}) => {
  const otherPage = await openInTwoTabs(page, {});
  for (const [tab, name] of [
    [page, "Olena Linn"],
    [otherPage, "Olena Kovalchuk"],
  ] as const) {
    await tab.getByRole("button", { name: "Add your profile", exact: true }).press("Enter");
    await tab.getByLabel("Full name", { exact: true }).fill(name);
  }

  await saveForm(otherPage);
  await page.keyboard.press("Enter");
  await expect(formOf(page).getByRole("alert")).toHaveText(libraryTexts.changed);
  await expect(savedNowOf(page).getByRole("definition")).toHaveText(["Olena Kovalchuk"]);
  await savedNowOf(page).getByRole("button", { name: libraryTexts.saveMine, exact: true }).press("Enter");

  await expectFocusOn(page, { landmark: "main", role: "button", name: "Edit Profile" });
  await otherPage.reload();
  await expect(partOf(otherPage, libraryTexts.profile).getByRole("definition")).toHaveText(["Olena Linn"]);
});

/**
 * Reads the library of the account that is signed in, as the server answers it.
 *
 * @param page - A page of the signed-in user.
 * @returns The text of the answer.
 */
const readStoredLibrary = (page: Page): Promise<string> =>
  page.evaluate(async () => {
    const answer = await fetch("/api/library");
    return answer.text();
  });

const typedForFirst = "typed for the first account";

for (const { form, open } of [
  {
    form: "a new job",
    open: async (page: Page) => {
      await page.getByRole("button", { name: libraryTexts.addJob, exact: true }).press("Enter");
      await page.getByLabel("Role title", { exact: true }).fill(title);
      await page.getByLabel("Start year", { exact: true }).fill("2022");
      await page.getByLabel("I work here now", { exact: true }).press("Space");
      await page.getByLabel("Company", { exact: true }).fill(typedForFirst);
    },
  },
  {
    form: "a new bullet",
    open: async (page: Page) => {
      await openNewBullet(page, title);
      await page.keyboard.type(typedForFirst);
    },
  },
  { form: "a stored bullet", open: (page: Page) => typeAtBullet(page, ` ${typedForFirst}`) },
] as const) {
  test(`the form of ${form} of one account saves nothing into the library of another one`, async ({ page }) => {
    const secondAddress = await makeVerifiedAccount(page);
    const firstAddress = await openFilledLibrary(page, jobWithBullet);
    const storedFirst = await readStoredLibrary(page);
    await open(page);
    const otherPage = await page.context().newPage();
    await openLibrary(otherPage);
    await signOut(otherPage);
    await submitSignInForm(otherPage, secondAddress, testPassword);
    await expect(otherPage.getByText(libraryTexts.noJobs, { exact: true })).toBeVisible();
    const storedSecond = await readStoredLibrary(otherPage);

    await page.keyboard.press("Enter");

    await expectFocusOn(page, { landmark: "main", role: "heading", name: libraryTexts.title });
    await expect(page.getByText(libraryTexts.noJobs, { exact: true })).toBeVisible();
    await expect(formOf(page)).toHaveCount(0);
    await expect(page.getByRole("main").getByRole("alert")).toHaveCount(0);
    await expect(page.getByRole("main")).not.toContainText(typedForFirst);
    await expect(page.getByRole("main")).not.toContainText(company);
    expect(await readStoredLibrary(page)).toBe(storedSecond);

    await signOut(page);
    await submitSignInForm(page, firstAddress, testPassword);
    await expect(page.getByRole("group", { name: company, exact: true })).toBeVisible();
    expect(await readStoredLibrary(page)).toBe(storedFirst);
  });
}

/**
 * Looks for a text in everything the browser keeps for the page: the document with the values of its fields, both
 * storages, the cookies, the state of the history entry, and the names of its databases and caches.
 *
 * @param page - The page of the test.
 * @param text - The text.
 * @returns The places that hold the text, and each database or cache the page has.
 */
const findLeftText = (page: Page, text: string): Promise<readonly string[]> =>
  page.evaluate(async (typed) => {
    const places = {
      document: document.documentElement.outerHTML,
      fields: [...document.querySelectorAll("input, textarea")].map((field) => (field as HTMLInputElement).value),
      localStorage: Object.entries(window.localStorage),
      sessionStorage: Object.entries(window.sessionStorage),
      cookies: document.cookie,
      history: window.history.state as unknown,
      address: window.location.href,
    };
    const databases = (await indexedDB.databases()).map(({ name }) => `database ${name ?? ""}`);
    const kept = (await caches.keys()).map((name) => `cache ${name}`);
    return [
      ...Object.entries(places)
        .filter(([, held]) => JSON.stringify(held).includes(typed))
        .map(([place]) => place),
      ...databases,
      ...kept,
    ];
  }, text);

test("a text that was typed when the other tab ended the session is nowhere after the next sign-in", async ({
  page,
}) => {
  const address = await openFilledLibrary(page, jobWithBullet);
  const typed = "unsaved words of a person who left";
  await typeAtBullet(page, ` ${typed}`);
  expect(await findLeftText(page, typed), "the search finds the text while the form is open").toEqual(["document"]);
  const otherPage = await page.context().newPage();
  await openLibrary(otherPage);
  await signOut(otherPage);

  await page.keyboard.press("Enter");

  await expect(page).toHaveURL(`/sign-in?returnTo=${encodeURIComponent(libraryPath)}`);
  await expect(page.getByLabel("Password", { exact: true })).toBeVisible();
  await expect(page.getByRole("main").getByRole("alert")).toHaveCount(0);
  expect(await findLeftText(page, typed)).toEqual([]);

  await submitSignInForm(page, address, testPassword);

  await expect(page).toHaveURL(libraryPath);
  await expectText(bulletsOf(page).getByRole("paragraph"), teamBullet());
  await expect(formOf(page)).toHaveCount(0);
  expect(await findLeftText(page, typed)).toEqual([]);
});

/**
 * The second reload is the one of the browser and not one of a script: once the user has answered "stay", Firefox takes
 * no reload from a script any more.
 */
test("a changed form holds a link, Back and a reload, and never the sign-out", async ({ page }) => {
  await openFilledLibrary(page, jobWithBullet);
  const header = page.getByRole("banner");
  const typed = " in Riga";
  const saveStop = { landmark: "main", role: "button", name: libraryTexts.save } as const;
  const questions: string[] = [];
  let leaves = false;
  page.on("dialog", (dialog) => {
    questions.push(dialog.type());
    void (leaves ? dialog.accept() : dialog.dismiss());
  });
  await header.getByRole("link", { name: "Account", exact: true }).click();
  await expect(page).toHaveURL("/account");
  await header.getByRole("link", { name: "Library", exact: true }).click();
  await typeAtBullet(page, typed);

  await header.getByRole("link", { name: "Account", exact: true }).click();
  await expect(formOf(page).getByRole("alert")).toHaveText(libraryTexts.finishFirst);
  await expectFocusOn(page, saveStop);
  await bulletArea(page).focus();
  await page.evaluate(() => {
    window.history.back();
  });
  await expectFocusOn(page, saveStop);
  await expect(page).toHaveURL(libraryPath);
  expect(questions).toEqual([]);

  await page.evaluate(() => {
    window.location.reload();
  });
  await expect.poll(() => questions).toEqual(["beforeunload"]);
  await expect(bulletArea(page)).toHaveText(`${teamText}${typed}`);
  leaves = true;
  await page.reload();
  await expectText(bulletsOf(page).getByRole("paragraph"), teamBullet());
  expect(questions).toEqual(["beforeunload", "beforeunload"]);

  await typeAtBullet(page, typed);
  await signOut(page);
  await expect(page.getByLabel("Password", { exact: true })).toBeVisible();
  expect(questions).toHaveLength(2);
  expect(await findLeftText(page, typed)).toEqual([]);
});

test("a list keeps what both tabs added to it", async ({ page }) => {
  const otherPage = await openInTwoTabs(page, jobWithBullet);

  await addBullet(otherPage, title, "Wrote a guide");
  await addBullet(page, title, "Held a talk");

  await expect(bulletsOf(page).getByRole("paragraph")).toHaveText([teamText, "Wrote a guide", "Held a talk"]);
});
