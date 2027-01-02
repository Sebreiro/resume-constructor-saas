import { expect, test, vi } from "vitest";
import { page } from "vitest/browser";
import { applyLibraryMock, mockFilledLibrary, useDeleteContact } from "@/api";
import type { ContactResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import { ItemSection } from "./item-section";
import { button, LibraryTestPage, renderWithLibrary, resizePage } from "./library-test-page";
import type { ListKind } from "./list-kind";

const order = vi.fn<(ids: readonly string[]) => Promise<void>>(() => Promise.resolve());

/**
 * The smallest list: contacts that are called by their number, which is not shown.
 */
const testKind: ListKind<ContactResponseDto> = {
  kind: "contact",
  look: "hiddenName",
  textOf: ({ value }) => <p>{value}</p>,
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: "Add one",
      nameOf: (_contact, number) => `Number ${String(number)}`,
      questionOf: ({ value }) => `Delete ${value}?`,
      confirmText: t("delete.confirmContact"),
    };
  },
  useListCalls: () => {
    const deleteContact = useDeleteContact();
    return { remove: (contactId, version) => deleteContact({ contactId, params: { version } }), order };
  },
};

const contactOf = (number: number, value: string): ContactResponseDto => ({
  id: `01980000-0000-7000-8000-00000000000${String(number)}`,
  version: 1,
  type: "Phone",
  value,
});

const [first, second] = [contactOf(1, "one"), contactOf(2, "two")];

/**
 * Renders a page with one list and waits for its add button.
 *
 * @param kind - What the list has of its own.
 * @param contacts - The stored items.
 * @returns The element of the page, and the reader of the announcement region.
 */
const renderList = async (kind: typeof testKind, ...contacts: readonly ContactResponseDto[]) => {
  const { screen } = await renderWithLibrary(
    <LibraryTestPage>
      {(shown) => <ItemSection page={shown} kind={kind} items={shown.library.contacts} />}
    </LibraryTestPage>,
    { library: { ...mockFilledLibrary, contacts: [...contacts] } },
  );
  await expect.element(button("Add one")).toBeVisible();

  return {
    container: screen.container,
    announced: () => screen.container.querySelector("[role='status']")?.textContent,
  };
};

const buttonsNow = (): string[] =>
  page
    .getByRole("button")
    .elements()
    .map((element) => element.textContent);

test("an empty list is its add button only", async () => {
  await renderList(testKind);

  expect(page.getByRole("list").elements()).toEqual([]);
  expect(buttonsNow()).toEqual(["Add one"]);
});

test("one item has no move buttons, and can be deleted", async () => {
  await renderList(testKind, first);

  await expect.element(page.getByRole("list")).toHaveAttribute("role", "list");
  expect(buttonsNow()).toEqual(["Edit", "Delete", "Add one"]);
});

test("two items have both move buttons, and a move sends the ids and says the place", async () => {
  const { announced } = await renderList(testKind, first, second);
  expect(buttonsNow()).toEqual([
    ...["Edit", "Move up", "Move down", "Delete"],
    ...["Edit", "Move up", "Move down", "Delete"],
    "Add one",
  ]);

  await button("Move down Number 1").click();

  await expect.poll(announced).toBe("Number 2: now 2 of 2.");
  expect(order.mock.lastCall?.[0]).toEqual([second.id, first.id]);
});

test("a kind that says a move in its own words is announced so", async () => {
  const { useTexts } = testKind;
  const movedText = (_contact: ContactResponseDto, position: number, total: number) =>
    `Place ${String(position)} of ${String(total)}`;
  const { announced } = await renderList(
    { ...testKind, useTexts: () => ({ ...useTexts(), movedText }) },
    first,
    second,
  );

  await button("Move up Number 2").click();

  await expect.poll(announced).toBe("Place 1 of 2");
});

test("an item that is its own name is called by its whole text", async () => {
  await renderList({ ...testKind, look: "plain" }, first, second);

  await expect.element(button("Edit one")).toBeVisible();
  await expect.element(button("Delete two")).toBeVisible();
});

test("an item with a heading is a list item, and its heading of level 3 names its buttons", async () => {
  await renderList({ ...testKind, look: "headed" }, first, second);

  const item = page.getByRole("list").getByRole("listitem").nth(1);
  await expect.element(item.getByRole("heading", { level: 3, name: "Number 2", exact: true })).toBeVisible();
  await expect.element(item.getByText("two", { exact: true })).toBeVisible();
  await expect.element(item.getByRole("button", { name: "Edit Number 2", exact: true })).toBeVisible();
});

test("the question is asked in the words of the kind, and the page waits while it sends", async () => {
  const { announced } = await renderList(testKind, first, second);
  await applyLibraryMock({ calls: { deleteContact: "failed" } });
  await button("Delete Number 2").click();
  const question = page.getByRole("group", { name: "Delete two?", exact: true });
  await expect.element(question).toHaveFocus();

  await button("Delete the contact").click();

  await expect.element(question.getByRole("alert")).toHaveTextContent("The server failed to answer. Try again.");
  await applyLibraryMock({ calls: { deleteContact: "ok" } });
  await button("Delete the contact").click();
  await expect.poll(announced).toBe("Deleted.");
  await waitForArrival();
  expect(buttonsNow()).toEqual(["Edit", "Delete", "Add one"]);
});

test("a name of 200 characters without a space stays inside the question at 320 pixels", async () => {
  await resizePage(320);
  const long = "W".repeat(200);
  await renderList({ ...testKind, textOf: () => null }, contactOf(1, long));
  await button("Delete Number 1").click();
  const question = page.getByRole("group", { name: `Delete ${long}?`, exact: true });
  await expect.element(question).toBeVisible();

  const card = page.getByRole("list").element().getBoundingClientRect();
  const right = Math.max(
    ...[...question.element().querySelectorAll("*")].map((part) => {
      const range = document.createRange();
      range.selectNodeContents(part);
      return range.getBoundingClientRect().right;
    }),
  );

  expect(right).toBeLessThanOrEqual(card.right - 16);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
});
