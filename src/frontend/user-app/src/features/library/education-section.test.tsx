import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { mockFilledLibrary, releaseHeldLibraryRequests, sentLibraryRequests } from "@/api";
import type { EducationResponseDto, LibraryMock, LibraryResponseDto } from "@/api";
import { waitForArrival } from "@/shared/testing";
import { changedSinceText } from "./item-form-cases";
import {
  button,
  formField,
  heading,
  kindCases,
  languageRows,
  libraryWith,
  renderLibraryScreen,
  resizePage,
  showLanguage,
  testItem,
} from "./library-test-page";

const diploma = {
  ...testItem(1, { qualification: "Diploma in Clocks", institution: "Example Academy", location: "Porto" }),
  end: "2016-06",
  runs: [
    { text: "Graduated with ", bold: false },
    { text: "honours", bold: true },
  ],
} satisfies EducationResponseDto;

const degree = testItem(2, { qualification: "BSc in Physics", institution: "Example University" });

const course = testItem(3, { qualification: "<b>Course</b> in Repair", institution: "Sample School", start: "2021" });

const withEducation = (...education: readonly EducationResponseDto[]): LibraryResponseDto =>
  libraryWith({ education: [...education] });

const [addButton, save] = [button("Add an education entry"), button("Save")];

const form = page.getByRole("form");

const details = form.getByRole("textbox", { name: "Details, such as a grade or a thesis (optional)", exact: true });

const [qualification, institution] = [formField("Qualification"), formField("Institution")];

const [location, linkField] = [formField("Location (optional)"), formField("Link address")];

const [startMonth, startYear, endYear] = [formField("Start month"), formField("Start year"), formField("End year")];

const studiesHere = formField("I study here now");

const educationHeading = heading("Education");

const editTyped = page.getByRole("button", { name: /^Edit Typed diplom/u });

kindCases({
  edit: {
    name: "an edit of an education entry",
    operation: "editEducation",
    library: withEducation(diploma, degree),
    open: () => button("Edit Diploma in Clocks").click(),
    field: qualification,
    typed: "Typed diploma",
    kept: {
      operation: "editEducation",
      version: 2,
      title: "Edit education entry",
      edit: editTyped,
      gone: { library: withEducation(degree), focus: educationHeading },
    },
    changed: {
      library: withEducation({ ...diploma, version: 4, qualification: "Other diploma" }, degree),
      savedText: "Other diploma",
      version: 4,
      edit: page.getByRole("button", { name: /^Edit (?:Other|Typed) diploma$/u }),
    },
    gone: { what: "item", library: withEducation(degree), focus: educationHeading },
  },
  add: {
    name: "a new education entry",
    operation: "addEducation",
    library: withEducation(degree),
    open: async () => {
      await addButton.click();
      await institution.fill("Sample College");
    },
    field: qualification,
    typed: "Typed diploma",
    kept: {
      operation: "editEducation",
      version: 1,
      title: "Edit education entry",
      edit: editTyped,
      gone: { library: withEducation(degree), focus: educationHeading },
    },
  },
  list: {
    name: "the education",
    items: [
      { item: diploma, name: "Diploma in Clocks" },
      { item: degree, name: "BSc in Physics" },
      { item: course, name: "<b>Course</b> in Repair" },
    ],
    libraryWith: (items) => withEducation(...items),
    order: "orderEducation",
    remove: "deleteEducation",
    addName: "Add an education entry",
    movedText: (position, total) => `Diploma in Clocks: now ${String(position)} of ${String(total)}.`,
    questionOf: (name) => `Delete “${name}”? You cannot undo this.`,
    confirmText: "Delete the education entry",
    heading: educationHeading,
  },
});

/**
 * Renders the page with education entries.
 *
 * @returns The readers of the page, and the texts of the entries in their order.
 */
const renderEducation = async (education: readonly EducationResponseDto[], calls: LibraryMock["calls"] = {}) => {
  const rendered = await renderLibraryScreen({ library: withEducation(...education), calls });
  return { ...rendered, linesNow: () => rendered.textsIn("education", "li :is(h3, p)") };
};

