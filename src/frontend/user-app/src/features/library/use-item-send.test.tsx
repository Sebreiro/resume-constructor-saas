import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { applyLibraryMock, releaseHeldLibraryRequests, sentLibraryRequests } from "@/api";
import type { LibraryResponseDto, LibraryCallAnswer, LibraryOperationName } from "@/api";
import { changedSinceText } from "./item-form-cases";
import { button, formField, libraryWith, renderLibraryScreen, testItem } from "./library-test-page";

/**
 * The stored dates of an item, and what else differs from a bare one.
 */
type Values = Readonly<Record<string, string>>;

/**
 * A kind of item with dates: a stored item with a name alone, and the form of it.
 */
interface DatedKind {
  readonly kind: string;
  readonly operation: LibraryOperationName;
  readonly name: string;

  /** The member of the request that holds the name, and the label of its field. */
  readonly named: readonly [member: string, label: string];

  /** What a request has to hold beside the name. */
  readonly others?: Values;

  /** Makes the library with the item in a version. */
  readonly libraryOf: (version: number, values: Values) => LibraryResponseDto;
}

const itemOf = (version: number, values: Values) => ({ ...testItem(1, values), version });

const education: DatedKind = {
  kind: "an education entry",
  operation: "editEducation",
  name: "BSc in Physics",
  named: ["qualification", "Qualification"],
  others: { institution: "Example University" },
  libraryOf: (version, { qualification = "", institution = "", ...dates }) =>
    libraryWith({ education: [{ ...itemOf(version, dates), qualification, institution }] }),
};

const project: DatedKind = {
  kind: "a project",
  operation: "editProject",
  name: "Tide table",
  named: ["name", "Name of the project"],
  libraryOf: (version, { name = "", ...dates }) => libraryWith({ projects: [{ ...itemOf(version, dates), name }] }),
};

const ownItem: DatedKind = {
  kind: "an item of an own section",
  operation: "editCustomItem",
  name: "Concert",
  named: ["title", "Title"],
  libraryOf: (version, { title = "", ...dates }) =>
    libraryWith({
      customSections: [testItem(2, { title: "Volunteering", items: [{ ...itemOf(version, dates), title }] })],
    }),
};

const certification: DatedKind = {
  kind: "a certification",
  operation: "editCertification",
  name: "First aid",
  named: ["name", "Name of the certification"],
  libraryOf: (version, { name = "", ...dates }) =>
    libraryWith({ certifications: [{ ...itemOf(version, dates), name }] }),
};

/**
 * A row of a test: a kind, and a choice in its dates.
 */
type Row = DatedKind & DateChoice;

/**
 * A choice in the dates that no request can carry yet, and how it is taken back.
 */
interface DateChoice {
  readonly choice: string;

  /** The stored dates the form starts with. */
  readonly dates: Values;

  readonly choose: () => Promise<void>;
  readonly takeBack: () => Promise<void>;

  /** Expects the choice in the form. */
  readonly expectChosen: () => Promise<void>;

  /** Fills what the choice still asks for, so it can be saved. */
  readonly complete: () => Promise<void>;

  /** The dates the next request then carries. */
  readonly completed: Values;
}

const monthChoice = (edge: "start" | "end"): DateChoice => {
  const [month, year] = edge === "start" ? ["Start month", "Start year"] : ["End month", "End year"];
  const isStart = edge === "start";
  return {
    choice: `the month of the ${edge}`,
    dates: {},
    choose: () => formField(month).selectOptions("June"),
    takeBack: () => formField(month).selectOptions("No month"),
    expectChosen: () => expect.element(formField(month)).toHaveDisplayValue("June"),
    complete: async () => {
      await formField(year).fill("2020");
      await (isStart ? formField("End year").fill("2021") : undefined);
    },
    completed: isStart ? { start: "2020-06", end: "2021" } : { end: "2020-06" },
  };
};

const boxChoices = (label: string): readonly DateChoice[] => [
  {
    choice: "the box ticked",
    dates: {},
    choose: () => formField(label).click(),
    takeBack: () => formField(label).click(),
    expectChosen: () => expect.element(formField(label)).toBeChecked(),
    complete: () => formField("Start year").fill("2020"),
    completed: { start: "2020" },
  },
  {
    choice: "the box unticked",
    dates: { start: "2019-03" },
    choose: () => formField(label).click(),
    takeBack: () => formField(label).click(),
    expectChosen: () => expect.element(formField(label)).not.toBeChecked(),
    complete: () => formField("End year").fill("2020"),
    completed: { start: "2019-03", end: "2020" },
  },
];

