import { expect, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { mockEmptyLibrary, mockFilledLibrary, releaseHeldLibraryRequests, sentLibraryRequests } from "@/api";
import type { LibraryMock, ProjectResponseDto } from "@/api";
import { waitForArrival } from "@/shared/testing";
import { changedSinceText } from "./item-form-cases";
import {
  testItem,
  libraryWith,
  renderLibraryScreen,
  kindCases,
  heading,
  button,
  formField,
  languageRows,
  showLanguage,
  resizePage,
} from "./library-test-page";

const atlas: ProjectResponseDto = {
  ...testItem(11, { name: "Harbour atlas", link: "https://atlas.example.test/maps", start: "2021" }),
  runs: [
    { text: "Shows ", bold: false },
    { text: "old harbours", bold: true },
  ],
};

const [bare, marked] = [
  testItem(12, { name: "Tide table" }),
  testItem(13, { name: "<b>Fog</b> bell", end: "2019-04" }),
];

const withProjects = (...projects: readonly ProjectResponseDto[]) => libraryWith({ projects: [...projects] });

const [projects, form] = [page.getByRole("region", { name: "Projects", exact: true }), page.getByRole("form")];

const [name, link, startYear] = [
  formField("Name of the project"),
  formField("Link address (optional)"),
  formField("Start year"),
];

const [worksOnIt, endYear] = [formField("I still work on it"), formField("End year")];

const description = form.getByRole("textbox", { name: "Description (optional)", exact: true });

const [addProject, save, editAtlas] = [button("Add a project"), button("Save"), button("Edit Harbour atlas")];

const onlyBare = { library: withProjects(bare), focus: heading("Projects") };

const typedKept = {
  operation: "editProject",
  title: "Edit project",
  edit: page.getByRole("button", { name: /^Edit Typed nam/u }),
  gone: onlyBare,
} as const;

const typedName = { field: name, typed: "Typed name" };

kindCases({
  edit: {
    ...typedName,
    name: "an edit of a project",
    operation: "editProject",
    library: withProjects(atlas, bare),
    open: () => editAtlas.click(),
    kept: { ...typedKept, version: 2 },
    changed: {
      library: withProjects({ ...atlas, version: 7, name: "Other name" }, bare),
      savedText: "Other name",
      version: 7,
      edit: page.getByRole("button", { name: /^Edit (?:Other|Typed) name$/u }),
    },
    gone: { what: "item", ...onlyBare },
  },
  add: {
    ...typedName,
    name: "a new project",
    operation: "addProject",
    library: withProjects(bare),
    open: () => addProject.click(),
    kept: { ...typedKept, version: 1 },
  },
  list: {
    name: "the projects",
    items: [
      { item: atlas, name: "Harbour atlas" },
      { item: bare, name: "Tide table" },
      { item: marked, name: "<b>Fog</b> bell" },
    ],
    libraryWith: (items) => withProjects(...items),
    order: "orderProjects",
    remove: "deleteProject",
    addName: "Add a project",
    movedText: (position, total) => `Harbour atlas: now ${String(position)} of ${String(total)}.`,
    questionOf: (project) => `Delete “${project}”? You cannot undo this.`,
    confirmText: "Delete the project",
    heading: heading("Projects"),
  },
});

/**
 * Renders the page with projects.
 *
 * @returns The reader of the texts of the projects in their order, and the one of the announcement region.
 */
const renderProjects = async (stored: readonly ProjectResponseDto[], calls: LibraryMock["calls"] = {}) => {
  const { textsIn, announced } = await renderLibraryScreen({ library: withProjects(...stored), calls });
  return { linesNow: () => textsIn("projects", "li :is(h3, p)"), announced };
};

/**
 * Presses "Save" and expects that a field refuses what it holds before anything is sent.
 */
const expectRefusal = async (at: typeof name, text: string | RegExp): Promise<void> => {
  await save.click();

  await expect.element(at).toHaveFocus();
  await expect.element(at).toHaveAccessibleDescription(text);
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
};

test("a project shows its lines in one order, and a part that is not filled is left out", async () => {
  const { linesNow } = await renderProjects([atlas, bare, marked]);

  const atlasLines = ["Harbour atlas", "2021 – present", "https://atlas.example.test/maps", "Shows old harbours"];
  expect(linesNow()).toEqual([...atlasLines, "Tide table", "<b>Fog</b> bell", "April 2019"]);
  await expect.element(projects.getByRole("heading", { name: "Tide table", level: 3 })).toBeVisible();
  const shown = projects.getByRole("link", { name: "https://atlas.example.test/maps", exact: true });
  await expect.element(shown).toHaveAttribute("href", "https://atlas.example.test/maps");
  await expect.element(shown).toHaveAttribute("target", "_blank");
  await expect.element(shown).toHaveAttribute("rel", "noopener noreferrer");
});

test("the project of the filled library stands under its heading", async () => {
  const { textsIn } = await renderLibraryScreen({ library: mockFilledLibrary });

  const stored = ["Garden planner", "2020 – present", "https://garden.example.test/plan", "Tells when to sow"];
  expect(textsIn("projects", "li :is(h3, p)")).toEqual(stored);
});

test("a stored address of another scheme is plain text, as the link and in the description", async () => {
  const unsafe = "javascript:alert(1)";
  const { linesNow } = await renderProjects([
    { ...bare, link: unsafe, runs: [{ text: "Press here", bold: false, link: unsafe }] },
  ]);

  expect(linesNow()).toEqual(["Tide table", unsafe, "Press here"]);
  expect(projects.getByRole("link").elements()).toEqual([]);
});

test("adds a project with every part, puts https:// before its link, and gives focus to the add button", async () => {
  const { linesNow, announced } = await renderProjects([bare]);
  await addProject.click();
  await expect.element(page.getByRole("form", { name: "New project", exact: true })).toBeVisible();
  await expect.element(name).toHaveFocus();
  await expect.element(link).toHaveAccessibleDescription("Without https:// at the start, the app adds it.");
  await name.fill(" Kite  log ");
  await link.fill(" example.test/demo ");
  await startYear.fill("2021");
  await worksOnIt.click();
  await description.click();
  await userEvent.keyboard("Counts windy days{Enter}");

  await expect.element(addProject).toHaveFocus();
  expect(announced()).toBe("Added.");
  const demo = "https://example.test/demo";
  expect(linesNow()).toEqual(["Tide table", "Kite log", "2021 – present", demo, "Counts windy days"]);
  const runs = [{ text: "Counts windy days", bold: false }];
  const body = { libraryId: mockEmptyLibrary.libraryId, name: "Kite log", link: demo, start: "2021", runs };
  expect(sentLibraryRequests()).toEqual([{ operation: "addProject", id: undefined, body }]);
});

test("a project needs its name alone", async () => {
  const { linesNow } = await renderProjects([]);
  await addProject.click();

  await expectRefusal(name, "Enter the name of the project.");

  expect(form.getByText(/^Enter /u).elements()).toHaveLength(1);
  for (const optional of [link, startYear, endYear, description]) {
    await expect.element(optional).not.toBeRequired();
  }
  await name.fill("Kite log");
  await save.click();
  await expect.element(addProject).toHaveFocus();
  expect(linesNow()).toEqual(["Kite log"]);
  const body = { libraryId: mockEmptyLibrary.libraryId, name: "Kite log" };
  expect(sentLibraryRequests()).toEqual([{ operation: "addProject", id: undefined, body }]);
});

const noWebAddress = /^Enter a web address, such as https:\/\/example\.com\./u;

test.for([
  { fault: "another scheme", address: "javascript:alert(1)", text: noWebAddress },
  { fault: "an e-mail link", address: "mailto:ada@example.test", text: noWebAddress },
  {
    fault: "1,001 characters",
    address: `https://example.test/${"a".repeat(980)}`,
    text: /^This can have 1,000 characters at most\./u,
  },
])("the link refuses $fault", async ({ address, text }) => {
  await renderProjects([bare]);
  await button("Edit Tide table").click();
  await link.fill(address);

  await expectRefusal(link, text);
});

test("a start without an end and the box without a start are refused with the words of the box", async () => {
  await renderProjects([]);
  await addProject.click();
  await name.fill("Kite log");
  await startYear.fill("2021");

  const endForBox =
    "Enter the year it ended, or tick “I still work on it”. If you do not know the end, remove the start.";
  await expectRefusal(endYear, endForBox);
  await worksOnIt.click();
  await startYear.fill("");
  await expectRefusal(startYear, "Enter the year it started, or untick “I still work on it”.");
});

const address = formField("Link address");

/**
 * Selects the whole description and opens the field for its address.
 */
const openLinkOfAll = async (): Promise<void> => {
  await description.click();
  await userEvent.keyboard("{ControlOrMeta>}a{/ControlOrMeta}");
  await button("Link").click();
};

test("a typed address in the description is set by Save, and a wrong one stops it", async () => {
  await renderProjects([atlas]);
  await editAtlas.click();
  await expect.element(worksOnIt).toBeChecked();
  await openLinkOfAll();
  await address.fill("data:text/html,x");

  await expectRefusal(address, /^Enter a web address or an e-mail link, such as/u);

  await address.fill("example.test/harbours");
  await save.click();
  await expect.element(editAtlas).toHaveFocus();
  const set = { link: "https://example.test/harbours" };
  expect(sentLibraryRequests()).toMatchObject([{ body: { version: 1, start: "2021", runs: [set, set] } }]);
});

test("an address typed in the description while the project is added keeps its form open", async () => {
  await renderProjects([], { addProject: "loading" });
  await addProject.click();
  await name.fill("Kite log");
  await description.fill("Counts windy days");
  await save.click();
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  await openLinkOfAll();
  await address.fill("example.test/wind");

  releaseHeldLibraryRequests();

  await expect.element(form.getByRole("status")).toHaveTextContent(changedSinceText);
  await expect.element(address).toHaveValue("example.test/wind");
  await expect.element(page.getByRole("form", { name: "Edit project", exact: true })).toBeVisible();
});

test("an edit takes the link and the dates away, and one that changes nothing sends nothing", async () => {
  const { linesNow } = await renderProjects([atlas]);
  await editAtlas.click();
  await save.click();
  await expect.element(editAtlas).toHaveFocus();
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);

  await editAtlas.click();
  await link.fill("");
  await startYear.fill("");
  await worksOnIt.click();
  await save.click();

  await expect.element(editAtlas).toHaveFocus();
  expect(linesNow()).toEqual(["Harbour atlas", "Shows old harbours"]);
  const { runs } = atlas;
  expect(sentLibraryRequests()).toMatchObject([{ operation: "editProject", id: atlas.id }]);
  expect(sentLibraryRequests()[0]?.body).toEqual({ version: 1, name: "Harbour atlas", runs });
});

