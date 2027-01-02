import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { LanguageLevel, applyLibraryMock, libraryQueryOptions, mockFilledLibrary, sentLibraryRequests } from "@/api";
import type { SpokenLanguageResponseDto } from "@/api";
import { languageLevels } from "@/shared/library-view";
import { isolatedName } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import {
  phoneWidth,
  resizePage,
  rightmostIn,
  gapBetween,
  libraryWith,
  testItem,
  button,
  formField,
  heading,
  tooLongText,
  wrongCharacterText,
  renderLibraryScreen,
  kindCases,
  languageRows,
  showLanguage,
} from "./library-test-page";

const spanish = testItem(21, { name: "Spanish", level: "B1" } as const);

const withLanguages = (...spokenLanguages: SpokenLanguageResponseDto[]) => libraryWith({ spokenLanguages });

const [addButton, save, editSpanish] = [button("Add a language"), button("Save"), button("Edit Spanish")];

const [nameField, levelField] = [formField("Name of the language"), formField("Level")];

const languagesHeading = heading("Languages");

const editTyped = page.getByRole("button", { name: /^Edit Esperant/u });

const sentBodies = () => sentLibraryRequests().map(({ body }) => body);

const optionsNow = () => [...levelField.element().querySelectorAll("option")].map(({ textContent }) => textContent);

kindCases<SpokenLanguageResponseDto>({
  edit: {
    name: "an edit of a language",
    operation: "editSpokenLanguage",
    library: withLanguages(spanish),
    open: () => editSpanish.click(),
    field: nameField,
    typed: "Esperanto",
    kept: {
      operation: "editSpokenLanguage",
      version: 2,
      title: "Edit language",
      edit: editTyped,
      gone: { library: withLanguages(), focus: languagesHeading },
    },
    changed: {
      library: withLanguages({ ...spanish, version: 4, name: "Galician" }),
      savedText: "Galician",
      version: 4,
      edit: page.getByRole("button", { name: /^Edit (?:Esperanto|Galician)$/u }),
    },
    gone: { what: "item", library: withLanguages(), focus: languagesHeading },
  },
  add: {
    name: "a new language",
    operation: "addSpokenLanguage",
    library: withLanguages(spanish),
    open: async () => {
      await addButton.click();
      await levelField.selectOptions("Native");
    },
    field: nameField,
    typed: "Esperanto",
    kept: {
      operation: "editSpokenLanguage",
      version: 1,
      title: "Edit language",
      edit: editTyped,
      gone: { library: withLanguages(spanish), focus: languagesHeading },
    },
  },
  list: {
    name: "the languages",
    items: [
      { item: spanish, name: "Spanish" },
      { item: testItem(22, { name: "Portuguese", level: "Native" }), name: "Portuguese" },
      { item: testItem(23, { name: "<b>Latin</b>", level: "A1" }), name: "<b>Latin</b>" },
    ],
    libraryWith: (items) => withLanguages(...items),
    order: "orderSpokenLanguages",
    remove: "deleteSpokenLanguage",
    addName: "Add a language",
    movedText: (position, total) => `${isolatedName("Spanish")}: now ${String(position)} of ${String(total)}.`,
    questionOf: (name) => `Delete “${isolatedName(name)}”? You cannot undo this.`,
    confirmText: "Delete the language",
    heading: languagesHeading,
  },
});

test("a language is added at the end with its level, and edited in its place", async () => {
  const { textsIn, announced } = await renderLibraryScreen({ library: withLanguages(spanish) });
  const linesNow = () => textsIn("languages", "li h3, li p");

  await addButton.click();
  await expect.element(page.getByRole("form", { name: "New language", exact: true })).toBeVisible();
  await expect.element(nameField).toHaveFocus();
  await expect.element(levelField).toHaveDisplayValue("Choose a level");
  await expect
    .element(levelField)
    .toHaveAccessibleDescription(
      "A1 is the first step and C2 the highest. Choose Native for a language you grew up with.",
    );
  await nameField.fill("  Old   Norse ");
  await levelField.selectOptions("Advanced (C1)");
  await save.click();

  await expect.element(addButton).toHaveFocus();
  expect(announced()).toBe("Added.");
  expect(linesNow()).toEqual(["Spanish", "Intermediate (B1)", "Old Norse", "Advanced (C1)"]);
  expect(gapBetween(heading("Old Norse"), page.getByText("Advanced (C1)", { exact: true }))).toBe(4);

  await editSpanish.click();
  await expect.element(levelField).toHaveDisplayValue("Intermediate (B1)");
  await levelField.selectOptions("Native");
  await save.click();

  await expect.element(editSpanish).toHaveFocus();
  expect(linesNow().slice(0, 2)).toEqual(["Spanish", "Native"]);
  expect(sentBodies()).toEqual([
    { libraryId: mockFilledLibrary.libraryId, name: "Old Norse", level: "C1" },
    { version: 1, name: "Spanish", level: "Native" },
  ]);
});

