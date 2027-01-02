import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { applyAccountMock, applyLibraryMock, mockCreatedAt, mockFilledLibrary, sentLibraryRequests } from "@/api";
import type { ContactResponseDto } from "@/api";
import { setLanguage } from "@/shared/i18n";
import { renderScreen, waitForArrival } from "@/shared/testing";
import { LibraryScreen } from "./library-screen";

const [first, second, third] = ["+351 900 000 001", "+351 900 000 002", "+351 900 000 003"];

const numbers = [first, second, third];

const contactOf = (value: string): ContactResponseDto => ({
  id: `01980000-0000-7000-8000-00000000000${value.slice(-1)}`,
  version: 1,
  createdAt: mockCreatedAt,
  type: "Phone",
  value,
});

/**
 * Renders the library page with phone numbers as its contacts.
 *
 * @param values - The numbers.
 * @returns A reader of the names and the states of the move buttons, in the order of the page.
 */
const renderItems = async (values: readonly string[]) => {
  await applyAccountMock({ session: "signed-in" });
  await applyLibraryMock({ library: { ...mockFilledLibrary, contacts: values.map(contactOf) } });
  const { screen } = await renderScreen(<LibraryScreen />, { path: "/library" });
  await expect.poll(() => screen.container.querySelectorAll("li:not([role='group'] li)").length).toBe(values.length);

  return {
    moves: () =>
      page
        .getByRole("button", { name: /^Move /u })
        .elements()
        .map((button) => [button.textContent, button.getAttribute("aria-disabled")]),
  };
};

const moveButton = (name: string) => page.getByRole("button", { name, exact: true });

test("has no move buttons for one item", async () => {
  const { moves } = await renderItems(numbers.slice(0, 1));

  await expect.element(moveButton(`Edit Phone ${first}`)).toBeVisible();

  expect(moves()).toEqual([]);
});

test("has both for every item of a longer list, unavailable at the ends, where a press sends nothing", async () => {
  const { moves } = await renderItems(numbers);

  await expect.poll(moves).toEqual([
    ["Move up", "true"],
    ["Move down", "false"],
    ["Move up", "false"],
    ["Move down", "false"],
    ["Move up", "false"],
    ["Move down", "true"],
  ]);
  await moveButton(`Move up Phone ${first}`).click({ force: true });
  await moveButton(`Move down Phone ${third}`).click({ force: true });

  await waitForArrival();
  expect(sentLibraryRequests()).toEqual([]);
});

test("an unavailable button keeps its place in the order of the Tab key", async () => {
  await renderItems(numbers.slice(0, 2));
  const [moveUp, moveDown] = [moveButton(`Move up Phone ${first}`), moveButton(`Move down Phone ${first}`)];
  await expect.element(moveUp).toBeVisible();

  (moveButton(`Edit Phone ${first}`).element() as HTMLElement).focus();
  await userEvent.tab();
  await expect.element(moveUp).toHaveFocus();
  await userEvent.tab();

  await expect.element(moveDown).toHaveFocus();
});

test.for([
  { language: "en", name: "Move down Phone" },
  { language: "es", name: "Bajar Teléfono" },
] as const)("the row wraps at 320 pixels: $language", async ({ language, name }) => {
  onTestFinished(() => page.viewport(414, 896));
  await setLanguage(language);
  await page.viewport(320, 800);
  await renderItems(numbers);
  await expect.element(moveButton(`${name} ${first}`)).toBeVisible();

  const right = Math.max(
    ...page
      .getByRole("button")
      .elements()
      .map((element) => element.getBoundingClientRect().right),
  );

  expect(right).toBeLessThanOrEqual(320 - 16);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(320);
});