const wrongCharacter = "This text holds a character that cannot be saved. Delete the text and type it again.";

const [tooMixed, tooEarly] = [
  "This text has too many bold parts and links. Use fewer of them.",
  "The end is before the start. Check both dates.",
];

test.for([
  ["name", name, { code: "TooLong", limit: 200 }, "This can have 200 characters at most."],
  ["name", name, { code: "Invalid" }, wrongCharacter],
  ["link", link, { code: "TooLong", limit: 1000 }, "This can have 1,000 characters at most."],
  ["link", link, { code: "Invalid" }, "Enter a web address, such as https://example.com."],
  ["start", startYear, { code: "Required" }, "Enter the year it started, or untick “I still work on it”."],
  ["start", startYear, { code: "Invalid" }, "Enter a year from 1900 to 2100."],
  ["end", endYear, { code: "Invalid" }, tooEarly],
  ["runs", description, { code: "TooLong", limit: 2000 }, "This can have 2,000 characters at most."],
  ["runs", description, { code: "TooLong", limit: 80 }, tooMixed],
  ["runs", description, { code: "Invalid" }, wrongCharacter],
  ["runs.link", description, { code: "Invalid" }, /^Enter a web address or an e-mail link, such as/u],
] as const)("the server refuses %s with %o: its words stand at the field", async ([field, at, error, text]) => {
  await renderProjects([{ ...atlas, end: "2022" }], { editProject: [{ field, ...error }] });
  await editAtlas.click();
  await name.fill("Harbour book");

  await save.click();

  await expect.element(at).toHaveFocus();
  await expect.element(at).toHaveAttribute("aria-invalid", "true");
  await expect.element(form.getByText(text)).toBeVisible();
});

