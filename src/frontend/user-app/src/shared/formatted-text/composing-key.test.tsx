import { useRef } from "react";
import { beforeEach, expect, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider } from "@/shared/i18n";
import { FormattedTextField } from "./index";
import { plainRun } from "./text-run";

const onEnter = vi.fn<() => void>();
const onChange = vi.fn<() => void>();

const area = page.getByRole("textbox", { name: "Text of the bullet" });
const address = page.getByRole("textbox", { name: "Link address" });
const addressError = page.getByText("Enter a link address.", { exact: true });

const TestForm = () => (
  <I18nProvider>
    <FormattedTextField
      label="Text of the bullet"
      initialRuns={[plainRun("Led a team")]}
      maxLength={2000}
      onChange={onChange}
      onEnter={onEnter}
      onLinkTyped={vi.fn()}
      areaRef={useRef(null)}
      ref={useRef(null)}
    />
  </I18nProvider>
);

/**
 * Sends a key press as Safari sends the one that ended a composition: with the key code 229, which says that an input
 * method took the key, and with `isComposing` already false.
 *
 * @param field - The field that has focus.
 * @param key - The name of the key.
 */
const pressComposingKey = (field: Locator, key: string): void => {
  const press = { key, code: key, keyCode: 229, isComposing: false, bubbles: true, cancelable: true };
  field.element().dispatchEvent(new KeyboardEvent("keydown", press));
};

/**
 * Composes a word in a field and ends it, without the key that ended it.
 *
 * @param field - The field that has focus.
 */
const compose = (field: Locator): void => {
  for (const type of ["compositionstart", "compositionend"]) {
    field.element().dispatchEvent(new CompositionEvent(type, { data: "語", bubbles: true }));
  }
};

const openLink = async (): Promise<void> => {
  await userEvent.keyboard("{Control>}a{/Control}");
  await page.getByRole("button", { name: "Link", exact: true }).click();
  await expect.element(address).toHaveFocus();
};

const expectEnterToSave = async (): Promise<void> => {
  await userEvent.keyboard("{Enter}");
  expect(onEnter).toHaveBeenCalledTimes(1);
};

beforeEach(async () => {
  onEnter.mockClear();
  onChange.mockClear();
  await render(<TestForm />);
  await userEvent.click(area);
});

test("the Enter that ended a composition in the text asks for no save when it comes after the end", () => {
  compose(area);
  pressComposingKey(area, "Enter");

  expect(onEnter).not.toHaveBeenCalled();
  expect(onChange).not.toHaveBeenCalled();
});

test.for(["Enter", "Escape"])(
  "the %s that ended a composition in the link address leaves the part open",
  async (key) => {
    await openLink();

    compose(address);
    pressComposingKey(address, key);

    await expect.element(address).toHaveFocus();
    expect(addressError.elements()).toHaveLength(0);
  },
);

test("the Escape that ended a composition in the text leaves an open link part open", async () => {
  await openLink();
  await userEvent.click(area);

  compose(area);
  pressComposingKey(area, "Escape");

  await expect.element(area).toHaveFocus();
  await expect.element(address).toBeVisible();
});

test("the next Enter asks for a save, as soon as the key that ended the composition is let go", async () => {
  compose(area);
  pressComposingKey(area, "Enter");
  area.element().dispatchEvent(new KeyboardEvent("keyup", { key: "Enter", code: "Enter", bubbles: true }));

  await expectEnterToSave();
});

/**
 * Firefox enters an emoji, and a sign no key has, as a composition that no key ends, so no key is let go after it.
 */
test("an Enter right after a composition that no key ended asks for a save", async () => {
  compose(area);

  await expectEnterToSave();
});
