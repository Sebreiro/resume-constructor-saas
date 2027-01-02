import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyLibraryMock, releaseHeldLibraryRequests, sentLibraryRequests } from "@/api";
import type { SummaryResponseDto } from "@/api";
import { isolatedName } from "@/shared/i18n";
import { waitForArrival } from "@/shared/testing";
import { changedSinceText, makeTallPage } from "./item-form-cases";
import {
  renderLibraryScreen,
  kindCases,
  button,
  formField,
  heading,
  libraryWith,
  testItem,
  resizePage,
  gapBetween,
  phoneWidth,
  rightmostIn,
  tooLongText,
  wrongCharacterText,
} from "./library-test-page";
import { wholeQuestion } from "./section-cases";

const plain = (text: string) => [{ text, bold: false }];

const backend: SummaryResponseDto = testItem(41, { label: "Backend roles", runs: plain("Builds quiet systems.") });

const unnamed: SummaryResponseDto = testItem(42, { label: null, runs: plain("Leads small teams.") });

const other: SummaryResponseDto = testItem(43, { runs: plain("Teaches testing.") });

const withSummaries = (...summaries: SummaryResponseDto[]) => libraryWith({ summaries });

const [addButton, save, editBackend] = [button("Add a summary"), button("Save"), button("Edit Backend roles")];

const textField = page.getByRole("textbox", { name: "Text of the summary", exact: true });

const labelField = formField("Label (optional)");

const linkField = page.getByRole("textbox", { name: "Link address", exact: true });

const summariesHeading = heading("Summaries");

const sentBodies = () => sentLibraryRequests().map(({ body }) => body);

const address = "https://example.test/work";

const withoutItems = { library: withSummaries(), focus: summariesHeading };

kindCases<SummaryResponseDto>({
  edit: {
    name: "an edit of a summary",
    operation: "editSummary",
    library: withSummaries(backend),
    open: () => editBackend.click(),
    field: textField,
    typed: "Typed words",
    kept: { operation: "editSummary", version: 2, title: "Edit summary", edit: editBackend, gone: withoutItems },
    changed: {
      library: withSummaries({ ...backend, version: 5, runs: plain("Changed words") }),
      savedText: "Changed words",
      version: 5,
      edit: editBackend,
    },
    gone: { what: "item", ...withoutItems },
  },
  add: {
    name: "a new summary",
    operation: "addSummary",
    library: withSummaries(unnamed),
    open: () => addButton.click(),
    field: textField,
    typed: "Typed words",
    kept: {
      operation: "editSummary",
      version: 1,
      title: "Edit summary",
      edit: button("Edit Summary 2"),
      gone: { library: withSummaries(unnamed), focus: summariesHeading },
    },
  },
  list: {
    name: "the summaries",
    items: [
      { item: backend, name: "Backend roles" },
      { item: { ...unnamed, label: "Team lead" }, name: "Team lead" },
      { item: { ...other, label: "<b>Talks</b>" }, name: "<b>Talks</b>" },
    ],
    libraryWith: (items) => withSummaries(...items),
    order: "orderSummaries",
    remove: "deleteSummary",
    addName: "Add a summary",
    movedText: (position, total) => `${isolatedName("Backend roles")}: now ${String(position)} of ${String(total)}.`,
    questionOf: (name) => `Delete “${isolatedName(name)}”? You cannot undo this.`,
    confirmText: "Delete the summary",
    heading: summariesHeading,
  },
});

/**
 * Renders the library page with these summaries and nothing else.
 *
 * @returns What `renderLibraryScreen` gives, and the reader of the lines of the summaries.
 */
const renderSummaries = async (...summaries: SummaryResponseDto[]) => {
  const rendered = await renderLibraryScreen({ library: withSummaries(...summaries) });
  return { ...rendered, linesNow: () => rendered.textsIn("summaries", "li p[dir]") };
};

/**
 * Opens the summary "Backend roles" and gives it the label "Lead".
 */
const typeLead = async (): Promise<void> => {
  await editBackend.click();
  await labelField.fill("Lead");
};