/**
 * Opens the form of a new entry with what every entry needs.
 */
const openNewEntry = async (): Promise<void> => {
  await addButton.click();
  await qualification.fill("BSc in Testing");
  await institution.fill("Sample College");
};

const sentBodies = () => sentLibraryRequests().map(({ body }) => body);

test("an entry shows its lines in one order, and a part that is not filled is left out", async () => {
  const { linesNow } = await renderEducation([diploma, degree, course]);

  expect(linesNow()).toEqual([
    "Diploma in Clocks",
    "Example Academy",
    "June 2016",
    "Porto",
    "Graduated with honours",
    "BSc in Physics",
    "Example University",
    "<b>Course</b> in Repair",
    "Sample School",
    "2021 – present",
  ]);
  await expect.element(page.getByRole("heading", { name: "Diploma in Clocks", level: 3 })).toBeVisible();
  await expect.element(page.getByText("honours", { exact: true })).toHaveStyle({ fontWeight: "700" });
  await expect.element(page.getByText("Porto", { exact: true })).toHaveStyle({ fontSize: "13px", fontWeight: "400" });
});

test("the entry of the filled library stands under its heading", async () => {
  const { textsIn } = await renderLibraryScreen({ library: mockFilledLibrary });

  const stored = ["Diploma in Measuring", "Example Academy", "September 2012 – 2016", "Porto"];
  expect(textsIn("education", "li :is(h3, p)")).toEqual([...stored, "Wrote about slow clocks"]);
});

test("adds an entry with every part, gives focus to the add button, and the next form is empty", async () => {
  const { linesNow, announced } = await renderEducation([degree]);
  await addButton.click();
  await expect.element(page.getByRole("form", { name: "New education entry", exact: true })).toBeVisible();
  await expect.element(qualification).toHaveFocus();
  await qualification.fill("  Diploma  in Maps ");
  await institution.fill("Sample College");
  await location.fill(" Braga ");
  await startMonth.selectOptions("September");
  await startYear.fill("2020");
  await endYear.fill("2023");
  await details.click();
  await userEvent.keyboard("Drew old harbours");

  await save.click();

  await expect.element(addButton).toHaveFocus();
  expect(announced()).toBe("Added.");
  expect(linesNow().slice(2)).toEqual([
    "Diploma in Maps",
    "Sample College",
    "September 2020 – 2023",
    "Braga",
    "Drew old harbours",
  ]);
  const values = { qualification: "Diploma in Maps", institution: "Sample College", location: "Braga" };
  const runs = [{ text: "Drew old harbours", bold: false }];
  const { libraryId } = mockFilledLibrary;
  expect(sentBodies()).toEqual([{ libraryId, ...values, start: "2020-09", end: "2023", runs }]);
  await addButton.click();
  await expect.element(qualification).toHaveValue("");
});

test("Save on empty fields names the two parts that are missing, and says nothing about the others", async () => {
  await renderEducation([]);
  await addButton.click();
  await expect.element(qualification).toHaveAccessibleDescription(/^A degree, a diploma or a course of study/u);

  await save.click();

  await expect.element(qualification).toHaveFocus();
  await expect.element(qualification).toHaveAccessibleDescription(/Enter the qualification\./u);
  await expect.element(institution).toHaveAccessibleDescription("Enter the institution.");
  expect(form.getByText(/^Enter /u).elements()).toHaveLength(2);
  for (const optional of [location, startYear, endYear, details]) {
    await expect.element(optional).not.toBeRequired();
    await expect.element(optional).not.toHaveAttribute("aria-invalid", "true");
  }
  await qualification.fill("BSc in Testing");
  await institution.fill("Sample College");
  await save.click();
  await expect.element(addButton).toHaveFocus();
  const required = { qualification: "BSc in Testing", institution: "Sample College" };
  expect(sentBodies()).toEqual([{ libraryId: mockFilledLibrary.libraryId, ...required }]);
});

