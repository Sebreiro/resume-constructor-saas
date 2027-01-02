import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { mockFilledLibrary, sentLibraryRequests } from "@/api";
import type { CertificationResponseDto, LibraryMock } from "@/api";
import { isolatedName } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import {
  tooLongText,
  wrongCharacterText,
  renderLibraryScreen,
  kindCases,
  libraryWith,
  testItem,
  button,
  formField,
  heading,
  phoneWidth,
  resizePage,
  rightmostIn,
  languageRows,
  showLanguage,
} from "./library-test-page";
import { wholeQuestion } from "./section-cases";

const care: CertificationResponseDto = testItem(61, {
  name: "Certificate of Care",
  issuer: "Example Board",
  issued: "2024-03",
  expires: "2027",
  link: "https://board.example.test/check",
});

const bare: CertificationResponseDto = testItem(62, { name: "First aid", issuer: null, issued: null });

const withCertifications = (...certifications: CertificationResponseDto[]) => libraryWith({ certifications });

const [addButton, save, editCare] = [button("Add a certification"), button("Save"), button("Edit Certificate of Care")];

const [nameField, issuerField, linkField] = [
  formField("Name of the certification"),
  formField("Issued by (optional)"),
  formField("Link address (optional)"),
];

const dateGroup = (name: string) => {
  const group = page.getByRole("group", { name, exact: true });
  return {
    group,
    month: group.getByRole("combobox", { name: "Month", exact: true }),
    year: group.getByRole("textbox", { name: "Year", exact: true }),
  };
};

const [issued, expires] = [dateGroup("Issue date (optional)"), dateGroup("Expiry date (optional)")];

const certificationsHeading = heading("Certifications");

const editTyped = page.getByRole("button", { name: /^Edit Welding/u });

const sentBodies = () => sentLibraryRequests().map(({ body }) => body);

const withoutCare = { library: withCertifications(bare), focus: certificationsHeading };

kindCases<CertificationResponseDto>({
  edit: {
    name: "an edit of a certification",
    operation: "editCertification",
    library: withCertifications(care, bare),
    open: () => editCare.click(),
    field: nameField,
    typed: "Welding B",
    kept: {
      operation: "editCertification",
      version: 2,
      title: "Edit certification",
      edit: editTyped,
      gone: withoutCare,
    },
    changed: {
      library: withCertifications({ ...care, version: 7, name: "Night care" }, bare),
      savedText: "Night care",
      version: 7,
      edit: page.getByRole("button", { name: /^Edit (?:Welding B|Night care)$/u }),
    },
    gone: { what: "item", ...withoutCare },
  },
  add: {
    name: "a new certification",
    operation: "addCertification",
    library: withCertifications(bare),
    open: () => addButton.click(),
    field: nameField,
    typed: "Welding B",
    kept: {
      operation: "editCertification",
      version: 1,
      title: "Edit certification",
      edit: editTyped,
      gone: withoutCare,
    },
  },
  list: {
    name: "the certifications",
    items: [
      { item: care, name: "Certificate of Care" },
      { item: bare, name: "First aid" },
      { item: testItem(63, { name: "<b>Safety</b>" }), name: "<b>Safety</b>" },
    ],
    libraryWith: (items) => withCertifications(...items),
    order: "orderCertifications",
    remove: "deleteCertification",
    addName: "Add a certification",
    movedText: (position, total) =>
      `${isolatedName("Certificate of Care")}: now ${String(position)} of ${String(total)}.`,
    questionOf: (name) => `Delete “${isolatedName(name)}”? You cannot undo this.`,
    confirmText: "Delete the certification",
    heading: certificationsHeading,
  },
});

const arabicName = "سلامة!";

const inSentences = {
  en: {
    remove: `Delete ${arabicName}`,
    question: wholeQuestion(`Delete “\u2068${arabicName}\u2069”? You cannot undo this.`),
    down: `Move down ${arabicName}`,
    moved: `\u2068${arabicName}\u2069: now 2 of 2.`,
    keep: "Keep it",
  },
  es: {
    remove: `Eliminar ${arabicName}`,
    question: wholeQuestion(`¿Eliminar «\u2068${arabicName}\u2069»? No podrás deshacerlo.`, "es"),
    down: `Bajar ${arabicName}`,
    moved: `\u2068${arabicName}\u2069: ahora en el lugar 2 de 2.`,
    keep: "Conservar",
  },
} as const;

/**
 * Measures where some signs of a text stand on the page.
 *
 * @param text - The text, one node of the page.
 * @param part - The signs, which stand in the text once.
 * @returns The box around them.
 */
const boxOf = (text: Node | null | undefined, part: string): DOMRect => {
  const start = text?.textContent?.indexOf(part) ?? -1;
  const range = document.createRange();
  if (text != null && start >= 0) {
    range.setStart(text, start);
    range.setEnd(text, start + part.length);
  }
  return range.getBoundingClientRect();
};