test("several summaries are created, each at the end and with its own label", async () => {
  const { linesNow, announced } = await renderSummaries();

  await addButton.click();
  await expect.element(page.getByRole("form", { name: "New summary", exact: true })).toBeVisible();
  await expect.element(textField).toHaveFocus();
  await userEvent.keyboard("Builds  quiet systems.");
  await labelField.fill("  Backend   roles ");
  await userEvent.keyboard("{Enter}");
  await expect.element(addButton).toHaveFocus();
  expect(announced()).toBe("Added.");
  await addButton.click();
  await userEvent.keyboard("Leads small teams.{Enter}");
  await expect.element(addButton).toHaveFocus();

  expect(linesNow()).toEqual(["Backend roles", "Builds quiet systems.", "Leads small teams."]);
  const { libraryId } = withSummaries();
  expect(sentBodies()).toEqual([
    { libraryId, runs: plain("Builds quiet systems."), label: "Backend roles" },
    { libraryId, runs: plain("Leads small teams.") },
  ]);
});

test("a summary is edited in its place, and a label of blanks takes the label away", async () => {
  const { linesNow, announced } = await renderSummaries(backend, unnamed);

  await editBackend.click();
  await expect.element(textField).toHaveFocus();
  await expect
    .element(labelField)
    .toHaveAccessibleDescription("Only for you, to tell your summaries apart. No resume prints it.");
  await expect.element(labelField).not.toBeRequired();
  await userEvent.keyboard(" And keeps them so.");
  await labelField.fill("   ");
  await save.click();

  await expect.element(button("Edit Summary 1")).toHaveFocus();
  expect(announced()).toBe("Saved.");
  expect(linesNow()).toEqual(["Builds quiet systems. And keeps them so.", "Leads small teams."]);
  expect(sentBodies()).toEqual([{ version: 1, runs: plain("Builds quiet systems. And keeps them so.") }]);
});

test("a summary is deleted, and the other one stays", async () => {
  const { linesNow, announced } = await renderSummaries(backend, unnamed);

  await button("Delete Backend roles").click();
  await button("Delete the summary").click();

  await expect.element(summariesHeading).toHaveFocus();
  await expect.poll(announced).toBe("Deleted.");
  expect(linesNow()).toEqual(["Leads small teams."]);
});

test("summaries without a label are named by their place, which a move changes", async () => {
  const { linesNow, announced } = await renderSummaries(unnamed, other);
  await expect.element(button("Edit Summary 1")).toBeVisible();
  await expect.element(button("Delete Summary 2")).toBeVisible();
  await expect.element(page.getByText("Summary 1", { exact: true })).not.toBeVisible();

  await button("Move up Summary 2").click();

  await expect.poll(announced).toBe("Summary: now 1 of 2.");
  expect(linesNow()).toEqual(["Teaches testing.", "Leads small teams."]);
  await button("Delete Summary 1").click();
  await expect
    .element(
      page.getByRole("group", { name: wholeQuestion("Delete this summary? You cannot undo this."), exact: true }),
    )
    .toHaveFocus();
});

test("a summary shows its label over its whole text, with bold words and the links that are safe", async () => {
  const end = `${"a ".repeat(960)}b`;
  const runs = [
    { text: "Runs ", bold: false },
    { text: "calm", bold: true },
    { text: " teams, ", bold: false },
    { text: "as here", bold: false, link: address },
    { text: " and ", bold: false },
    { text: "not here", bold: false, link: "javascript:alert(1)" },
    { text: end.padStart(2000 - 37, "a "), bold: false },
  ];
  const whole = runs.map(({ text }) => text).join("");
  expect(whole).toHaveLength(2000);
  const { container, linesNow } = await renderSummaries({ ...backend, label: "<b>Lead</b>", runs });

  const label = page.getByText("<b>Lead</b>", { exact: true }).first();
  await expect.element(label).toBeVisible();

  expect(linesNow()).toEqual(["<b>Lead</b>", whole]);
  const marks = [...container.querySelectorAll("#summaries li :is(strong, b, a)")];
  expect(marks.map(({ tagName, textContent }) => [tagName, textContent])).toEqual([
    ["STRONG", "calm"],
    ["A", "as here"],
  ]);
  await expect.element(label).toHaveStyle({ fontSize: "13px" });
  expect(gapBetween(label, page.getByText(/^Runs /u))).toBe(4);
});

