import type { Page } from "@playwright/test";
import { isolatedName } from "../src/shared/i18n/isolated-name.ts";
import { expectFocusOn, tabThrough } from "./account.ts";
import type { FocusStop } from "./account.ts";
import { expect, test } from "./fixtures.ts";
import { addContact, itemNamed, libraryTexts, openNewLibrary, partOf, saveForm } from "./library.ts";
import type { TypedContact } from "./library.ts";

/**
 * One contact of each kind, in the order of the select.
 */
const everyKind: readonly TypedContact[] = [
  { kind: "E-mail", field: "E-mail address", value: "olena@example.test" },
  { kind: "Phone", field: "Phone number", value: "+380 44 000 00 00" },
  { kind: "LinkedIn", field: "Link address", value: "https://linkedin.example.test/in/olena" },
  { kind: "GitHub", field: "Link address", value: "https://github.example.test/olena" },
  { kind: "Website", field: "Link address", value: "https://olena.example.test/" },
  { kind: "Other", field: "Link address", value: "https://talks.example.test/олена", label: "Виступи 🎤" },
];

const textOf = ({ kind, label, value }: TypedContact): string => `${label ?? kind}${value}`;

/**
 * Sees that the list of contacts holds these contacts and no other one, in this order.
 *
 * @param page - The page of the test.
 * @param contacts - The contacts.
 */
const expectContacts = async (page: Page, contacts: readonly TypedContact[]): Promise<void> => {
  const items = partOf(page, libraryTexts.contacts).getByRole("listitem");

  await expect(items).toHaveCount(contacts.length);
  for (const [index, contact] of contacts.entries()) {
    await expect(items.nth(index)).toContainText(textOf(contact));
  }
};

test("a user deletes a contact with the keyboard, and it stays away after a reload", async ({ page }) => {
  const kept = { kind: "E-mail", field: "E-mail address", value: "olena@example.test" };
  const deleted = { kind: "Phone", field: "Phone number", value: "+380 44 000 00 00" };
  const name = `${deleted.kind} ${deleted.value}`;
  const question: FocusStop = {
    landmark: "main",
    role: "group",
    name: "Delete this contact? You cannot undo this. It also disappears from every resume that shows it.",
  };
  const confirm: FocusStop = { landmark: "main", role: "button", name: "Delete the contact" };
  const keep: FocusStop = { landmark: "main", role: "button", name: "Keep it" };
  await openNewLibrary(page);
  await addContact(page, kept);
  await addContact(page, deleted);

  await itemNamed(page, name).button(libraryTexts.delete).press("Enter");
  await expectFocusOn(page, question);
  await tabThrough(page, [confirm, keep]);
  await page.keyboard.press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "button", name: `${libraryTexts.delete} ${name}` });
  await expectContacts(page, [kept, deleted]);

  await page.keyboard.press("Enter");
  await expectFocusOn(page, question);
  await tabThrough(page, [confirm]);
  await page.keyboard.press("Enter");

  await expectFocusOn(page, { landmark: "main", role: "heading", name: libraryTexts.contacts });
  await expectContacts(page, [kept]);
  await page.reload();
  await expectContacts(page, [kept]);
});

test("a user moves a contact twice with the keyboard, and reads the order after a reload", async ({ page }) => {
  const contacts = everyKind.filter(({ kind }) => ["E-mail", "Phone", "Website"].includes(kind));
  await openNewLibrary(page);
  for (const contact of contacts) {
    await addContact(page, contact);
  }
  const name = "Website https://olena.example.test/";
  const moveUp = itemNamed(page, name).button(libraryTexts.moveUp);

  for (const place of ["now 2 of 3.", "now 1 of 3."]) {
    await moveUp.press("Enter");
    await expect(page.getByRole("status").filter({ hasText: `${isolatedName("Website")}: ${place}` })).toHaveCount(1);
    await expectFocusOn(page, { landmark: "main", role: "button", name: `${libraryTexts.moveUp} ${name}` });
  }

  await expect(moveUp).toHaveAttribute("aria-disabled", "true");
  const moved = contacts.toSorted((one, other) => Number(other.kind === "Website") - Number(one.kind === "Website"));
  await expectContacts(page, moved);
  await page.reload();
  await expectContacts(page, moved);
});

test("a user adds a contact of each kind, edits one, and reads them after a reload", async ({ page }) => {
  await openNewLibrary(page);
  await expect(partOf(page, libraryTexts.contacts).getByText(libraryTexts.noContacts, { exact: true })).toBeVisible();

  for (const contact of everyKind) {
    await addContact(page, contact);
  }
  await expectContacts(page, everyKind);

  const edited = { kind: "Phone", field: "Phone number", value: "+380 44 000 00 01" };
  await itemNamed(page, "Phone +380 44 000 00 00").button(libraryTexts.edit).press("Enter");
  await expectFocusOn(page, { landmark: "main", role: "combobox", name: "Kind" });
  await page.getByLabel(edited.field, { exact: true }).fill(edited.value);
  await saveForm(page);
  await expectFocusOn(page, { landmark: "main", role: "button", name: `Edit Phone ${edited.value}` });

  const after = everyKind.map((contact) => (contact.kind === "Phone" ? edited : contact));
  await expectContacts(page, after);
  await page.reload();

  await expectContacts(page, after);
  const links = partOf(page, libraryTexts.contacts).getByRole("link");
  await expect(links).toHaveText(after.slice(2).map(({ value }) => value));
});
