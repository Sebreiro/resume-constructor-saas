import { useRef } from "react";
import { beforeEach, expect, test, vi } from "vitest";
import { userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider } from "@/shared/i18n";
import { FormattedTextField } from "./index";
import type { FormattedTextHandle } from "./index";
import { boldRun, plainRun } from "./text-run";
import type { TextRun } from "./text-run";

const hint = "Select words, then press Bold or Link. A bullet is one paragraph of at most 2,000 characters.";
const requiredError = "Enter a link address.";
const invalidError = "Enter a web address or an e-mail link, such as https://example.com or mailto:name@example.com.";
const tooLongError = "This can have 1,000 characters at most.";

const workAddress = "https://example.test/work";

const linkRun = (text: string, link = workAddress): TextRun => ({ text, isBold: false, link });

const onChange = vi.fn<(runs: TextRun[]) => void>();
const onEnter = vi.fn<() => void>();
const onLinkTyped = vi.fn<(isTyped: boolean) => void>();

/**
 * Called by a submit of the form with what the link part answered: whether the save may go on.
 */
const onSave = vi.fn<(maySave: boolean | undefined) => void>();

beforeEach(() => {
  vi.clearAllMocks();
});

const TestForm = ({ runs }: { readonly runs: readonly TextRun[] }) => {
  const field = useRef<FormattedTextHandle>(null);
  return (
    <I18nProvider>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          onSave(field.current?.settleLink());
        }}
      >
        <FormattedTextField
          label="Text of the bullet"
          initialRuns={runs}
          maxLength={2000}
          onChange={onChange}
          onEnter={onEnter}
          onLinkTyped={onLinkTyped}
          areaRef={useRef(null)}
          ref={field}
        />
        <button type="submit">Save</button>
      </form>
    </I18nProvider>
  );
};

/**
 * Shows the field in a form and selects words of it, with the pointer and the keyboard.
 *
 * @param runs - The runs the field starts with.
 * @param start - The number of characters before the selection.
 * @param length - The number of selected characters; only the cursor is placed for 0.
 * @returns The render result, the parts of the field, and a function that opens the link part.
 */
const renderSelected = async (runs: readonly TextRun[], start: number, length: number) => {
  const screen = await render(<TestForm runs={runs} />);
  const area = screen.getByRole("textbox", { name: "Text of the bullet" });
  const button = (name: string): Locator => screen.getByRole("button", { name, exact: true });
  const address = screen.getByRole("textbox", { name: "Link address" });
  await userEvent.click(area);
  await userEvent.keyboard(`{Home}${"{ArrowRight}".repeat(start)}`);
  if (length > 0) {
    await userEvent.keyboard(`{Shift>}${"{ArrowRight}".repeat(length)}{/Shift}`);
  }
  const open = async (): Promise<void> => {
    await userEvent.click(button("Link"));
    await expect.element(address).toHaveFocus();
  };
  return { screen, area, button, address, open };
};

const selectedText = (): string => window.getSelection()?.toString() ?? "";

test("opens with the address of the link the cursor is in", async () => {
  const { screen, address, open, button } = await renderSelected([plainRun("See "), linkRun("the work")], 6, 0);

  await open();

  await expect.element(address).toHaveValue(workAddress);
  await expect.element(address).toHaveAccessibleDescription("Without https:// at the start, the app adds it.");
  await expect.element(button("Remove the link")).toBeVisible();
  expect(screen.container.querySelectorAll("input")).toHaveLength(1);
});

test("opens with an empty field for words outside a link", async () => {
  const { address, open, button } = await renderSelected([plainRun("See the work")], 4, 8);

  await open();

  await expect.element(address).toHaveValue("");
  await expect.element(button("Remove the link")).not.toBeInTheDocument();
});

test.each([
  ["nothing", "See the work", 4, 0],
  ["a blank", "See the work", 3, 1],
])("is unavailable with nothing selected and says what to do: %s", async (_name, text, start, length) => {
  const { address, button } = await renderSelected([plainRun(text)], start, length);
  const link = button("Link");

  await expect.element(link).toHaveAttribute("aria-disabled", "true");
  await expect.element(link).not.toHaveAttribute("disabled");
  await expect.element(link).toHaveAccessibleDescription(hint);
  await userEvent.click(link, { force: true });

  await expect.element(address).not.toBeInTheDocument();
});

test("is available and has no description with words selected", async () => {
  const { button } = await renderSelected([plainRun("See the work")], 4, 8);

  await expect.element(button("Link")).not.toHaveAttribute("aria-disabled", "true");
  await expect.element(button("Link")).not.toHaveAttribute("aria-describedby");
});

test("sets the link on the selected words", async () => {
  const { area, address, button, open } = await renderSelected([plainRun("See the work now")], 4, 8);
  await open();
  await userEvent.fill(address, workAddress);

  await userEvent.click(button("Set the link"));

  expect(onChange).toHaveBeenLastCalledWith([plainRun("See "), linkRun("the work"), plainRun(" now")]);
  await expect.element(area).toHaveFocus();
  expect(selectedText()).toBe("the work");
  await expect.element(address).not.toBeInTheDocument();
  expect(area.element().textContent).toBe("See the work now");
});

