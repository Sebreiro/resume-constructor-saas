import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyLibraryMock, sentLibraryRequests } from "@/api";
import type { BulletResponseDto } from "@/api";
import { waitForArrival } from "@/shared/testing";
import { itemFormCases } from "./item-form-cases";
import { LibraryScreen } from "./library-screen";
import { button, heading, renderLibraryScreen, testBullet, testJob, testRole, withJobs } from "./library-test-page";

const [first, second] = [testBullet(1, "Led a team"), testBullet(2, "Cut the cost")];

const address = "https://example.test/work";

const role = testRole(1, "Senior engineer");

const withBullets = (...bullets: readonly BulletResponseDto[]) =>
  withJobs(testJob(1, "Example Works", { ...role, bullets: [...bullets] }));

const addButton = button("Add a bullet Senior engineer");

const form = page.getByRole("form");

const area = form.getByRole("textbox", { name: "Text of the bullet", exact: true });

const linkField = form.getByRole("textbox", { name: "Link address", exact: true });

const save = button("Save");

const renderBullets = async (...bullets: readonly BulletResponseDto[]) => {
  const rendered = await renderLibraryScreen({ library: withBullets(...bullets) });
  return { ...rendered, bulletsNow: () => rendered.textsOf("[role='group'] li p[dir]") };
};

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

itemFormCases({
  name: "an edit of a bullet",
  page: <LibraryScreen />,
  operation: "editBullet",
  library: withBullets(first, second),
  open: () => button("Edit Bullet 1").click(),
  field: area,
  typed: "Typed words",
  changed: {
    library: withBullets({ ...testBullet(1, "Other words"), version: 3 }, second),
    savedText: "Other words",
    version: 3,
    edit: button("Edit Bullet 1"),
  },
  gone: { what: "item", library: withBullets(second), focus: heading("Senior engineer") },
});

itemFormCases({
  name: "a new bullet",
  page: <LibraryScreen />,
  operation: "addBullet",
  library: withBullets(first),
  open: () => addButton.click(),
  field: area,
  typed: "Typed words",
  gone: {
    what: "parent",
    library: withJobs(testJob(1, "Example Works", testRole(2, "Engineer"))),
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
      id: role.id,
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
    text: "This bullet has too many bold parts and links. Use fewer of them.",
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
  { field: "runs", code: "TooLong", limit: 4000, text: /^This bullet has too many bold parts/u },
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
  await applyLibraryMock({ library: withJobs(testJob(1, "Example Works", testRole(2, "Engineer"))) });

  await queryClient.refetchQueries();

  await expect
    .element(form.getByRole("alert"))
    .toHaveTextContent(
      "The job or the role this belongs to is no longer in your library, so your text cannot be saved. " +
        "Copy what you still need, then press Cancel.",
    );
  await expect.element(area).toHaveTextContent("Cut it by half");
  await expect.element(save).toHaveAttribute("aria-disabled", "true");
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
  await expect.element(saved).toHaveTextContent("Now Cut half of the work and the trap");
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

test("the form is up to 560 pixels wide", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1200, 900);
  await renderBullets(first);

  await edit(1);

  expect(form.element().getBoundingClientRect().width).toBe(560);
});
