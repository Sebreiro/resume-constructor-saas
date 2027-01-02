import { expect, test, vi } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider } from "@/shared/i18n";
import { pressByKey } from "@/shared/testing";
import { ConflictBlock } from "./conflict-block";

const block = page.getByRole("group", { name: "Saved now", exact: true });

const useSaved = block.getByRole("button", { name: "Use the saved text", exact: true });

const saveMine = block.getByRole("button", { name: "Save mine over it", exact: true });

/**
 * Renders the block for a recipe that was changed elsewhere, which no feature has.
 *
 * @returns The stand-ins of the two answers, and the function that says whether a request runs.
 */
const renderBlock = async () => {
  const onUseSaved = vi.fn<() => void>();
  const onSaveMine = vi.fn<() => void>();
  const blockWith = (isWaiting: boolean) => (
    <I18nProvider>
      <ConflictBlock choice={{ saved: <p>Onion soup</p>, onUseSaved, onSaveMine }} isWaiting={isWaiting} />
    </I18nProvider>
  );
  const screen = await render(blockWith(false));

  return { onUseSaved, onSaveMine, setIsWaiting: (isWaiting: boolean) => screen.rerender(blockWith(isWaiting)) };
};

test("is a group named by its line, with the stored item in it", async () => {
  await renderBlock();

  await expect.element(block).toBeVisible();
  await expect.element(block.getByText("Onion soup", { exact: true })).toBeVisible();
});

test("each button answers its own choice", async () => {
  const { onUseSaved, onSaveMine } = await renderBlock();

  await useSaved.click();
  expect([onUseSaved.mock.calls.length, onSaveMine.mock.calls.length]).toEqual([1, 0]);

  await saveMine.click();
  expect([onUseSaved.mock.calls.length, onSaveMine.mock.calls.length]).toEqual([1, 1]);
});

test.for([
  { name: "Use the saved text", pressed: useSaved },
  { name: "Save mine over it", pressed: saveMine },
])("both buttons wait while a request runs, and the pressed one keeps focus: $name", async ({ pressed }) => {
  const { setIsWaiting } = await renderBlock();
  await pressByKey(pressed);

  for (const isWaiting of [true, false]) {
    await setIsWaiting(isWaiting);

    await expect.element(useSaved).toHaveAttribute("aria-disabled", String(isWaiting));
    await expect.element(saveMine).toHaveAttribute("aria-disabled", String(isWaiting));
    await expect.element(pressed).toHaveFocus();
  }
});
