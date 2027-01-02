import { expect, onTestFinished, test } from "vitest";
import { page } from "vitest/browser";
import type { LibraryResponseDto } from "@/api";
import {
  formField,
  libraryWith,
  renderLibraryScreen,
  testEmail,
  testItem,
  testJob,
  testRole,
} from "./library-test-page";

/**
 * The longest time between the press on "Edit" and the form that has focus, in milliseconds. It is a guard against a
 * page whose work grows faster than the library, and no promise.
 */
const longestWait = 2000;

/**
 * A library of 2,000 bullets in ten roles, beside one contact.
 */
const manyBullets = libraryWith({
  contacts: [testEmail],
  jobs: [
    testJob(
      1,
      "Example Works",
      ...Array.from({ length: 10 }, (_role, role) =>
        testRole(role + 1, `Role ${String(role + 1)}`, {
          bullets: Array.from({ length: 200 }, (_bullet, bullet) =>
            testItem(role * 200 + bullet + 1, {
              runs: [{ text: `Bullet ${String(bullet + 1)} of role ${String(role + 1)}`, bold: false }],
            }),
          ),
        }),
      ),
    ),
  ],
});

/**
 * Presses "Edit" of the contact and measures until its form has focus. The browser writes both times down itself, so
 * the time in which the test looks for the button and the field does not count.
 *
 * @param library - A library with the contact {@link testEmail}.
 * @returns The time in milliseconds.
 */
const timeToOpenForm = async (library: LibraryResponseDto): Promise<number> => {
  await renderLibraryScreen({ library });
  const edit = page.getByRole("region", { name: "Contacts", exact: true }).getByRole("button", { name: /^Edit /u });
  const times = { pressed: 0, focused: 0 };
  const listening = new AbortController();
  onTestFinished(() => {
    listening.abort();
  });
  const onPress = (): void => {
    times.pressed = performance.now();
  };
  const onFocus = ({ target }: FocusEvent): void => {
    if (target instanceof Element && target.closest("form") !== null) {
      times.focused = performance.now();
    }
  };
  window.addEventListener("click", onPress, { capture: true, once: true, signal: listening.signal });
  window.addEventListener("focusin", onFocus, { signal: listening.signal });

  await edit.click();

  await expect.element(formField("Kind")).toHaveFocus();
  return times.focused - times.pressed;
};

test("a form opens in time on a page with 2,000 bullets", async () => {
  const wait = await timeToOpenForm(manyBullets);

  expect(document.querySelectorAll("#experience [role='group'] li")).toHaveLength(2000);
  expect(wait).toBeGreaterThan(0);
  expect(wait).toBeLessThan(longestWait);
});
