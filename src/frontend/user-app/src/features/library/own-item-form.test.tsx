import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyLibraryMock, sentLibraryRequests } from "@/api";
import type { CustomItemResponseDto, LibraryMock, LibraryResponseDto } from "@/api";
import { waitForArrival } from "@/shared/testing";
import {
  testItem,
  testItemId,
  kindCases,
  libraryWith,
  renderLibraryScreen,
  resizePage,
  languageRows,
  showLanguage,
  heading,
  formField,
  button,
} from "./library-test-page";

const festivalValues = {
  title: "Street festival",
  subtitle: "Example Town",
  start: "2018-04",
  end: "2019",
  runs: [{ text: "Led the lights", bold: false }],
};

const festival = testItem(11, festivalValues);

const concert = testItem(12, { title: "Concert" });

const marked = testItem(13, { title: "<b>Play</b> {{x}}" });

const withItems = (...items: readonly CustomItemResponseDto[]): LibraryResponseDto =>
  libraryWith({ customSections: [testItem(1, { title: "Volunteering", items: [...items] })] });

const addItem = button("Add an item Volunteering");

const volunteering = heading("Volunteering");

const form = page.getByRole("form");

const [title, place, startMonth, startYear, endYear, goesOn] = [
  formField("Title"),
  formField("Organization or place (optional)"),
  formField("Start month"),
  formField("Start year"),
  formField("End year"),
  formField("It is still going on"),
];

const description = form.getByRole("textbox", { name: "Description (optional)", exact: true });

const editTyped = page.getByRole("button", { name: /^Edit Typed titl/u });

const withoutFestival = { library: withItems(concert), focus: volunteering };

kindCases({
  edit: {
    name: "an edit of an item of an own section",
    operation: "editCustomItem",
    library: withItems(festival, concert),
    open: () => button("Edit Street festival").click(),
    field: title,
    typed: "Typed title",
    kept: { operation: "editCustomItem", version: 2, title: "Edit item", edit: editTyped, gone: withoutFestival },
    changed: {
      library: withItems({ ...festival, version: 4, title: "Other title" }, concert),
      savedText: "Other title",
      version: 4,
      edit: page.getByRole("button", { name: /^Edit (?:Other|Typed) title$/u }),
    },
    gone: { what: "item", ...withoutFestival },
  },
  add: {
    name: "a new item of an own section",
    operation: "addCustomItem",
    library: withItems(concert),
    open: () => addItem.click(),
    field: title,
    typed: "Typed title",
    kept: { operation: "editCustomItem", version: 1, title: "Edit item", edit: editTyped, gone: withoutFestival },
    gone: { what: "parent", library: libraryWith({}), focus: heading("Your own sections") },
  },
  list: {
    name: "the items of an own section",
    items: [
      { item: festival, name: "Street festival" },
      { item: concert, name: "Concert" },
      { item: marked, name: "<b>Play</b> {{x}}" },
    ],
    libraryWith: (items) => withItems(...items),
    order: "orderCustomItems",
    remove: "deleteCustomItem",
    ownerId: testItemId(1),
    addName: "Add an item Volunteering",
    movedText: (position, total) => `Street festival: now ${String(position)} of ${String(total)}.`,
    questionOf: (name) => `Delete “${name}”? You cannot undo this.`,
    confirmText: "Delete the item",
    heading: volunteering,
  },
});

/**
 * Opens the form of a new item in a section that holds one.
 */
const renderNewItem = async (mock: LibraryMock = {}) => {
  const rendered = await renderLibraryScreen({ library: withItems(concert), ...mock });
  await addItem.click();
  await expect.element(title).toHaveFocus();
  return rendered;
};

test("adds an item with everything it can say at the end, and gives focus back to the add button", async () => {
  const { textsIn, announced } = await renderNewItem();
  await expect.element(page.getByRole("form", { name: "New item", exact: true })).toBeVisible();

  await title.fill(" Street   festival ");
  await place.fill("Example Town");
  await startMonth.selectOptions("April");
  await startYear.fill("2018");
  await endYear.fill("2019");
  await userEvent.click(description);
  await userEvent.keyboard("Led the lights{Enter}");

  await expect.element(addItem).toHaveFocus();
  expect(announced()).toBe("Added.");
  expect(textsIn("own-sections", "h4, h4 ~ p, h4 ~ div p")).toEqual([
    "Concert",
    "Street festival",
    "Example Town",
    "April 2018 – 2019",
    "Led the lights",
  ]);
  expect(sentLibraryRequests()).toEqual([{ operation: "addCustomItem", id: testItemId(1), body: festivalValues }]);
});

test("an item with a title alone shows one line, and its request holds the title alone", async () => {
  const { textsIn } = await renderNewItem({ library: withItems() });
  await title.fill("Concert");
  await place.fill("  ");

  await button("Save").click();

  await expect.element(addItem).toHaveFocus();
  expect(heading("Concert").element().parentElement?.textContent).toBe("Concert");
  expect(textsIn("own-sections", "h4 ~ *")).toEqual([]);
  expect(sentLibraryRequests().map(({ body }) => body)).toEqual([{ title: "Concert" }]);
});

