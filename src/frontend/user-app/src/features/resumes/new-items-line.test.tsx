import { expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import { choicesOf } from "@/shared/resume";
import type { LibraryInput, ResumePress } from "@/shared/resume";
import { libraryItems, libraryOf, pressByKey, renderScreen, resumeOf } from "@/shared/testing";
import { ChoicesPart } from "./choices-part";
import { NewItemsLine } from "./new-items-line";

const none = "No new items are left.";

const first = page.getByRole("button", { name: "Go to the first new item", exact: true });

const leaveOutAll = page.getByRole("button", { name: "Leave out all new items", exact: true });

const lineOf = (count: number) => <NewItemsLine count={count} onFirst={vi.fn()} onLeaveOutAll={vi.fn()} />;

/**
 * Draws the line for a number of new items, and gives a function that draws it again for another number.
 */
const renderLine = async (count: number) => {
  const { container, rerender } = await render(lineOf(count), { wrapper: I18nProvider });
  return {
    show: (next: number) => rerender(lineOf(next)),
    height: () => container.getBoundingClientRect().height,
    text: () => container.textContent,
  };
};

test.for([
  {
    language: "en",
    one: "1 item is new since this resume was made. It is shown only when you tick it.",
    many: "3 items are new since this resume was made. They are shown only when you tick them.",
  },
  {
    language: "es",
    one: "1 elemento es nuevo desde que creaste este currículum. Solo se muestra si lo marcas.",
    many: "3 elementos son nuevos desde que creaste este currículum. Solo se muestran si los marcas.",
  },
] as const)("one and many new items have their own words, in $language", async ({ language, one, many }) => {
  await setLanguage(language);

  const { show } = await renderLine(3);

  await expect.element(page.getByText(many, { exact: true })).toBeVisible();
  await show(1);
  await expect.element(page.getByText(one, { exact: true })).toBeVisible();
});

test.for([320, 1000])("at zero the line says so at the height it had, %i px wide", async (width) => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(1200, 800);
  const { show, height } = await renderLine(2);
  await page.viewport(width, 800);
  await show(1);
  const before = height();
  expect(before).toBeGreaterThan(60);

  await show(0);

  await expect.element(page.getByText(none, { exact: true })).toBeVisible();
  expect(page.getByRole("button").elements()).toHaveLength(0);
  expect(height()).toBe(before);
});

test("without a new item there is no line, and it stays once it has come", async () => {
  const { show, text } = await renderLine(0);
  expect(text()).toBe("");

  await show(1);

  await expect.element(first).toBeVisible();
  await expect.element(leaveOutAll).toBeVisible();
  await show(0);
  expect(text()).toBe(none);
  await show(4);
  await expect.element(leaveOutAll).toBeVisible();
  expect(text()).toMatch(/^4 items are new/u);
});

test("a page that is opened again with no new item has no line", async () => {
  const { show, text } = await renderLine(1);
  await show(0);
  expect(text()).toBe(none);

  const opened = await renderLine(0);

  expect(opened.text()).toBe("");
});

const [old, late] = [libraryItems(), libraryItems("2027-02-01T00:00:00+00:00")];

const withNewItems = libraryOf({
  contacts: [old.contact("c")],
  jobs: [old.job("j", late.role("new r", late.bullet("new b")))],
  summaries: [old.summary("s"), late.summary("new s")],
});

const withoutNewItems = libraryOf({ summaries: [old.summary("s")] });

const box = (name: string) => page.getByRole("checkbox", { name, exact: true });

/**
 * Opens the choices of a library for a resume that says nothing yet, with a button in the place of the section links:
 * Safari leaves out links at the Tab key.
 */
const openChoices = async (library: LibraryInput) => {
  const onPress = vi.fn<(press: ResumePress) => void>();
  const choices = choicesOf(library, resumeOf());
  await renderScreen(
    <ChoicesPart choices={choices} person={{}} sectionLinks={<button type="button">Links</button>} onPress={onPress} />,
    { path: "/resumes/one" },
  );
  await expect.element(page.getByRole("heading", { name: "Choose items", exact: true })).toBeVisible();
  return { onPress, newItemIds: choices.newItemIds };
};

test("the first new item in the order of the page gets focus", async () => {
  const { onPress, newItemIds } = await openChoices(withNewItems);
  expect(newItemIds).toEqual(["new s", "new r", "new b"]);

  await pressByKey(first);

  await expect.element(box("The new s")).toHaveFocus();
  expect(onPress).not.toHaveBeenCalled();
});

test("all new items are left out by one press, and focus goes to the heading", async () => {
  const { onPress } = await openChoices(withNewItems);

  await pressByKey(leaveOutAll);

  await expect.element(page.getByRole("heading", { name: "Choose items", exact: true })).toHaveFocus();
  expect(onPress.mock.calls).toEqual([[{ kind: "leaveOutNew" }]]);
});

test("the section links stand after the line and before the first section, also for the Tab key", async () => {
  await openChoices(withNewItems);
  leaveOutAll.element().focus();

  await userEvent.tab();

  await expect.element(page.getByRole("button", { name: "Links", exact: true })).toHaveFocus();
  await userEvent.tab();
  await expect.element(box("E-mail c@example.test")).toHaveFocus();
});

test("without a line the section links stand directly before the first section", async () => {
  await openChoices(withoutNewItems);

  const links = page.getByRole("button", { name: "Links", exact: true }).element();

  expect(links.previousElementSibling?.textContent).toBe("Choose items");
  expect(links.nextElementSibling?.id).toBe("contacts");
});