/**
 * Measures the right edge of everything in a part of the page.
 */
const rightEdgeIn = (part: Element | null | undefined): number =>
  Math.max(...[...(part?.querySelectorAll("*") ?? [])].map((inner) => inner.getBoundingClientRect().right));

test.for(languageRows)(
  "a long name and a long link wrap at 320 pixels, read and in the form: $language",
  async (row) => {
    await resizePage(320);
    const long = { ...atlas, name: "N".repeat(200), link: `https://example.test/${"a".repeat(979)}` };
    await renderProjects([long, bare]);
    await showLanguage(row);
    const list = document.querySelector("#projects ul");
    const edge = (list?.getBoundingClientRect().right ?? 0) - 16;
    expect(rightEdgeIn(list)).toBeLessThanOrEqual(edge);

    await page.getByRole("button", { name: `${row.edit} Tide table`, exact: true }).click();
    await expect.element(form).toBeVisible();

    expect(rightEdgeIn(form.element())).toBeLessThanOrEqual(edge);
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
  },
);

test("a form with a description is 560 pixels wide and its other fields 400", async () => {
  await resizePage(1000);
  await renderProjects([]);
  await addProject.click();
  const area = description.element().closest("[class*='area']:not([role])");

  const widths = [form.element(), area, name.element(), link.element()].map(
    (part) => part?.getBoundingClientRect().width,
  );

  expect(widths).toEqual([560, 560, 400, 400]);
});