test("leaves the blanks around the selected words out of the link", async () => {
  const { address, button, open } = await renderSelected([plainRun("See the work now")], 3, 10);
  await open();
  await userEvent.fill(address, workAddress);

  await userEvent.click(button("Set the link"));

  expect(onChange).toHaveBeenLastCalledWith([plainRun("See "), linkRun("the work"), plainRun(" now")]);
});

test("keeps bold words bold inside a link", async () => {
  const { address, button, open } = await renderSelected([plainRun("See "), boldRun("the work")], 4, 8);
  await open();
  await userEvent.fill(address, "mailto:ana@example.test");

  await userEvent.click(button("Set the link"));

  const link = { text: "the work", isBold: true, link: "mailto:ana@example.test" };
  expect(onChange).toHaveBeenLastCalledWith([plainRun("See "), link]);
});

test("puts the link on the words that were selected when the part opened", async () => {
  const { area, address, button, open } = await renderSelected([plainRun("See the work")], 4, 8);
  await open();
  await userEvent.fill(address, workAddress);
  await userEvent.click(area);
  await userEvent.keyboard("{Home}Now: ");

  await userEvent.click(button("Set the link"));

  expect(onChange).toHaveBeenLastCalledWith([plainRun("Now: See "), linkRun("the work")]);
});

test("changes nothing when the words of the link were deleted meanwhile", async () => {
  const { area, address, button, open } = await renderSelected([plainRun("See the work")], 4, 8);
  await open();
  await userEvent.fill(address, workAddress);
  await userEvent.click(area);
  await userEvent.keyboard("{Control>}a{/Control}{Delete}");
  onChange.mockClear();

  await userEvent.click(button("Set the link"));

  expect(onChange).not.toHaveBeenCalled();
  await expect.element(address).not.toBeInTheDocument();
});

test("changes the whole link when a part of it is selected", async () => {
  const { address, button, open } = await renderSelected([plainRun("See "), linkRun("the work")], 4, 3);
  await open();
  await userEvent.fill(address, "https://example.test/other");

  await userEvent.click(button("Set the link"));

  expect(onChange).toHaveBeenLastCalledWith([plainRun("See "), linkRun("the work", "https://example.test/other")]);
});

test("starts again for other words when Link is pressed while the part is open", async () => {
  const { area, address, button, open } = await renderSelected([plainRun("See the work")], 4, 8);
  await open();
  await userEvent.fill(address, "typed");
  await userEvent.click(area);
  await userEvent.keyboard("{Home}{Shift>}{ArrowRight}{ArrowRight}{ArrowRight}{/Shift}");

  await open();
  await expect.element(address).toHaveValue("");
  await userEvent.fill(address, workAddress);
  await userEvent.click(button("Set the link"));

  expect(onChange).toHaveBeenLastCalledWith([linkRun("See"), plainRun(" the work")]);
});

test.each([
  ["example.test/work", "https://example.test/work"],
  ["  example.test:8443  ", "https://example.test:8443"],
  ["http://example.test", "http://example.test"],
  ["mailto:ana@example.test", "mailto:ana@example.test"],
])("adds https:// to an address without a scheme: %s", async (typed, link) => {
  const { address, button, open } = await renderSelected([plainRun("work")], 0, 4);
  await open();
  await userEvent.fill(address, typed);

  await userEvent.click(button("Set the link"));

  expect(onChange).toHaveBeenLastCalledWith([linkRun("work", link)]);
});

test.each([
  ["empty", "", requiredError],
  ["blank", "   ", requiredError],
  ["a script", "javascript:alert(1)", invalidError],
  ["an e-mail address without its scheme", "ana@example.test", invalidError],
  ["with a blank", "example.test/a b", invalidError],
  ["too long with its scheme", `example.test/${"w".repeat(980)}`, tooLongError],
])("shows the error of a wrong, an empty and a too long address and stays open: %s", async (_name, typed, error) => {
  const { screen, address, button, open } = await renderSelected([plainRun("work")], 0, 4);
  await open();
  await userEvent.fill(address, typed);

  await userEvent.click(button("Set the link"));

  await expect.element(address).toHaveAttribute("aria-invalid", "true");
  await expect.element(address).toHaveFocus();
  await expect.element(address).toHaveValue(typed);
  await expect.element(screen.getByText(error)).toBeVisible();
  expect(onChange).not.toHaveBeenCalled();
});

test("takes an address of 1,000 characters", async () => {
  const longest = `https://example.test/${"w".repeat(979)}`;
  const { address, button, open } = await renderSelected([plainRun("work")], 0, 4);
  await open();
  await userEvent.fill(address, longest);

  await userEvent.click(button("Set the link"));

  expect(longest).toHaveLength(1000);
  expect(onChange).toHaveBeenLastCalledWith([linkRun("work", longest)]);
});

