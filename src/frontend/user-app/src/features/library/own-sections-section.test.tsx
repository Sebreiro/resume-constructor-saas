import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { applyLibraryMock, mockEmptyLibrary, sentLibraryRequests } from "@/api";
import type { CustomItemResponseDto, CustomSectionResponseDto, LibraryResponseDto } from "@/api";
import { waitForArrival } from "@/shared/testing";
import {
  testItem,
  libraryWith,
  kindCases,
  languageRows,
  showLanguage,
  renderLibraryScreen,
  resizePage,
  heading,
  formField,
  button,
} from "./library-test-page";

const emptyText = "Nothing in this section yet. Add its first item.";

const sectionOf = (number: number, title: string, ...items: readonly CustomItemResponseDto[]) =>
  testItem(number, { title, items: [...items] });

const withSections = (...customSections: readonly CustomSectionResponseDto[]): LibraryResponseDto =>
  libraryWith({ customSections: [...customSections] });

const firstAward = testItem(11, { title: "Award", subtitle: "Example Board", start: "2020", end: "2020-05" });

const secondAward = testItem(12, { title: "Award", subtitle: "Sample Guild" });

const awards = sectionOf(1, "Awards", firstAward, secondAward);

const volunteering = sectionOf(2, "Volunteering");

const awardsCard = page.getByRole("group", { name: "Awards", exact: true });

const ownHeading = heading("Your own sections");

const sectionTitle = formField("Title of the section");

const addSection = button("Add a section");

const savedNow = page.getByRole("group", { name: "Saved now", exact: true });

const editTyped = page.getByRole("button", { name: /^Edit Typed sectio/u });

const withoutAwards = { library: withSections(volunteering), focus: ownHeading };

kindCases({
  edit: {
    name: "an edit of an own section",
    operation: "editCustomSection",
    library: withSections(awards, volunteering),
    open: () => button("Edit Awards").click(),
    field: sectionTitle,
    typed: "Typed section",
    kept: { operation: "editCustomSection", version: 2, title: "Edit section", edit: editTyped, gone: withoutAwards },
    changed: {
      library: withSections({ ...awards, version: 7, title: "Other section" }, volunteering),
      savedText: "Other section",
      version: 7,
      edit: page.getByRole("button", { name: /^Edit (?:Other|Typed) section$/u }),
    },
    gone: { what: "item", ...withoutAwards },
  },
  add: {
    name: "a new own section",
    operation: "addCustomSection",
    library: withSections(volunteering),
    open: () => addSection.click(),
    field: sectionTitle,
    typed: "Typed section",
    kept: { operation: "editCustomSection", version: 1, title: "Edit section", edit: editTyped, gone: withoutAwards },
  },
  list: {
    name: "the own sections",
    items: [
      { item: sectionOf(1, "Awards"), name: "Awards" },
      { item: volunteering, name: "Volunteering" },
      { item: sectionOf(3, "<b>Talks</b> {{x}}"), name: "<b>Talks</b> {{x}}" },
    ],
    libraryWith: (items) => withSections(...items),
    order: "orderCustomSections",
    remove: "deleteCustomSection",
    addName: "Add a section",
    movedText: (position, total) => `Awards: now ${String(position)} of ${String(total)}.`,
    questionOf: (title) => `Delete “${title}”? You cannot undo this.`,
    confirmText: "Delete the section",
    heading: ownHeading,
  },
});

const itemLines = "h4, h4 ~ p, h4 ~ div p";

test("each section is a card with its title as a heading and its items under it, each below a line", async () => {
  const described = { ...firstAward, runs: [{ text: "For a quiet clock", bold: false }] };
  const { textsIn } = await renderLibraryScreen({
    library: withSections(sectionOf(1, "Awards", described, testItem(13, { title: "Medal" })), volunteering),
  });

  await expect.element(awardsCard.getByRole("heading", { level: 3, name: "Awards", exact: true })).toBeVisible();

  expect(textsIn("own-sections", "h3")).toEqual(["Awards", "Volunteering"]);
  expect(textsIn("own-sections", itemLines)).toEqual([
    "Award",
    "Example Board",
    "2020 – May 2020",
    "For a quiet clock",
    "Medal",
  ]);
  for (const title of ["Award", "Medal"]) {
    const item = awardsCard.getByRole("group", { name: title, exact: true });
    await expect.element(item.getByRole("heading", { level: 4, name: title, exact: true })).toBeVisible();
    await expect.element(item).toHaveStyle({ borderTopWidth: "1px", borderTopStyle: "solid" });
  }
});

