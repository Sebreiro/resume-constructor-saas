import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyLibraryMock, releaseHeldLibraryRequests, sentLibraryRequests } from "@/api";
import { waitForArrival } from "@/shared/testing";
import { changedSinceText, isInSight, makeTallPage, putAtLowerEdge } from "./item-form-cases";
import { button, formCases, heading, otherRole, renderBullets, testBullet, withBullets } from "./library-test-page";

const [first, second] = [testBullet(1, "Led a team"), testBullet(2, "Cut the cost")];

const address = "https://example.test/work";

const goneText =
  "This belongs to something that is no longer in your library, so your text cannot be saved. " +
  "Copy what you still need, then press Cancel.";

const addButton = button("Add a bullet Senior engineer");

const form = page.getByRole("form");

const area = form.getByRole("textbox", { name: "Text of the bullet", exact: true });

const linkField = form.getByRole("textbox", { name: "Link address", exact: true });

const save = button("Save");

const edit = async (number: number): Promise<void> => {
  await button(`Edit Bullet ${String(number)}`).click();
  await expect.element(area).toHaveFocus();
};

/**
 * Selects the last characters of the text with the keyboard.
 */
const selectLast = (length: number): Promise<void> =>
  userEvent.keyboard(`{End}{Shift>}${"{ArrowLeft}".repeat(length)}{/Shift}`);

const sentRuns = () => sentLibraryRequests().map(({ body }) => (body as { readonly runs: unknown }).runs);

formCases({
  name: "an edit of a bullet",
  operation: "editBullet",
  library: withBullets(first, second),
  open: () => button("Edit Bullet 1").click(),
  field: area,
  typed: "Typed words",
  kept: {
    operation: "editBullet",
    version: 2,
    title: "Edit bullet",
    edit: button("Edit Bullet 1"),
    gone: { library: withBullets(second), focus: heading("Senior engineer") },
  },
  changed: {
    library: withBullets({ ...testBullet(1, "Other words"), version: 3 }, second),
    savedText: "Other words",
    version: 3,
    edit: button("Edit Bullet 1"),
  },
  gone: { what: "item", library: withBullets(second), focus: heading("Senior engineer") },
});

formCases({
  name: "a new bullet",
  operation: "addBullet",
  library: withBullets(first),
  open: () => addButton.click(),
  field: area,
  typed: "Typed words",
  kept: {
    operation: "editBullet",
    version: 1,
    title: "Edit bullet",
    edit: button("Edit Bullet 2"),
    gone: { library: withBullets(first), focus: heading("Senior engineer") },
  },
  gone: {
    what: "parent",
    library: otherRole,
    focus: heading("Example Works"),
  },
});

test("adds a bullet and gives focus back to the add button", async () => {
  const { bulletsNow, announced } = await renderBullets(first);

  await addButton.click();
  await expect.element(page.getByRole("form", { name: "New bullet", exact: true })).toBeVisible();
  await expect.element(area).toHaveFocus();
  await userEvent.keyboard(" Cut  it by half");
  await selectLast(4);
  await button("Bold").click();
  await save.click();

  await expect.element(addButton).toHaveFocus();
  expect(announced()).toBe("Added.");
  expect(bulletsNow()).toEqual(["Led a team", "Cut it by half"]);
  expect(sentLibraryRequests()).toEqual([
    {
      operation: "addBullet",
      id: withBullets().jobs[0]?.roles[0]?.id,
      body: {
        runs: [
          { text: "Cut it by ", bold: false },
          { text: "half", bold: true },
        ],
      },
    },
  ]);
});

test("Enter saves, and Enter that ends a composed character does not", async () => {
  const { bulletsNow } = await renderBullets(first);
  await edit(1);
  await userEvent.keyboard("!");
  const enter = { key: "Enter", code: "Enter", isComposing: true, bubbles: true, cancelable: true };

  area.element().dispatchEvent(new KeyboardEvent("keydown", enter));
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
  await expect.element(area).toHaveFocus();
  await userEvent.keyboard("{Enter}");

  await expect.element(button("Edit Bullet 1")).toHaveFocus();
  expect(bulletsNow()).toEqual(["Led a team!"]);
  expect(sentRuns()).toEqual([[{ text: "Led a team!", bold: false }]]);
});

