import type { Page } from "@playwright/test";
import { expectFocusOn, makeVerifiedAccount, signIn, signOut, testPassword } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { addContact, itemNamed, libraryTexts, openLibrary, openNewLibrary, partOf, saveForm } from "./library.ts";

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
} as const;

const secondEmail = "lin.second@example.test";

const contactField = "E-mail address";

/**
 * Adds a job to the library of the signed-in user by the API, as the app sends it: the page has no form for one yet.
 *
 * @param page - A page of the signed-in user.
 */
const addJob = async (page: Page): Promise<void> => {
  const status = await page.evaluate(
    async ({ company, role }) => {
      const answer = await fetch("/api/library");
      const { libraryId } = (await answer.json()) as { readonly libraryId: string };
      const added = await fetch("/api/library/jobs", {
        method: "POST",
        headers: { "Content-Type": "application/json", "X-RC-Request": "1" },
        body: JSON.stringify({ libraryId, company, role: { title: role, start: "2021-03" } }),
      });
      return added.status;
    },
    { company: first.company, role: first.role },
  );

  expect(status).toBe(200);
};

/**
 * Writes down every text of the first user that a page shows from now on, also one that stands there for a moment.
 *
 * @param page - The page to watch, before the next address is opened in it.
 * @returns A function that reads the texts the page of that moment has shown since it was opened.
 */
const watchForFirstUser = async (page: Page): Promise<() => Promise<readonly string[]>> => {
  await page.addInitScript((words) => {
    const seen = new Set<string>();
    Object.assign(window, { seenOfFirstUser: seen });
    new MutationObserver(() => {
      const text = document.documentElement.textContent;
      words.filter((word) => text.includes(word)).forEach((word) => seen.add(word));
    }).observe(document, { childList: true, subtree: true, characterData: true });
  }, Object.values(first));

  return () =>
    page.evaluate(() => [...(window as unknown as { readonly seenOfFirstUser: Set<string> }).seenOfFirstUser]);
};

const expectEmptyLibrary = async (page: Page): Promise<void> => {
  for (const [part, text] of [
    [libraryTexts.profile, libraryTexts.noName],
    [libraryTexts.contacts, libraryTexts.noContacts],
    [libraryTexts.work, libraryTexts.noJobs],
  ] as const) {
    await expect(partOf(page, part).getByText(text, { exact: true })).toBeVisible();
  }
  await expect(page.getByRole("main").getByRole("listitem")).toHaveCount(0);
};

test("the next user of a browser sees an empty library and no word of the one before", async ({ page }) => {
  const secondAddress = await makeVerifiedAccount(page);
  await openNewLibrary(page);
  await page.getByRole("button", { name: "Add your profile", exact: true }).press("Enter");
  await page.getByLabel("Full name", { exact: true }).fill(first.name);
  await saveForm(page);
  await addContact(page, { kind: "E-mail", field: contactField, value: first.email });
  await addContact(page, { kind: "Other", field: "Link address", value: first.link, label: first.label });
  await addJob(page);
  await page.reload();
  const contacts = partOf(page, libraryTexts.contacts);
  await expect(contacts.getByRole("listitem")).toHaveCount(2);
  await expect(partOf(page, libraryTexts.profile).getByText(first.name, { exact: true })).toBeVisible();
  await expect(page.getByText(libraryTexts.noJobs, { exact: true })).toHaveCount(0);

  await signOut(page);
  await expect(page.getByRole("main")).not.toContainText(first.name);
  const seen = await watchForFirstUser(page);
  await signIn(page, secondAddress, testPassword);
  await page.getByRole("banner").getByRole("link", { name: "Library", exact: true }).click();

  await expectEmptyLibrary(page);
  expect(await seen()).toEqual([]);
  await openLibrary(page);
  await expectEmptyLibrary(page);
  expect(await seen()).toEqual([]);
});

test("after another user signed in, a page that is still open shows the library of the new one only", async ({
  page,
  context,
}) => {
  const secondAddress = await makeVerifiedAccount(page);
  const firstAddress = await openNewLibrary(page);
  await addContact(page, { kind: "E-mail", field: contactField, value: first.email });
  const otherPage = await context.newPage();
  await openLibrary(otherPage);
  await signOut(otherPage);
  await signIn(otherPage, secondAddress, testPassword);
  await openLibrary(otherPage);
  await addContact(otherPage, { kind: "E-mail", field: contactField, value: secondEmail });

  await itemNamed(page, `E-mail ${first.email}`).button(libraryTexts.delete).press("Enter");
  await page.getByRole("button", { name: "Delete the contact", exact: true }).press("Enter");

  await expectFocusOn(page, { landmark: "main", role: "heading", name: libraryTexts.title });
  const items = partOf(page, libraryTexts.contacts).getByRole("listitem");
  await expect(items).toHaveCount(1);
  await expect(items).toContainText(secondEmail);
  const main = page.getByRole("main");
  await expect(main).not.toContainText(first.email);
  await expect(main.getByRole("alert")).toHaveCount(0);
  await expect(main.getByRole("status").filter({ hasText: /\S/u })).toHaveCount(0);

  await signOut(page);
  await signIn(page, firstAddress, testPassword);
  await openLibrary(page);
  await expect(items).toHaveCount(1);
  await expect(items).toContainText(first.email);
});