test("a new section has the words of the user as its title, and takes its first item", async () => {
  const { announced, textsIn } = await renderLibraryScreen({ library: withSections(volunteering) });
  const card = page.getByRole("group", { name: "Things I made", exact: true });

  await addSection.click();
  await expect.element(page.getByRole("form", { name: "New section", exact: true })).toBeVisible();
  await expect.element(sectionTitle).toHaveFocus();
  await expect
    .element(sectionTitle)
    .toHaveAccessibleDescription("Such as Volunteering, Awards or Publications. You choose the words.");
  await sectionTitle.fill(" Things  I made ");
  await button("Save").click();

  await expect.element(heading("Things I made")).toHaveFocus();
  expect(announced()).toBe("Added.");
  await expect.element(card.getByText(emptyText, { exact: true })).toBeVisible();
  await button("Add an item Things I made").click();
  await expect.element(formField("Title")).toHaveFocus();
  await formField("Title").fill("A paper boat");
  await button("Save").click();

  await expect.element(button("Add an item Things I made")).toHaveFocus();
  await expect.element(card.getByText(emptyText, { exact: true })).not.toBeInTheDocument();
  expect(textsIn("own-sections", "h3, h4")).toEqual(["Volunteering", "Things I made", "A paper boat"]);
  const [added, item] = sentLibraryRequests();
  expect(added).toEqual({
    operation: "addCustomSection",
    body: { libraryId: mockEmptyLibrary.libraryId, title: "Things I made" },
  });
  expect(item).toMatchObject({ operation: "addCustomItem", body: { title: "A paper boat" } });
});

test("a section without an item says so above its add button, also after its last item was deleted", async () => {
  const { textsIn } = await renderLibraryScreen({ library: withSections(sectionOf(1, "Awards", firstAward)) });
  const empty = awardsCard.getByText(emptyText, { exact: true });
  await expect.element(empty).not.toBeInTheDocument();

  await button("Delete Award").click();
  await button("Delete the item").click();

  await expect.element(heading("Awards")).toHaveFocus();
  await expect.element(empty).toBeVisible();
  expect(textsIn("own-sections", "h4")).toEqual([]);
  expect(empty.element().getBoundingClientRect().bottom).toBeLessThan(
    button("Add an item Awards").element().getBoundingClientRect().top,
  );
});

test("two items with the same title side by side are two items, also after a move", async () => {
  const { announced, textsIn } = await renderLibraryScreen({ library: withSections(awards) });

  await button("Edit Award").nth(1).click();
  await expect.element(formField("Organization or place (optional)")).toHaveValue("Sample Guild");
  await button("Cancel").click();
  await expect.element(button("Edit Award").nth(1)).toHaveFocus();
  await button("Move down Award").first().click();

  await expect.poll(announced).toBe("Award: now 2 of 2.");
  expect(textsIn("own-sections", itemLines)).toEqual([
    "Award",
    "Sample Guild",
    "Award",
    "Example Board",
    "2020 – May 2020",
  ]);
  expect(sentLibraryRequests()).toEqual([
    { operation: "orderCustomItems", id: awards.id, body: { ids: [secondAward.id, firstAward.id] } },
  ]);
});

test.for([
  { language: "en", items: [], text: "Delete “Prizes”? You cannot undo this." },
  { language: "en", items: [firstAward], text: "Delete “Prizes” with 1 item? You cannot undo this." },
  { language: "en", items: [firstAward, secondAward], text: "Delete “Prizes” with 2 items? You cannot undo this." },
  { language: "es", items: [], text: "¿Eliminar «Prizes»? No podrás deshacerlo." },
  { language: "es", items: [firstAward], text: "¿Eliminar «Prizes» con 1 elemento? No podrás deshacerlo." },
  {
    language: "es",
    items: [firstAward, secondAward],
    text: "¿Eliminar «Prizes» con 2 elementos? No podrás deshacerlo.",
  },
] as const)("the question counts the items that go with the section: $text", async ({ language, items, text }) => {
  await renderLibraryScreen({ library: withSections(sectionOf(1, "Prizes", ...items)) });
  await showLanguage(languageRows[language === "en" ? 0 : 1]);

  await button(`${language === "en" ? "Delete" : "Eliminar"} Prizes`).click();

  await expect.element(page.getByRole("group", { name: text, exact: true })).toHaveFocus();
  expect(sentLibraryRequests()).toEqual([]);
});