test.for(["click", "Enter"])(
  "the form of a summary of 2,000 characters opens with its cursor in the window: %s",
  async (press) => {
    onTestFinished(() => page.viewport(414, 896));
    await page.viewport(375 - 2 * 24, 667);
    const text = "Plans the work of a team and does a part of it. ".repeat(42).slice(0, 1999).concat(".");
    await renderSummaries(unnamed, { ...backend, runs: plain(text) });

    if (press === "click") {
      await editBackend.click();
    } else {
      (editBackend.element() as HTMLElement).focus();
      await userEvent.keyboard("{Enter}");
    }

    await expect.element(textField).toHaveFocus();
    await waitForArrival();
    const cursor = document.getSelection()?.getRangeAt(0).getClientRects()[0];
    expect(cursor?.top).toBeGreaterThanOrEqual(0);
    expect(cursor?.bottom).toBeLessThanOrEqual(window.innerHeight);
    await userEvent.keyboard("!");
    expect(textField.element().textContent).toBe(`${text}!`);
  },
);

test("the cursor of a long summary is at its end and in a low window in the step that gives it focus", async () => {
  await makeTallPage(300);
  await renderSummaries({ ...backend, runs: plain("ab ".repeat(666).concat("c.")) }, unnamed);
  const seen: unknown[] = [];
  const look = (): void => {
    const selection = document.getSelection();
    const { top = -1, bottom = -1 } = selection?.getRangeAt(0).getClientRects()[0] ?? {};
    seen.push([selection?.anchorOffset, top >= 0 && bottom <= window.innerHeight]);
  };
  const onFocus = ({ target }: FocusEvent): void => {
    if (target === textField.query()) {
      queueMicrotask(look);
    }
  };
  document.addEventListener("focusin", onFocus);
  onTestFinished(() => {
    document.removeEventListener("focusin", onFocus);
  });

  await editBackend.click();

  await expect.element(textField).toHaveFocus();
  expect(seen).toEqual([[2000, true]]);
});

const tooLongSummary = "This can have 2,000 characters at most.";

const tooMixed = "This text has too many bold parts and links. Use fewer of them.";

const describedBy = (text: string) => new RegExp(`^${text.replaceAll(".", "\\.")}`, "u");