test("removes a link", async () => {
  const { area, address, button, open } = await renderSelected([plainRun("See "), linkRun("the work")], 6, 0);
  await open();

  await userEvent.click(button("Remove the link"));

  expect(onChange).toHaveBeenLastCalledWith([plainRun("See the work")]);
  await expect.element(area).toHaveFocus();
  await expect.element(address).not.toBeInTheDocument();
  await expect.element(button("Link")).toHaveAttribute("aria-disabled", "true");
});

test("closes with Escape and with Back to the text and changes nothing", async () => {
  const { area, address, button, open } = await renderSelected([plainRun("See the work")], 4, 8);
  const ways = [() => userEvent.keyboard("{Escape}"), () => userEvent.click(button("Back to the text"))];

  for (const close of ways) {
    await open();
    await userEvent.fill(address, workAddress);
    await close();

    await expect.element(address).not.toBeInTheDocument();
    await expect.element(area).toHaveFocus();
    expect(selectedText()).toBe("the work");
  }

  expect(onChange).not.toHaveBeenCalled();
});

test("closes with Escape in the area, and keeps Escape from the page only while it is open", async () => {
  const { area, address, open } = await renderSelected([plainRun("See the work")], 4, 8);
  const onEscape = vi.fn<() => void>();
  area.element().ownerDocument.addEventListener("keydown", onEscape, { once: true });
  await open();
  area.element().focus();

  await userEvent.keyboard("{Escape}");
  await expect.element(address).not.toBeInTheDocument();
  expect(onEscape).not.toHaveBeenCalled();

  await userEvent.keyboard("{Escape}");
  expect(onEscape).toHaveBeenCalledTimes(1);
});

test("sets the link with Enter and asks for no save", async () => {
  const { area, address, open } = await renderSelected([plainRun("See the work")], 4, 8);
  await open();
  await userEvent.keyboard("example.test/work{Enter}");

  expect(onChange).toHaveBeenLastCalledWith([plainRun("See "), linkRun("the work")]);
  await expect.element(area).toHaveFocus();
  await expect.element(address).not.toBeInTheDocument();
  expect(onSave).not.toHaveBeenCalled();
  expect(onEnter).not.toHaveBeenCalled();
});

test("shows the error with Enter as an alert and asks for no save", async () => {
  const { screen, open } = await renderSelected([plainRun("See the work")], 4, 8);
  await open();

  await userEvent.keyboard("{Enter}");

  await expect.element(screen.getByRole("alert")).toHaveTextContent(requiredError);
  expect(onSave).not.toHaveBeenCalled();
});

test("sets a typed address when the form is saved", async () => {
  const { area, address, button, open } = await renderSelected([plainRun("See the work")], 4, 8);
  await open();
  await userEvent.fill(address, "example.test/work");

  await userEvent.click(button("Save"));

  expect(onSave.mock.calls).toEqual([[true]]);
  expect(onChange).toHaveBeenLastCalledWith([plainRun("See "), linkRun("the work")]);
  await expect.element(address).not.toBeInTheDocument();
  await expect.element(area).not.toHaveFocus();
});

test("stops the save for a wrong address", async () => {
  const { address, button, open } = await renderSelected([plainRun("See the work")], 4, 8);
  await open();
  await userEvent.fill(address, "javascript:alert(1)");

  await userEvent.click(button("Save"));

  expect(onSave.mock.calls).toEqual([[false]]);
  await expect.element(address).toHaveAccessibleDescription(new RegExp(invalidError.slice(0, 40)));
  await expect.element(address).toHaveFocus();
  expect(onChange).not.toHaveBeenCalled();
});

test("ignores an empty field when the form is saved", async () => {
  const { address, button, open } = await renderSelected([plainRun("See "), linkRun("the work")], 6, 0);
  await open();
  await userEvent.clear(address);

  await userEvent.click(button("Save"));

  expect(onSave.mock.calls).toEqual([[true]]);
  expect(onChange).not.toHaveBeenCalled();
  await expect.element(address).not.toBeInTheDocument();
});

test("lets the form be saved while the part is closed", async () => {
  const { button } = await renderSelected([plainRun("See the work")], 4, 8);

  await userEvent.click(button("Save"));

  expect(onSave.mock.calls).toEqual([[true]]);
});

test("tells the form while an address is typed and not set", async () => {
  const { address, button, open } = await renderSelected([plainRun("See "), linkRun("the work")], 6, 0);
  await open();
  await userEvent.fill(address, "https://example.test/other");
  expect(onLinkTyped).toHaveBeenLastCalledWith(true);

  await userEvent.fill(address, workAddress);
  expect(onLinkTyped).toHaveBeenLastCalledWith(false);

  await userEvent.fill(address, "https://example.test/other");
  await userEvent.click(button("Back to the text"));
  expect(onLinkTyped).toHaveBeenLastCalledWith(false);
});