test.for(languageRows)(
  "a name of Arabic letters ends where it is read to its end, in the question and the announcement: $language",
  async (row) => {
    const arabic = testItem(64, { name: arabicName });
    const { announced, container } = await renderLibraryScreen({ library: withCertifications(arabic, bare) });
    await showLanguage(row);
    const { remove, question, down, moved, keep } = inSentences[row.language];

    await button(remove).click();

    const text = page.getByRole("group").element().querySelector("p")?.firstChild;
    const [letters, mark] = [boxOf(text, arabicName.slice(0, -1)), boxOf(text, "!")];
    expect(letters.width).toBeGreaterThan(0);
    expect(mark.width).toBeGreaterThan(0);
    expect(mark.right).toBeLessThanOrEqual(letters.left + 0.5);
    expect(text?.textContent).toBe(question);
    await button(down).click();
    await expect.poll(announced).toBe(moved);
    await button(keep).click();
    expect(announced()).toBe("");
    expect(container.innerHTML).toContain(arabicName);
    expect(container.innerHTML).not.toMatch(/[\u2066-\u2069]/u);
  },
);

/**
 * Renders the library page with the certification "Certificate of Care" and opens its form.
 */
const openCare = async (calls: NonNullable<LibraryMock["calls"]> = {}): Promise<void> => {
  await renderLibraryScreen({ library: withCertifications(care), calls });
  await editCare.click();
  await expect.element(nameField).toHaveFocus();
};

test("a certification shows what it has, in one order, each line 4 pixels under the last one", async () => {
  const { container, textsIn } = await renderLibraryScreen({ library: withCertifications(care, bare) });

  expect(textsIn("certifications", "li:first-child :is(h3, p)")).toEqual([
    "Certificate of Care",
    "Example Board",
    "Issued March 2024",
    "Valid until 2027",
    "https://board.example.test/check",
  ]);
  expect(textsIn("certifications", "li:last-child :is(h3, p)")).toEqual(["First aid"]);
  const link = page.getByRole("link", { name: "https://board.example.test/check", exact: true });
  await expect.element(link).toHaveAttribute("target", "_blank");
  expect(link.element().parentElement?.dir).toBe("auto");
  const lines = [...container.querySelectorAll("#certifications li:first-child :is(h3, p)")];
  const rects = lines.map((line) => line.getBoundingClientRect());
  expect(rects.slice(1).map(({ top }, index) => Math.round(top - (rects[index]?.bottom ?? 0)))).toEqual([4, 4, 4, 4]);
});

test.for(["javascript:alert(1)", "data:text/html,hello", "board.example.test"])(
  "a stored address %s is plain text",
  async (link) => {
    const { container, textsIn } = await renderLibraryScreen({ library: withCertifications({ ...care, link }) });

    expect(textsIn("certifications", "li p").at(-1)).toBe(link);
    expect(container.querySelector("#certifications li a")).toBeNull();
  },
);

test("a certification is added with every value, and edited down to its name", async () => {
  const { textsIn, announced } = await renderLibraryScreen({ library: withCertifications() });
  await addButton.click();
  await expect.element(page.getByRole("form", { name: "New certification", exact: true })).toBeVisible();
  await nameField.fill(" Certificate   of Care ");
  await issuerField.fill("Example  Board");
  await issued.month.selectOptions("March");
  await issued.year.fill("2024");
  await expires.year.fill(" 2027 ");
  await linkField.fill("board.example.test/check");

  await userEvent.keyboard("{Enter}");

  await expect.element(addButton).toHaveFocus();
  expect(announced()).toBe("Added.");
  expect(sentBodies()).toEqual([
    {
      libraryId: mockFilledLibrary.libraryId,
      name: "Certificate of Care",
      issuer: "Example Board",
      issued: "2024-03",
      expires: "2027",
      link: "https://board.example.test/check",
    },
  ]);

  await editCare.click();
  await expect.element(issued.month).toHaveDisplayValue("March");
  await expect.element(expires.month).toHaveDisplayValue("No month");
  await expect.element(expires.year).toHaveValue("2027");
  await issuerField.fill("  ");
  await issued.month.selectOptions("No month");
  await issued.year.fill("");
  await expires.year.fill("");
  await linkField.fill(" ");
  await save.click();

  await expect.element(editCare).toHaveFocus();
  expect(textsIn("certifications", "li :is(h3, p)")).toEqual(["Certificate of Care"]);
  expect(sentBodies()[1]).toEqual({ version: 1, name: "Certificate of Care" });
});