test.for([
  {
    fault: "a start without an end",
    typed: { start: "2020" },
    at: endYear,
    text: "Enter the year it ended, or tick “I study here now”. If you do not know the end, remove the start.",
  },
  {
    fault: "the box without a start",
    typed: { box: true },
    at: startYear,
    text: "Enter the year it started, or untick “I study here now”.",
  },
  {
    fault: "a month without its year",
    typed: { month: "May", end: "2020" },
    at: startYear,
    text: "Enter the year too, or choose “No month”.",
  },
  {
    fault: "a year that is none",
    typed: { end: "1899" },
    at: endYear,
    text: "Enter a year from 1900 to 2100.",
  },
  {
    fault: "an end before the start",
    typed: { start: "2020", end: "2019" },
    at: endYear,
    text: "The end is before the start. Check both dates.",
  },
])("the dates refuse $fault", async ({ typed, at, text }) => {
  const { start = "", end = "", month, box = false } = typed;
  await renderEducation([]);
  await openNewEntry();
  await startMonth.selectOptions(month ?? "No month");
  await startYear.fill(start);
  await endYear.fill(end);
  await (box ? studiesHere.click() : undefined);

  await save.click();

  await expect.element(at).toHaveFocus();
  await expect.element(at).toHaveAccessibleDescription(text);
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

test("a stored start alone opens with the box ticked, and unticked it asks for the end", async () => {
  const { linesNow } = await renderEducation([course]);
  await button("Edit <b>Course</b> in Repair").click();
  await expect.element(studiesHere).toBeChecked();
  await expect.element(endYear).not.toBeInTheDocument();

  await studiesHere.click();
  await endYear.fill("2022");
  await save.click();

  await expect.element(button("Edit <b>Course</b> in Repair")).toHaveFocus();
  expect(linesNow().at(-1)).toBe("2021 – 2022");
  expect(sentBodies()).toMatchObject([{ version: 1, start: "2021", end: "2022" }]);
});

/**
 * Opens the field for the address of the last word of the diploma in its open form.
 */
const openLinkOfHonours = async (): Promise<void> => {
  await details.click();
  await userEvent.keyboard(`{End}{Shift>}${"{ArrowLeft}".repeat("honours".length)}{/Shift}`);
  await button("Link").click();
};

test("a typed address in the details is set by Save, and a wrong one stops it and has focus", async () => {
  await renderEducation([diploma]);
  await button("Edit Diploma in Clocks").click();
  await openLinkOfHonours();
  await linkField.fill("javascript:alert(1)");

  await save.click();

  await expect.element(linkField).toHaveFocus();
  await expect.element(linkField).toHaveAccessibleDescription(/^Enter a web address or an e-mail link, such as/u);
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
  await linkField.fill("example.test/honours");
  await save.click();

  await expect.element(button("Edit Diploma in Clocks")).toHaveFocus();
  const address = "https://example.test/honours";
  await expect.element(page.getByRole("link", { name: "honours" })).toHaveAttribute("href", address);
  expect(sentBodies()).toMatchObject([{ runs: [{ text: "Graduated with " }, { text: "honours", link: address }] }]);
});

test("an address typed in the details while the save runs is kept, and the next save has it", async () => {
  await renderEducation([diploma], { editEducation: "loading" });
  await button("Edit Diploma in Clocks").click();
  await location.fill("Braga");
  await save.click();
  await expect.poll(sentBodies).toHaveLength(1);
  await openLinkOfHonours();
  await linkField.fill("https://example.test/list");

  releaseHeldLibraryRequests();

  await expect.element(form.getByRole("status")).toHaveTextContent(changedSinceText);
  await expect.element(linkField).toHaveValue("https://example.test/list");
  await save.click();
  await expect.poll(sentBodies).toHaveLength(2);
  const runs = [{ text: "Graduated with " }, { text: "honours", link: "https://example.test/list" }];
  expect(sentBodies()[1]).toMatchObject({ version: 2, location: "Braga", runs });
});

test("an edit that changes nothing sends nothing and closes", async () => {
  await renderEducation([diploma]);
  await button("Edit Diploma in Clocks").click();
  await expect.element(qualification).toHaveFocus();

  await save.click();

  await expect.element(button("Edit Diploma in Clocks")).toHaveFocus();
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

test("a stored address of another scheme in the details is no link", async () => {
  const runs = [{ text: "Thesis", bold: false, link: "javascript:alert(1)" }];
  const { linesNow } = await renderEducation([{ ...degree, runs }]);

  expect(linesNow().at(-1)).toBe("Thesis");
  expect(page.getByRole("link", { name: "Thesis" }).elements()).toEqual([]);
});

const tooLong = "This can have 200 characters at most.";

const wrongCharacter = "This text holds a character that cannot be saved. Delete the text and type it again.";

test.for([
  { field: "qualification", at: qualification, code: "TooLong", limit: 200, text: tooLong },
  { field: "qualification", at: qualification, code: "Invalid", text: wrongCharacter },
  { field: "institution", at: institution, code: "TooLong", limit: 200, text: tooLong },
  { field: "institution", at: institution, code: "Invalid", text: wrongCharacter },
  { field: "location", at: location, code: "TooLong", limit: 200, text: tooLong },
  { field: "location", at: location, code: "Invalid", text: wrongCharacter },
  { field: "runs", at: details, code: "TooLong", limit: 2000, text: "This can have 2,000 characters at most." },
  {
    field: "runs",
    at: details,
    code: "TooLong",
    limit: 4000,
    text: "This text has too many bold parts and links. Use fewer of them.",
  },
  { field: "runs", at: details, code: "Invalid", text: wrongCharacter },
  { field: "runs.link", at: details, code: "TooLong", limit: 1000, text: "This can have 1,000 characters at most." },
] as const)("the server refuses $field with $code $limit: its words stand at the field", async (refusal) => {
  const { field, at, code, text } = refusal;
  const limit = "limit" in refusal ? { limit: refusal.limit } : {};
  await renderEducation([diploma], { editEducation: [{ field, code, ...limit }] });
  await button("Edit Diploma in Clocks").click();
  await qualification.fill("Diploma in Watches");

  await save.click();

  await expect.element(at).toHaveFocus();
  await expect.element(at).toHaveAttribute("aria-invalid", "true");
  await expect.element(form.getByText(text, { exact: true })).toBeVisible();
});

test.for([qualification, institution, location])("201 characters in a line are not sent", async (at) => {
  await renderEducation([]);
  await openNewEntry();
  await at.fill("q".repeat(201));

  await save.click();

  await expect.element(at).toHaveFocus();
  await expect.element(form.getByText(tooLong, { exact: true })).toBeVisible();
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

test.for(languageRows)("long texts wrap in the card at 320 pixels: $language", async (row) => {
  await resizePage(320);
  const long = "W".repeat(200);
  const runs = [{ text: "D".repeat(2000), bold: false }];
  await renderEducation([{ ...degree, qualification: long, institution: long, location: long, runs }]);
  await showLanguage(row);

  const card = page.getByRole("heading", { name: long, exact: true }).element().closest("ul");
  const right = Math.max(...[...(card?.querySelectorAll("*") ?? [])].map((part) => part.getBoundingClientRect().right));

  expect(right).toBeLessThanOrEqual((card?.getBoundingClientRect().right ?? 0) - 16);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
});

test("a form with details is 560 pixels wide and its other fields 400", async () => {
  await resizePage(1000);
  await renderEducation([]);
  await addButton.click();
  const widthOf = (part: Element | null) => part?.getBoundingClientRect().width;

  expect(widthOf(form.element())).toBe(560);
  expect([qualification, institution, location].map((field) => widthOf(field.element()))).toEqual([400, 400, 400]);
  expect(widthOf(details.element().closest("[class*='area']:not([role])"))).toBe(560);
});
