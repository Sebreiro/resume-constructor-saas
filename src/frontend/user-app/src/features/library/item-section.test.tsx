import { expect, test, vi } from "vitest";
import { page } from "vitest/browser";
import { applyLibraryMock, mockFilledLibrary, useDeleteContact } from "@/api";
import type { ContactResponseDto } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import { ItemSection } from "./item-section";
import type { ListOwner } from "./item-section";
import {
  button,
  gapBetween,
  LibraryTestPage,
  phoneWidth,
  renderWithLibrary,
  resizePage,
  testContact,
} from "./library-test-page";
import type { ListCalls, ListKind } from "./list-kind";
import { wholeQuestion } from "./section-cases";

const order = vi.fn<ListCalls["order"]>(() => Promise.resolve());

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
    return { remove: (contactId, params) => deleteContact({ contactId, params }), order };
  },
};

const [first, second] = [testContact(1, "one"), testContact(2, "two")];

/**
 * Renders a page with one list and waits for its first button.
 *
 * @param kind - What the list has of its own.
 * @param contacts - The stored items.
 * @param owner - The item the list stands in.
 * @returns The element of the page, and the reader of the announcement region.
 */
const renderListOf = async (kind: typeof testKind, contacts: readonly ContactResponseDto[], owner?: ListOwner) => {
  const { screen } = await renderWithLibrary(
    <LibraryTestPage>
      {(shown) => <ItemSection page={shown} kind={kind} items={shown.library.contacts} owner={owner} />}
    </LibraryTestPage>,
    { library: { ...mockFilledLibrary, contacts: [...contacts] } },
  );
  await expect.element(page.getByRole("button").first()).toBeVisible();

  return {
    container: screen.container,
    announced: () => screen.container.querySelector("[role='status']")?.textContent,
  };
};

const renderList = (kind: typeof testKind, ...contacts: readonly ContactResponseDto[]) => renderListOf(kind, contacts);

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

  await expect.poll(announced).toBe(`${isolatedName("Number 2")}: now 2 of 2.`);
  expect(order.mock.lastCall).toEqual([{ ids: [second.id, first.id] }, mockFilledLibrary.libraryId]);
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
  const question = page.getByRole("group", { name: wholeQuestion("Delete two?"), exact: true });
  await expect.element(question).toHaveFocus();

  await button("Delete the contact").click();

  await expect.element(question.getByRole("alert")).toHaveTextContent("The server failed to answer. Try again.");
  await applyLibraryMock({ calls: { deleteContact: "ok" } });
  await button("Delete the contact").click();
  await expect.poll(announced).toBe("Deleted.");
  await expect.poll(buttonsNow).toEqual(["Edit", "Delete", "Add one"]);
  await waitForArrival();
  expect(buttonsNow()).toEqual(["Edit", "Delete", "Add one"]);
});

test("a name of 200 characters without a space stays inside the question at 320 pixels", async () => {
  await resizePage(phoneWidth);
  const long = "W".repeat(200);
  await renderList({ ...testKind, textOf: () => null }, testContact(1, long));
  await button("Delete Number 1").click();
  const question = page.getByRole("group", { name: wholeQuestion(`Delete ${long}?`), exact: true });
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
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(phoneWidth);
});

const owner: ListOwner = { id: "01980000-0000-7000-8000-000000000099", name: "Example Works" };

const inCard: typeof testKind = {
  ...testKind,
  useTexts: () => ({ ...testKind.useTexts(), emptyText: "None yet" }),
};

test("an empty list in a card says so 16 pixels above its add button, which names the card", async () => {
  await renderListOf(inCard, [], owner);

  await expect.element(page.getByText("None yet", { exact: true })).toBeVisible();

  expect(gapBetween(page.getByText("None yet", { exact: true }), button("Add one Example Works"))).toBe(16);
  expect(page.getByRole("list").elements()).toEqual([]);
});

test("a move of a list in a card is sent with the id of what it stands in", async () => {
  await renderListOf(inCard, [first, second], owner);

  await button("Move down Number 1").click();

  await expect.poll(() => order.mock.lastCall).toEqual([{ ids: [second.id, first.id] }, owner.id]);
  await expect.element(page.getByText("None yet", { exact: true })).not.toBeInTheDocument();
});

test("a heading in a card has level 4", async () => {
  await renderListOf({ ...inCard, look: "headed" }, [first], owner);

  await expect.element(page.getByRole("heading", { level: 4, name: "Number 1", exact: true })).toBeVisible();
});

const groups: typeof testKind = {
  ...inCard,
  look: "group",
  listOf: (_page, { value }) => <p>Under {value}</p>,
};

test("each group of the page is a card of its own, which keeps what stands in it under the open form", async () => {
  await renderListOf(groups, [first, second]);
  const card = page.getByRole("group", { name: "Number 1", exact: true });
  await expect.element(card.getByRole("heading", { level: 3, name: "Number 1", exact: true })).toBeVisible();
  await expect.element(card.getByText("Under one", { exact: true })).toBeVisible();
  expect(gapBetween(card, page.getByRole("group", { name: "Number 2", exact: true }))).toBe(16);
  expect(page.getByRole("list").elements()).toEqual([]);

  await button("Edit Number 1").click();

  await expect.element(button("Edit Number 1")).not.toBeInTheDocument();
  await expect.element(card.getByText("Under one", { exact: true })).toBeVisible();
  await expect.element(button("Edit Number 2")).toBeVisible();
});

const hasLineAbove = (part: Element): boolean => getComputedStyle(part).borderTopWidth === "1px";

test("groups in a card have level 4 and a line above each and above the add button", async () => {
  const { container } = await renderListOf(groups, [first, second], owner);

  await expect.element(page.getByRole("heading", { level: 4, name: "Number 2", exact: true })).toBeVisible();

  const lines = [...container.querySelectorAll("div")].filter(hasLineAbove);
  expect(lines.map((part) => part.getAttribute("aria-label") ?? part.textContent)).toEqual([
    "Number 1",
    "Number 2",
    "Add one",
  ]);
});

test("an empty list of groups in a card says so above the line of its add button", async () => {
  await renderListOf(groups, [], owner);

  await expect.element(page.getByText("None yet", { exact: true })).toBeVisible();

  expect(gapBetween(page.getByText("None yet", { exact: true }), button("Add one Example Works"))).toBe(49);
});

test("a kind can keep an item from being deleted by the number of items", async () => {
  await renderList({ ...testKind, canDelete: (count) => count > 1 }, first);

  await expect.element(button("Edit Number 1")).toBeVisible();

  expect(buttonsNow()).toEqual(["Edit", "Add one"]);
});