test("the two dates are groups with their own names, and only the name has to be there", async () => {
  await openCare();

  for (const { group, month, year } of [issued, expires]) {
    await expect.element(group).toBeVisible();
    await expect.element(month).toBeVisible();
    await expect.element(year).not.toBeRequired();
  }
  await expect.element(nameField).toBeRequired();
  for (const field of [issuerField, linkField]) {
    await expect.element(field).not.toBeRequired();
  }
  const labels = [...page.getByRole("form").element().querySelectorAll("label")].map(({ textContent }) => textContent);
  expect(labels).toEqual([
    "Name of the certification",
    "Issued by (optional)",
    "Month",
    "Year",
    "Month",
    "Year",
    "Link address (optional)",
  ]);
});

test("a form that is only opened sends nothing", async () => {
  await openCare();

  await save.click();

  await expect.element(editCare).toHaveFocus();
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

const fields = {
  name: nameField,
  issuer: issuerField,
  issued: issued.year,
  expires: expires.year,
  link: linkField,
};

const texts = {
  name: "Enter the name of the certification.",
  long: tooLongText,
  longLink: "This can have 1,000 characters at most.",
  character: wrongCharacterText,
  noYear: "Enter the year too, or choose “No month”.",
  wrongYear: "Enter a year from 1900 to 2100.",
  tooEarly: "The expiry date is before the issue date. Check both dates.",
  link: "Enter a web address, such as https://example.com.",
};

/**
 * Presses "Save" and waits until a field says what is wrong with it and has focus.
 */
const expectRefused = async (field: keyof typeof fields, text: keyof typeof texts): Promise<void> => {
  await save.click();
  const start = new RegExp(`^${texts[text].replaceAll(".", "\\.")}`, "u");
  await expect.element(fields[field]).toHaveAccessibleDescription(start);
  await expect.element(fields[field]).toHaveFocus();
};

test.for([
  { field: "name", typed: "  ", text: "name" },
  { field: "name", typed: "N".repeat(201), text: "long" },
  { field: "name", typed: "Ca\u0007re", text: "character" },
  { field: "issuer", typed: "I".repeat(201), text: "long" },
  { field: "issuer", typed: "Bo\u0007ard", text: "character" },
  { field: "issued", typed: "", text: "noYear" },
  { field: "issued", typed: "1899", text: "wrongYear" },
  { field: "expires", typed: "20x7", text: "wrongYear" },
  { field: "expires", typed: "2023", text: "tooEarly" },
  { field: "link", typed: "javascript:alert(1)", text: "link" },
  { field: "link", typed: `https://example.test/${"a".repeat(980)}`, text: "longLink" },
] as const)("refuses $typed as $field under that field alone: $text", async ({ field, typed, text }) => {
  await openCare();
  await fields[field].fill(typed);

  await expectRefused(field, text);

  expect(page.getByRole("form").element().querySelectorAll("[aria-invalid='true']")).toHaveLength(1);
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

test("a month of the expiry date without its year is refused under that date", async () => {
  await openCare();
  await expires.month.selectOptions("May");
  await expires.year.fill("");

  await save.click();

  await expect.element(expires.year).toHaveAccessibleDescription(texts.noYear);
  await expect.element(issued.year).not.toHaveAccessibleDescription();
  await expires.month.selectOptions("No month");
  await expect.element(expires.year).not.toHaveAccessibleDescription();
  await save.click();
  await expect.element(editCare).toHaveFocus();
  expect(sentBodies()).toHaveLength(1);
  expect(sentBodies()[0]).not.toHaveProperty("expires");
});

test.for([
  { field: "name", code: "Required", text: "name" },
  { field: "name", code: "TooLong", text: "long" },
  { field: "name", code: "Invalid", text: "character" },
  { field: "issuer", code: "TooLong", text: "long" },
  { field: "issuer", code: "Invalid", text: "character" },
  { field: "issued", code: "Required", text: "noYear" },
  { field: "expires", code: "Invalid", text: "tooEarly" },
  { field: "link", code: "TooLong", text: "longLink" },
  { field: "link", code: "Invalid", text: "link" },
] as const)("shows the answer $code of the server for $field on that field", async ({ field, code, text }) => {
  await openCare({ editCertification: [{ field, code }] });
  await nameField.fill("Night care");

  await expectRefused(field, text);

  await expect.element(nameField).toHaveValue("Night care");
});

test("long values break inside the card of the narrowest page, as lines and in the form", async () => {
  await resizePage(phoneWidth);
  const long = {
    ...care,
    name: "N".repeat(200),
    issuer: "I".repeat(200),
    link: `https://example.test/${"a".repeat(979)}`,
  };
  const { container } = await renderLibraryScreen({ library: withCertifications(long) });

  expect(rightmostIn(container.querySelector("#certifications li"))).toBeLessThanOrEqual(phoneWidth - 16);
  await button(`Edit ${long.name}`).click();
  await expect.element(nameField).toHaveFocus();

  expect(rightmostIn(container.querySelector("#certifications form"))).toBeLessThanOrEqual(phoneWidth - 16);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(phoneWidth);
});