test("the form of a section leaves its items on the page, and a conflict shows the saved section alone", async () => {
  const { textsIn } = await renderLibraryScreen({ library: withSections(awards) });
  await button("Edit Awards").click();
  await sectionTitle.fill("Prizes");
  await applyLibraryMock({
    library: withSections({ ...awards, version: 2, title: "Honours" }),
    calls: { editCustomSection: "ItemChanged" },
  });

  await button("Save").click();

  await expect.element(savedNow.getByText("Honours", { exact: true })).toBeVisible();
  expect(savedNow.element().textContent).not.toContain("Award");
  expect(textsIn("own-sections", "h4")).toEqual(["Award", "Award"]);
  await expect.element(button("Add an item Honours")).toBeVisible();
});

test.for([
  { title: " ", text: "Enter the title of the section.", requests: 0 },
  { title: "W".repeat(201), text: "This can have 200 characters at most.", requests: 0 },
  {
    title: "Talks",
    text: "This text holds a character that cannot be saved. Delete the text and type it again.",
    requests: 1,
  },
])("refuses a section: $text", async ({ title, text, requests }) => {
  await renderLibraryScreen({ calls: { addCustomSection: [{ field: "title", code: "Invalid" }] } });
  await addSection.click();
  await sectionTitle.fill(title);

  await button("Save").click();

  await expect.element(page.getByText(text, { exact: true })).toBeVisible();
  await expect.element(sectionTitle).toHaveFocus();
  await waitForArrival();
  expect(sentLibraryRequests()).toHaveLength(requests);
});

/**
 * The width a page of 320 pixels leaves for the library: a test draws it without the gutters of 24 pixels beside it.
 */
const phoneWidth = 320 - 2 * 24;

/**
 * Tells how far the widest part of the own sections reaches over the room inside their card, in whole pixels.
 */
const reachOver = (container: Element): number => {
  const box = container.querySelector("#own-sections [role='group']");
  const rights = [...(box?.querySelectorAll("*") ?? [])].map((part) => part.getBoundingClientRect().right);
  return Math.ceil(Math.max(...rights) - (box?.getBoundingClientRect().right ?? 0) + 16);
};

test.for([
  { ...languageRows[0], add: "Add an item", remove: "Delete", confirm: "Delete the section" },
  { ...languageRows[1], add: "Añadir un elemento", remove: "Eliminar", confirm: "Eliminar la sección" },
])(
  "titles of 200 characters break inside the card at 320 pixels: $language",
  async ({ add, remove, confirm, ...row }) => {
    await resizePage(phoneWidth);
    const [long, longItem] = ["T".repeat(200), "I".repeat(200)];
    const item = testItem(11, {
      title: longItem,
      subtitle: "P".repeat(200),
      runs: [{ text: "D".repeat(300), bold: true }],
    });
    const { container } = await renderLibraryScreen({ library: withSections(sectionOf(1, long, item)) });
    await showLanguage(row);

    expect(reachOver(container)).toBeLessThanOrEqual(0);
    await expect.element(button(`${add} ${long}`)).toBeVisible();
    for (const name of [longItem, long]) {
      await button(`${remove} ${name}`).click();
      await expect.element(page.getByText(new RegExp(`[“«]${name}[”»]`, "u"))).toBeVisible();
      expect(reachOver(container)).toBeLessThanOrEqual(0);
    }
    expect(button(confirm).element().getBoundingClientRect().height).toBeLessThan(50);
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(phoneWidth);
  },
);

test.for([1200, phoneWidth])(
  "the items stay in the card while the form of their section is open at %i pixels",
  async (width) => {
    await resizePage(width);
    const { container, textsIn } = await renderLibraryScreen({ library: withSections(awards, volunteering) });

    await button("Edit Awards").click();

    await expect.element(sectionTitle).toBeVisible();
    expect(textsIn("own-sections", "[role='group']:has(form) h4")).toEqual(["Award", "Award"]);
    await expect.element(button("Move down Award").first()).toBeEnabled();
    await expect.element(button("Delete Award").nth(1)).toBeEnabled();
    await expect.element(button("Add an item Awards")).toBeEnabled();
    expect(reachOver(container)).toBeLessThanOrEqual(0);
  },
);