test("Save asks for the name and for a level, and focus goes to the first that is missing", async () => {
  await renderLibraryScreen({ library: withLanguages() });
  await addButton.click();

  await save.click();

  await expect.element(nameField).toHaveAccessibleDescription("Enter the name of the language.");
  await expect.element(levelField).toHaveAccessibleDescription(/^Choose a level\. A1 is/u);
  await expect.element(nameField).toHaveFocus();
  await nameField.fill("Spanish");
  await save.click();
  await expect.element(levelField).toHaveFocus();
  await levelField.selectOptions("Native");
  await expect.element(levelField).not.toHaveAttribute("aria-invalid", "true");
  await levelField.selectOptions("Choose a level");
  await save.click();
  await expect.element(levelField).toHaveAccessibleDescription(/^Choose a level\. /u);
  await expect.element(levelField).toHaveFocus();
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

const levelWords = {
  en: [
    "Beginner (A1)",
    "Elementary (A2)",
    "Intermediate (B1)",
    "Upper intermediate (B2)",
    "Advanced (C1)",
    "Very advanced (C2)",
    "Native",
  ],
  es: [
    "Principiante (A1)",
    "Elemental (A2)",
    "Intermedio (B1)",
    "Intermedio alto (B2)",
    "Avanzado (C1)",
    "Muy avanzado (C2)",
    "Nativo",
  ],
};

test.for(languageRows)("the seven levels have the same words in an item and in the select: $language", async (row) => {
  const levels = languageLevels.map((level, index) => testItem(31 + index, { name: `Language ${level}`, level }));
  const { textsIn } = await renderLibraryScreen({ library: withLanguages(...levels) });
  await showLanguage(row);

  expect(textsIn("languages", "li p")).toEqual(levelWords[row.language]);
  await page.getByText(row.language === "en" ? "Add a language" : "Añadir un idioma", { exact: true }).click();

  await expect.element(page.getByRole("combobox")).toBeVisible();
  const options = [...page.getByRole("combobox").element().querySelectorAll("option")];
  expect(options.map(({ value }) => value)).toEqual(["", "A1", "A2", "B1", "B2", "C1", "C2", "Native"]);
  expect(options.map(({ textContent }) => textContent)).toEqual([
    row.language === "en" ? "Choose a level" : "Elige un nivel",
    ...levelWords[row.language],
  ]);
});

test("the list of the levels has each level of the contract once", () => {
  expect(languageLevels.toSorted()).toEqual(LanguageLevel.options.toSorted());
});

test.for([
  { fault: "blanks", typed: "   ", text: "Enter the name of the language." },
  { fault: "201 characters", typed: "L".repeat(201), text: tooLongText },
  { fault: "a control character", typed: "Lat\u0007in", text: wrongCharacterText },
])("refuses a name with $fault and sends nothing", async ({ typed, text }) => {
  await renderLibraryScreen({ library: withLanguages(spanish) });
  await editSpanish.click();
  await nameField.fill(typed);

  await save.click();

  await expect.element(nameField).toHaveAccessibleDescription(text);
  await expect.element(nameField).toHaveFocus();
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

test.for([
  { field: "name", code: "Required", text: "Enter the name of the language." },
  { field: "name", code: "TooLong", text: tooLongText },
  { field: "name", code: "Invalid", text: wrongCharacterText },
  { field: "level", code: "Required", text: "Choose a level." },
  { field: "level", code: "Invalid", text: "Choose a level." },
] as const)("shows the answer $code of the server for the $field on its field", async ({ field, code, text }) => {
  await renderLibraryScreen({
    library: withLanguages(spanish),
    calls: { editSpokenLanguage: [{ field, code }] },
  });
  await editSpanish.click();
  await nameField.fill("Latin");

  await save.click();

  const refused = { name: nameField, level: levelField }[field];
  await expect.element(refused).toHaveAttribute("aria-invalid", "true");
  await expect.element(refused).toHaveAccessibleDescription(new RegExp(`^${text.replaceAll(".", "\\.")}`, "u"));
  await expect.element(refused).toHaveFocus();
  await expect.element(nameField).toHaveValue("Latin");
});

test("in the narrowest form the select is as wide as its column, and it can be changed while a save runs", async () => {
  await resizePage(phoneWidth);
  await renderLibraryScreen({
    library: withLanguages(spanish),
    calls: { editSpokenLanguage: "loading" },
  });
  await editSpanish.click();
  const widthOf = (element: Element | null) => element?.getBoundingClientRect().width;
  const column = nameField.element().closest("form")?.querySelector("[class*='fields']") ?? null;
  expect(widthOf(column)).toBe(238);
  expect(widthOf(levelField.element())).toBe(238);
  await levelField.selectOptions("Upper intermediate (B2)");
  await save.click();
  await expect.poll(sentBodies).toHaveLength(1);

  await levelField.selectOptions("Advanced (C1)");

  await expect.element(levelField).toHaveDisplayValue("Advanced (C1)");
  await expect.element(levelField).toBeEnabled();
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(phoneWidth);
});

test("the words of every level fit into the narrowest select, in both languages", async () => {
  await resizePage(phoneWidth);
  await renderLibraryScreen({ library: withLanguages(spanish) });
  await editSpanish.click();
  await expect.element(levelField).toBeVisible();
  const { font, paddingLeft, paddingRight } = getComputedStyle(levelField.element());
  const free = levelField.element().clientWidth - Number.parseFloat(paddingLeft) - Number.parseFloat(paddingRight);
  const ruler = document.createElement("canvas").getContext("2d");
  Object.assign(ruler ?? {}, { font });
  const widths = [...levelWords.en, ...levelWords.es].map((words) => ruler?.measureText(words).width ?? Infinity);

  expect(Math.min(...widths)).toBeGreaterThan(35);
  expect(Math.max(...widths)).toBeLessThan(free);
});

test("a level the app does not know is left out of the item, and its form asks for one", async () => {
  const { queryClient, textsIn } = await renderLibraryScreen({ library: withLanguages(spanish) });
  const newer = Object.assign({ ...spanish, name: "Latin" }, { level: "D1" });

  queryClient.setQueryData(libraryQueryOptions().queryKey, withLanguages(newer));

  await expect.element(heading("Latin")).toBeVisible();
  expect(textsIn("languages", "li p")).toEqual([]);
  expect(document.body.textContent).not.toContain("D1");
  await button("Edit Latin").click();
  await expect.element(levelField).toHaveDisplayValue("Choose a level");
  expect(optionsNow()).toHaveLength(8);
  await nameField.fill("Old Latin");
  await userEvent.keyboard("{Enter}");
  await expect.element(levelField).toHaveFocus();
  expect(sentBodies()).toEqual([]);
});

test("the form of a changed language shows the saved level beside the typed name", async () => {
  await renderLibraryScreen({ library: withLanguages(spanish) });
  await editSpanish.click();
  await nameField.fill("Latin");
  await applyLibraryMock({
    library: withLanguages({ ...spanish, version: 2, level: "C2" }),
    calls: { editSpokenLanguage: "ItemChanged" },
  });

  await save.click();

  const saved = page.getByRole("group", { name: "Saved now", exact: true });
  await expect.element(saved.getByText("Spanish", { exact: true })).toBeVisible();
  await expect.element(saved.getByText("Very advanced (C2)", { exact: true })).toBeVisible();
  await expect.element(nameField).toHaveValue("Latin");
});

test("a name of 200 characters stays in its card on a phone", async () => {
  await resizePage(phoneWidth);
  const name = "N".repeat(200);
  const { container } = await renderLibraryScreen({ library: withLanguages({ ...spanish, name }) });

  await expect.element(page.getByText(name, { exact: true })).toBeVisible();

  const card = container.querySelector("#languages ul");
  expect(rightmostIn(card)).toBeLessThanOrEqual((card?.getBoundingClientRect().right ?? 0) - 16);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(phoneWidth);
});