test("sets an open link address before it saves", async () => {
  await renderBullets(first);
  await edit(1);
  await selectLast(4);
  await button("Link").click();
  await linkField.fill("example.test/work");

  await save.click();

  await expect.element(page.getByRole("link", { name: "team" })).toHaveAttribute("href", address);
  await expect.element(button("Edit Bullet 1")).toHaveFocus();
  expect(sentRuns()).toEqual([
    [
      { text: "Led a ", bold: false },
      { text: "team", bold: false, link: address },
    ],
  ]);
});

test("a wrong address stops the save and shows its line", async () => {
  await renderBullets(first);
  await edit(1);
  await selectLast(4);
  await button("Link").click();
  await linkField.fill("javascript:alert(1)");

  await save.click();

  await expect.element(form.getByText(/^Enter a web address or an e-mail link/u)).toBeVisible();
  await expect.element(linkField).toHaveFocus();
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
});

test("a typed address that is not set yet holds the form, and an empty one does not", async () => {
  await renderBullets(first, second);
  await edit(1);
  await selectLast(4);
  await button("Link").click();
  await linkField.fill("example.test");

  await button("Edit Bullet 2").click();

  await expect
    .element(form.getByRole("alert"))
    .toHaveTextContent("This text is not saved yet. Save it or press Cancel first.");
  await linkField.fill("");
  await button("Edit Bullet 2").click();
  await expect.element(area).toHaveTextContent("Cut the cost");
});

test("sends nothing for a text that looks the same", async () => {
  await renderBullets(first);
  await edit(1);
  await userEvent.keyboard("  ");

  await save.click();

  await expect.element(button("Edit Bullet 1")).toHaveFocus();
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
});

test("puts the cursor at the end of the text", async () => {
  await renderBullets(first);

  await edit(1);
  await userEvent.keyboard(" of four");

  await expect.element(area).toHaveTextContent("Led a team of four");
});

/**
 * Tells whether the whole height of the cursor is in the window.
 */
const isCursorInSight = (): boolean => {
  const { top, bottom } = document.getSelection()?.getRangeAt(0).getClientRects()[0] ?? new DOMRect(0, -1);
  return top >= 0 && bottom <= window.innerHeight;
};

/**
 * The width of the page in a window of 375 pixels. In the app it has 24 pixels on each side.
 */
const columnPx = 375 - 2 * 24;

test.for([
  { length: 900, press: "click" },
  { length: 900, press: "Enter" },
  { length: 2000, press: "click" },
  { length: 2000, press: "Enter" },
] as const)("a bullet of $length characters opens with its cursor in the window: $press", async ({ length, press }) => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(columnPx, 667);
  const text = "Built and tested a list of things with many people. ".repeat(40).slice(0, length - 1);
  await renderBullets(first, testBullet(2, `${text}.`), testBullet(3, "Cut the cost"));
  const editLong = button("Edit Bullet 2");

  if (press === "click") {
    await editLong.click();
  } else {
    (editLong.element() as HTMLElement).focus();
    await userEvent.keyboard("{Enter}");
  }

  await expect.element(area).toHaveFocus();
  await waitForArrival();
  expect(isCursorInSight()).toBe(true);
  await userEvent.keyboard("!");
  expect(area.element().textContent).toBe(`${text}.!`);
});

/**
 * Waits for the area to get focus, and reads the cursor at the end of that same step, before a timer of the editor or a
 * new picture of the page can come.
 *
 * @returns How many characters stand before the cursor, and whether the cursor is in the window.
 */