const groupMonthChoice = (group: string, member: string): DateChoice => {
  const date = page.getByRole("group", { name: group, exact: true });
  const month = date.getByLabelText("Month", { exact: true });
  return {
    choice: `the month of "${group}"`,
    dates: {},
    choose: () => month.selectOptions("June"),
    takeBack: () => month.selectOptions("No month"),
    expectChosen: () => expect.element(month).toHaveDisplayValue("June"),
    complete: () => date.getByLabelText("Year", { exact: true }).fill("2020"),
    completed: { [member]: "2020-06" },
  };
};

const rows: readonly Row[] = [
  ...[
    { ...education, box: "I study here now" },
    { ...project, box: "I still work on it" },
    { ...ownItem, box: "It is still going on" },
  ].flatMap(({ box, ...kind }) =>
    [monthChoice("start"), monthChoice("end"), ...boxChoices(box)].map((choice) => ({ ...kind, ...choice })),
  ),
  { ...certification, ...groupMonthChoice("Issue date (optional)", "issued") },
  { ...certification, ...groupMonthChoice("Expiry date (optional)", "expires") },
];

const form = page.getByRole("form");

const save = button("Save");

const typedName = "A name that is typed";

const sentBodies = () => sentLibraryRequests().map(({ body }) => body);

/**
 * Opens the form of the stored item, types another name and presses "Save". The server holds the answer.
 *
 * @returns The members a request holds then, but the version and the dates.
 */
const holdSave = async (row: DatedKind, dates: Values, answer: LibraryCallAnswer): Promise<Values> => {
  const { libraryOf, name, named, others = {}, operation } = row;
  const [member, label] = named;
  await renderLibraryScreen({
    library: libraryOf(1, { ...others, [member]: name, ...dates }),
    calls: { [operation]: answer },
  });
  await button(`Edit ${name}`).click();
  await formField(label).fill(typedName);
  await save.click();
  await expect.poll(sentBodies).toHaveLength(1);
  return { ...others, [member]: typedName };
};

test.for(rows)("$kind, $choice while the save runs: the form stays with it, and no request has it", async (row) => {
  const members = await holdSave(row, row.dates, "loading");
  await row.choose();

  releaseHeldLibraryRequests();

  await expect.element(form.getByRole("status")).toHaveTextContent(changedSinceText);
  await row.expectChosen();
  await row.complete();
  await applyLibraryMock({ calls: { [row.operation]: "ok" } });
  await save.click();
  await expect.element(form).not.toBeInTheDocument();
  expect(sentBodies()).toEqual([
    { version: 1, ...members, ...row.dates },
    { version: 2, ...members, ...row.completed },
  ]);
});

test.for(rows)("$kind, $choice and taken back while the save runs: the form closes", async (row) => {
  await holdSave(row, row.dates, "loading");
  await row.choose();
  await row.takeBack();

  releaseHeldLibraryRequests();

  await expect.element(form).not.toBeInTheDocument();
  await expect.element(page.getByText("Saved.", { exact: true })).toBeInTheDocument();
  expect(sentBodies()).toHaveLength(1);
});

test.for(rows)("$kind, $choice while a save runs that finds another version: the choice is shown", async (row) => {
  const members = await holdSave(row, row.dates, { late: "ItemChanged" });
  await applyLibraryMock({ library: row.libraryOf(4, { ...members, ...row.dates }) });
  await row.choose();

  releaseHeldLibraryRequests();

  await expect.element(form.getByRole("group", { name: "Saved now", exact: true })).toBeVisible();
  await row.expectChosen();
  await expect.element(page.getByText("Saved.", { exact: true })).not.toBeInTheDocument();
});

const storedDates = [
  ...[education, project, ownItem].flatMap((kind) =>
    [{ start: "2019-03" }, { start: "2019", end: "2020-06" }, { end: "2020" }].map((dates) => ({ ...kind, dates })),
  ),
  { ...certification, dates: { issued: "2019-03", expires: "2020" } },
];

test.for(storedDates)("$kind with $dates: a stored item that says what the form says closes it", async (row) => {
  const members = await holdSave(row, row.dates, { late: "ItemChanged" });
  await applyLibraryMock({ library: row.libraryOf(4, { ...members, ...row.dates }) });

  releaseHeldLibraryRequests();

  await expect.element(form).not.toBeInTheDocument();
  await expect.element(page.getByText("Saved.", { exact: true })).toBeInTheDocument();
  expect(sentBodies()).toHaveLength(1);
});