test("an edit starts with every stored value, and one that is emptied leaves the item", async () => {
  const { textsIn } = await renderLibraryScreen({ library: withItems(festival) });
  await button("Edit Street festival").click();
  await expect.element(title).toHaveValue("Street festival");
  await expect.element(startMonth).toHaveValue("04");
  await expect.element(startYear).toHaveValue("2018");
  await expect.element(endYear).toHaveValue("2019");
  await expect.element(description).toHaveTextContent("Led the lights");

  await place.fill("");
  await endYear.fill("");
  await goesOn.click();
  await button("Save").click();

  await expect.element(button("Edit Street festival")).toHaveFocus();
  expect(textsIn("own-sections", "h4 ~ p, h4 ~ div p")).toEqual(["April 2018 – present", "Led the lights"]);
  const { title: name, start, runs } = festivalValues;
  expect(sentLibraryRequests()).toEqual([
    { operation: "editCustomItem", id: festival.id, body: { version: 1, title: name, start, runs } },
  ]);
});

test("an unchanged item closes without a request", async () => {
  await renderLibraryScreen({ library: withItems(festival) });
  await button("Edit Street festival").click();
  await expect.element(description).toBeVisible();

  await button("Save").click();

  await expect.element(button("Edit Street festival")).toHaveFocus();
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
});

const tooLong = "This can have 200 characters at most.";

test("names what is missing or too long in the two lines of text, and sends nothing", async () => {
  await renderNewItem();
  await expect.element(title).toBeRequired();
  await expect.element(place).not.toBeRequired();
  await place.fill("W".repeat(201));

  await button("Save").click();

  await expect.element(title).toHaveAccessibleDescription("Enter the title.");
  await expect.element(title).toHaveFocus();
  await expect.element(place).toHaveAccessibleDescription(tooLong);
  await title.fill("W".repeat(201));
  await button("Save").click();
  await expect.element(title).toHaveAccessibleDescription(tooLong);
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
});

const boxTexts = [
  {
    ...languageRows[0],
    add: "Add an item Volunteering",
    save: "Save",
    fields: { start: "Start year", box: "It is still going on" },
    end: "Enter the year it ended, or tick “It is still going on”. If you do not know the end, remove the start.",
    start: "Enter the year it started, or untick “It is still going on”.",
  },
  {
    ...languageRows[1],
    add: "Añadir un elemento Volunteering",
    save: "Guardar",
    fields: { start: "Año de inicio", box: "Sigue en curso" },
    end: "Escribe el año en que terminó o marca «Sigue en curso». Si no sabes el fin, quita el inicio.",
    start: "Escribe el año en que empezó o desmarca «Sigue en curso».",
  },
];

test.for(boxTexts)(
  "the two error texts of the box name its words: $language",
  async ({ add, save, fields, end, start, ...row }) => {
    await renderLibraryScreen({ library: withItems(concert) });
    await showLanguage(row);
    await button(add).click();
    await formField(fields.start).fill("2020");

    await button(save).click();

    await expect.element(form.getByText(end, { exact: true })).toBeVisible();
    await formField(fields.start).fill("");
    await formField(fields.box).click();
    await button(save).click();
    await expect.element(form.getByText(start, { exact: true })).toBeVisible();
    expect(sentLibraryRequests()).toEqual([]);
  },
);

const serverErrors = [
  { field: "title", code: "Invalid", label: "Title", text: /^This text holds a character/u },
  { field: "subtitle", code: "Invalid", label: "Organization or place (optional)", text: /^This text holds a char/u },
  { field: "start", code: "Invalid", label: "Start year", text: "Enter a year from 1900 to 2100." },
  { field: "end", code: "Invalid", label: "End year", text: "The end is before the start. Check both dates." },
  { field: "runs", code: "TooLong", label: "Description (optional)", text: "This can have 2,000 characters at most." },
] as const;

test.for(serverErrors)("puts an error of the server on its field: $field", async ({ field, code, label, text }) => {
  await renderLibraryScreen({ library: withItems(festival), calls: { editCustomItem: [{ field, code }] } });
  await button("Edit Street festival").click();
  await title.fill("Festival");
  if (field === "start") {
    await startYear.fill("2017");
  }

  await button("Save").click();

  await expect.element(form.getByText(text)).toBeVisible();
  await expect.element(form.getByRole("textbox", { name: label, exact: true })).toHaveFocus();
  await expect.element(title).toHaveValue("Festival");
});

test("the one-line fields keep 400 pixels, and the description is as wide as the form", async () => {
  await resizePage(1200);
  await renderNewItem();
  const widthOf = (part: Element | null | undefined): number => Math.round(part?.getBoundingClientRect().width ?? 0);

  await expect.element(description).toBeVisible();

  expect([title, place].map((field) => widthOf(field.element()))).toEqual([400, 400]);
  expect(widthOf(form.element())).toBe(560);
  expect(widthOf(description.element().closest("[class*='paragraph']"))).toBe(560);
});

/**
 * The width a page of 320 pixels leaves for the library: a test draws it without the gutters of 24 pixels beside it.
 */
const phoneWidth = 320 - 2 * 24;

test("the saved item in the choice after a conflict shows its lines inside the card at 320 pixels", async () => {
  await resizePage(phoneWidth);
  const long = { ...festival, title: "T".repeat(200), subtitle: "P".repeat(200) };
  await renderLibraryScreen({ library: withItems(festival) });
  await button("Edit Street festival").click();
  await title.fill("Festival");
  await applyLibraryMock({ library: withItems({ ...long, version: 2 }), calls: { editCustomItem: "ItemChanged" } });

  await button("Save").click();

  const saved = page.getByRole("group", { name: "Saved now", exact: true });
  for (const text of [long.title, long.subtitle, "April 2018 – 2019", "Led the lights"]) {
    await expect.element(saved.getByText(text, { exact: true })).toBeVisible();
  }
  const rights = [...saved.element().querySelectorAll("*")].map((part) => part.getBoundingClientRect().right);
  expect(Math.max(...rights)).toBeLessThanOrEqual(saved.element().getBoundingClientRect().right);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(phoneWidth);
});