const cursorAtFocus = () =>
  new Promise<readonly [number | undefined, boolean]>((resolve) => {
    const read = ({ target }: FocusEvent): void => {
      if (target === area.query()) {
        document.removeEventListener("focusin", read);
        queueMicrotask(() => {
          resolve([document.getSelection()?.anchorOffset, isCursorInSight()]);
        });
      }
    };
    document.addEventListener("focusin", read);
  });

test("a long bullet has its cursor at the end and in the window from the first moment", async () => {
  await makeTallPage(300);
  await renderBullets(testBullet(1, "a ".repeat(999).concat("b.")), second);
  const cursor = cursorAtFocus();

  await button("Edit Bullet 1").click();

  expect(await cursor).toEqual([2000, true]);
});

test("the form of a new bullet opens with its buttons in the window from an add button at the lower edge", async () => {
  await makeTallPage(667);
  await renderBullets(first);
  await expect.element(addButton).toBeVisible();
  putAtLowerEdge(addButton);

  await addButton.click();

  await expect.element(area).toHaveFocus();
  await waitForArrival();
  expect([area, save].map(isInSight)).toEqual([true, true]);
});

const mixedRuns = Array.from({ length: 81 }, (_, index) => ({ text: "a", bold: index % 2 === 0 }));

test.for([
  { fault: "empty", stored: first, typed: "", text: "Enter the text of the bullet." },
  {
    fault: "too long",
    stored: testBullet(1, "a".repeat(2000)),
    typed: undefined,
    text: "This can have 2,000 characters at most.",
  },
  {
    fault: "too mixed",
    stored: { ...first, runs: mixedRuns },
    typed: undefined,
    text: "This text has too many bold parts and links. Use fewer of them.",
  },
])("shows the empty, the too long and the too mixed bullet on the field: $fault", async ({ stored, typed, text }) => {
  await renderBullets(stored);
  await edit(1);
  if (typed === undefined) {
    await userEvent.keyboard("b");
  } else {
    await area.fill(typed);
  }

  await save.click();

  await expect.element(form.getByText(text, { exact: true })).toBeVisible();
  await expect.element(area).toHaveFocus();
  await expect.element(area).toHaveAttribute("aria-invalid", "true");
  await expect.element(area).toHaveAccessibleDescription(new RegExp(`^${text.replaceAll(".", "\\.")}`, "u"));
  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
  await userEvent.keyboard("c");
  await expect.element(form.getByText(text, { exact: true })).not.toBeInTheDocument();
});

test.for([
  { field: "runs", code: "Invalid", limit: undefined, text: /^This text holds a character/u },
  { field: "runs", code: "TooLong", limit: 4000, text: /^This text has too many bold parts/u },
  { field: "runs.link", code: "TooLong", limit: 1000, text: /^This can have 1,000 characters/u },
  { field: "runs.link", code: "Invalid", limit: undefined, text: /^Enter a web address or an e-mail link/u },
] as const)("shows a server error of $field with $code $limit on the field", async ({ field, code, limit, text }) => {
  await renderBullets(first);
  await applyLibraryMock({ calls: { editBullet: [{ field, code, ...(limit === undefined ? {} : { limit }) }] } });
  await edit(1);
  await userEvent.keyboard("!");

  await save.click();

  await expect.element(form.getByText(text)).toBeVisible();
  await expect.element(area).toHaveFocus();
  await expect.element(area).toHaveTextContent("Led a team!");
});

test("keeps the text when the role is gone", async () => {
  const { queryClient } = await renderBullets(first);
  await addButton.click();
  await userEvent.keyboard("Cut it by half");
  await applyLibraryMock({ library: otherRole });

  await queryClient.refetchQueries();

  await expect.element(form.getByRole("alert")).toHaveTextContent(goneText);
  await expect.element(save).toHaveAttribute("aria-disabled", "true");
  await expect.element(area).toHaveTextContent("Cut it by half");
  await button("Cancel").click();
  await expect.element(heading("Example Works")).toHaveFocus();
  expect(sentLibraryRequests()).toEqual([]);
});