test.for([
  { fault: "no text", runs: [], text: "Enter the text of the summary." },
  { fault: "2,001 characters", runs: plain("a".repeat(2000)), text: tooLongSummary },
  {
    fault: "more than 80 parts",
    runs: Array.from({ length: 81 }, (_, index) => ({ text: "a", bold: index % 2 === 0 })),
    text: tooMixed,
  },
  { fault: "a wrong character", runs: plain("Calm\u0007"), text: wrongCharacterText },
])("refuses a text with $fault and sends nothing", async ({ runs, text }) => {
  await renderSummaries({ ...backend, runs });
  await editBackend.click();
  await expect.element(textField).toHaveFocus();
  await userEvent.keyboard(runs.length === 0 ? " " : "b");
  await labelField.fill("Lead");

  await save.click();

  await expect.element(textField).toHaveAccessibleDescription(describedBy(text));
  await expect.element(textField).toHaveFocus();
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

test.for([
  { fault: "201 characters", typed: "L".repeat(201), text: tooLongText },
  { fault: "a control character", typed: "Le\u0007ad", text: wrongCharacterText },
])("refuses a label with $fault and sends nothing", async ({ typed, text }) => {
  await renderSummaries(backend);
  await editBackend.click();
  await labelField.fill(typed);

  await save.click();

  await expect.element(labelField).toHaveAccessibleDescription(describedBy(text));
  await expect.element(labelField).toHaveFocus();
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

const wrongLink = "Enter a web address or an e-mail link, such as https://example.com or mailto:name@example.com.";

test.for([
  { field: "runs", code: "Required", limit: {}, text: "Enter the text of the summary." },
  { field: "runs", code: "TooLong", limit: { limit: 2000 }, text: tooLongSummary },
  { field: "runs", code: "TooLong", limit: { limit: 4000 }, text: tooMixed },
  { field: "runs", code: "Invalid", limit: {}, text: wrongCharacterText },
  { field: "runs.link", code: "Required", limit: {}, text: "Enter a link address." },
  { field: "runs.link", code: "TooLong", limit: { limit: 1000 }, text: "This can have 1,000 characters at most." },
  { field: "runs.link", code: "Invalid", limit: {}, text: wrongLink },
  { field: "label", code: "TooLong", limit: {}, text: tooLongText },
  { field: "label", code: "Invalid", limit: {}, text: wrongCharacterText },
] as const)("shows the answer $code of the server for $field on its field: $text", async (row) => {
  const { field, code, limit, text } = row;
  await renderSummaries(backend);
  await applyLibraryMock({ calls: { editSummary: [{ field, code, ...limit }] } });
  await typeLead();

  await save.click();

  const refused = field === "label" ? labelField : textField;
  await expect.element(refused).toHaveAccessibleDescription(describedBy(text));
  await expect.element(refused).toHaveAttribute("aria-invalid", "true");
  await expect.element(refused).toHaveFocus();
  await expect.element(labelField).toHaveValue("Lead");
});

/**
 * Selects the last word of the open summary "Builds quiet systems." and types an address for it.
 */
const typeLink = async (): Promise<void> => {
  await textField.click();
  await userEvent.keyboard(`{End}{Shift>}${"{ArrowLeft}".repeat(8)}{/Shift}`);
  await button("Link").click();
  await linkField.fill("example.test/work");
};

const linkedRuns = [...plain("Builds quiet "), { text: "systems.", bold: false, link: address }];

test("Save sets a link address that is still open", async () => {
  await renderSummaries(backend);
  await editBackend.click();
  await typeLink();

  await save.click();

  await expect.element(editBackend).toHaveFocus();
  expect(sentBodies()).toEqual([{ version: 1, label: "Backend roles", runs: linkedRuns }]);
});

test("a link address that is typed while the save runs keeps the form open, and the next save sends it", async () => {
  await renderSummaries(backend);
  await applyLibraryMock({ calls: { editSummary: "loading" } });
  await typeLead();
  await save.click();
  await expect.poll(sentBodies).toHaveLength(1);
  await typeLink();

  releaseHeldLibraryRequests();

  await expect.element(page.getByRole("form").getByRole("status")).toHaveTextContent(changedSinceText);
  await expect.element(linkField).toHaveValue("example.test/work");
  await applyLibraryMock({ calls: { editSummary: "ok" } });
  await save.click();
  await expect.element(button("Edit Lead")).toHaveFocus();
  expect(sentBodies()[1]).toEqual({ version: 2, label: "Lead", runs: linkedRuns });
});

test("a summary that is only opened sends nothing, and its text is wider than its label", async () => {
  await resizePage(1000);
  await renderSummaries(backend);
  await editBackend.click();
  const [text, label] = [textField, labelField].map((field) => field.element().getBoundingClientRect());
  expect(label?.width).toBe(400);
  expect(text?.width).toBeGreaterThan(500);
  expect(text?.bottom).toBeLessThan(label?.top ?? 0);

  await save.click();

  await expect.element(editBackend).toHaveFocus();
  await waitForArrival();
  expect(sentBodies()).toEqual([]);
});

test("a label of 200 characters stays in its card on a phone", async () => {
  await resizePage(phoneWidth);
  const label = "L".repeat(200);
  const { container } = await renderLibraryScreen({ library: withSummaries({ ...backend, label }) });

  await expect.element(page.getByText(label, { exact: true }).first()).toBeVisible();

  const card = container.querySelector("#summaries ul");
  expect(rightmostIn(card)).toBeLessThanOrEqual((card?.getBoundingClientRect().right ?? 0) - 16);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(phoneWidth);
});
