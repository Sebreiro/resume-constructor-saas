import { expect, onTestFinished, test, vi } from "vitest";
import type { Locator } from "vitest/browser";
import { FormattedText } from "@/shared/formatted-text";
import { largeLibrary, largeResume, pressByKey } from "@/shared/testing";
import { CheckboxField } from "@/shared/ui";
import { box, button, choices, content, openLoaded, savedLine, shownText } from "./composer-test-page";

vi.mock("@/shared/ui", { spy: true });
vi.mock("@/shared/formatted-text", { spy: true });

/**
 * The longest time between a press and the changed content, in milliseconds. It is a guard against a page whose work
 * grows faster than the library, and no promise. A machine of CI can be four times slower than the one of a developer,
 * so a press that takes more than a quarter of it there is looked into.
 */
const longestWait = 2000;

/**
 * Opens the page of the resume with 2,000 choices of which 1,000 are ticked, and forgets what its first drawing drew.
 */
const openLarge = async (): Promise<void> => {
  await openLoaded({ library: largeLibrary, resumes: [largeResume] }, { resumeId: largeResume.id });
  expect(document.querySelectorAll("#choices input")).toHaveLength(2000);
  expect(document.querySelectorAll("#choices input:checked")).toHaveLength(1000);
  vi.mocked(CheckboxField).mockClear();
  vi.mocked(FormattedText).mockClear();
};

/**
 * Names the rows that were drawn again, by the id of the item of each.
 */
const drawnRows = (): readonly string[] =>
  [...new Set(vi.mocked(CheckboxField).mock.calls.map(([{ id }]) => String(id)))].toSorted();

const rowsOf = (...rows: readonly Locator[]): readonly string[] => rows.map((row) => row.element().id).toSorted();

test("a tick draws its own row and the one whose moves it changes, and no text of the content again", async () => {
  await openLarge();
  const ownRow = box("Skill 100 of group 10");

  await ownRow.click();

  await expect.poll(shownText).toContain("Skill 100 of group 10");
  await expect.element(savedLine).toBeVisible();
  expect(drawnRows()).toEqual(rowsOf(ownRow, box("Skill 50 of group 10")));
  expect(vi.mocked(FormattedText)).not.toHaveBeenCalled();
});

test("a move of a section draws no row and no text of the content again", async () => {
  await openLarge();
  expect(shownText().indexOf("Role 1")).toBeLessThan(shownText().indexOf("Group 1"));

  await pressByKey(button("Move up Skills"));

  await expect.poll(() => shownText().indexOf("Group 1") < shownText().indexOf("Role 1")).toBe(true);
  await expect.element(savedLine).toBeVisible();
  expect(drawnRows()).toEqual([]);
  expect(vi.mocked(FormattedText)).not.toHaveBeenCalled();
});

/**
 * Presses a control and measures until the content is another one and the browser has drawn it. The browser writes both
 * times down itself, so the time in which the test looks for the control and for the change does not count.
 *
 * @param press - Presses it.
 * @returns The time in milliseconds.
 */
const timeToChange = async (press: () => Promise<void>): Promise<number> => {
  const times = { pressed: 0, drawn: 0 };
  const onPress = (): void => {
    times.pressed = performance.now();
  };
  const watcher = new MutationObserver(() => {
    watcher.disconnect();
    requestAnimationFrame(() => {
      setTimeout(() => {
        times.drawn = performance.now();
      });
    });
  });
  onTestFinished(() => {
    window.removeEventListener("click", onPress, { capture: true });
    watcher.disconnect();
  });
  window.addEventListener("click", onPress, { capture: true, once: true });
  watcher.observe(content.element(), { subtree: true, childList: true, characterData: true });

  await press();

  await expect.poll(() => times.drawn).toBeGreaterThan(0);
  return times.drawn - times.pressed;
};

test.for<[what: string, press: () => Promise<void>, isDone: () => boolean]>([
  ["a tick", () => box("Skill 100 of group 10").click(), () => shownText().includes("Skill 100 of group 10")],
  [
    "a move of a section",
    () => pressByKey(button("Move up Skills")),
    () => shownText().indexOf("Group 1") < shownText().indexOf("Role 1"),
  ],
])("%s is in the content in time with 2,000 items", async ([, press, isDone]) => {
  await openLarge();
  expect(isDone()).toBe(false);

  const wait = await timeToChange(press);

  expect(isDone()).toBe(true);
  expect(wait).toBeGreaterThan(0);
  expect(wait).toBeLessThan(longestWait);
  await expect.element(savedLine).toBeVisible();
});

test("every item is in the document, so the search of the browser finds the last one by its text", async () => {
  await openLarge();

  await expect.element(choices.getByText("Skill 100 of group 10", { exact: true })).toBeInTheDocument();
  await expect.element(choices.getByText("Bullet 97 of role 10", { exact: true })).toBeInTheDocument();
});