test("shows the two texts of a conflict with their bold words and links", async () => {
  const runs = [
    { text: "Cut ", bold: false },
    { text: "half", bold: true },
    { text: " of ", bold: false },
    { text: "the work", bold: false, link: address },
    { text: " and ", bold: false },
    { text: "the trap", bold: false, link: "javascript:alert(1)" },
  ];
  await renderBullets({ ...first, runs });
  await edit(1);
  await userEvent.keyboard("!");
  const changed = { ...first, version: 2, runs: [{ text: "Now ", bold: false }, ...runs] };
  await applyLibraryMock({ library: withBullets(changed), calls: { editBullet: "ItemChanged" } });

  await save.click();

  const saved = form.getByRole("group", { name: "Saved now", exact: true });
  await expect.element(saved).toBeVisible();
  expect(saved.element().querySelector("p[dir]")?.textContent).toBe("Now Cut half of the work and the trap");
  const marksIn = (element: Element) =>
    [...element.querySelectorAll("strong, a")].map(({ tagName, textContent }) => [tagName, textContent]);
  const marks = [
    ["STRONG", "half"],
    ["A", "the work"],
  ];
  expect([marksIn(saved.element()), marksIn(area.element())]).toEqual([marks, marks]);
  await expect.element(area).toHaveTextContent("Cut half of the work and the trap!");
});

test("opens a stored address with a wrong scheme as plain text, and does not send it again", async () => {
  await renderBullets({ ...first, runs: [{ text: "the trap", bold: false, link: "javascript:alert(1)" }] });
  await edit(1);
  expect(area.element().querySelector("a")).toBeNull();
  await userEvent.keyboard("!");

  await save.click();

  await expect.element(button("Edit Bullet 1")).toHaveFocus();
  expect(sentRuns()).toEqual([[{ text: "the trap!", bold: false }]]);
});

test("the next edit starts with the text the server answered", async () => {
  await renderBullets(first);
  await edit(1);
  await userEvent.keyboard("   of   four ");
  await save.click();
  await expect.element(button("Edit Bullet 1")).toHaveFocus();

  await edit(1);

  expect(area.element().textContent).toBe("Led a team of four");
});

/**
 * Selects the last word of an open bullet and types an address for it, which is not set yet.
 */
const typeLink = async (length: number): Promise<void> => {
  await area.click();
  await selectLast(length);
  await button("Link").click();
  await linkField.fill(address);
};

test("an address that is typed while the save of a new bullet runs is kept with its open link part", async () => {
  await renderBullets(first);
  await applyLibraryMock({ calls: { addBullet: "loading" } });
  await addButton.click();
  await userEvent.keyboard("Cut the cost");
  await save.click();
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  await typeLink(4);
  const field = linkField.element();

  releaseHeldLibraryRequests();

  await expect.element(form.getByRole("status")).toHaveTextContent(changedSinceText);
  expect(linkField.element()).toBe(field);
  await expect.element(linkField).toHaveFocus();
  await expect.element(linkField).toHaveValue(address);
  await save.click();
  await expect.element(button("Edit Bullet 2")).toHaveFocus();
  expect(sentLibraryRequests()[1]).toMatchObject({ operation: "editBullet", body: { version: 1 } });
  expect(sentRuns()[1]).toEqual([
    { text: "Cut the ", bold: false },
    { text: "cost", bold: false, link: address },
  ]);
});

test("an address that is typed while a save is refused keeps the form when the stored text is the same", async () => {
  await renderBullets(first);
  await edit(1);
  await userEvent.keyboard("!");
  const sameText = withBullets({ ...testBullet(1, "Led a team!"), version: 2 });
  await applyLibraryMock({ library: sameText, calls: { editBullet: { late: "ItemChanged" } } });
  await save.click();
  await expect.poll(sentLibraryRequests).toHaveLength(1);
  await typeLink(5);

  releaseHeldLibraryRequests();

  await expect.element(form.getByRole("group", { name: "Saved now", exact: true })).toBeVisible();
  await expect.element(linkField).toHaveValue(address);
});
