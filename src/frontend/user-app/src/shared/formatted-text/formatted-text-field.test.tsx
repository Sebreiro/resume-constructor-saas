import { useEffect, useRef, useState } from "react";
import type { ReactNode } from "react";
import { expect, test, vi } from "vitest";
import { server, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider, initI18n } from "@/shared/i18n";
import { showContrastTheme } from "@/shared/testing";
import { TextField } from "@/shared/ui";
import { FormattedTextField, loadFormattedTextEditor } from "./index";
import type { FormattedTextFieldProps, FormattedTextHandle } from "./index";
import { boldRun, plainRun } from "./text-run";
import type { TextRun } from "./text-run";

const onChange = vi.fn<(runs: TextRun[]) => void>();

const onEnter = vi.fn<() => void>();

const label = "Text of the bullet";
const hint = "Select words, then press Bold or Link. The text is one paragraph of at most 2,000 characters.";
const errorText = "Enter the text of the bullet.";
const focusArea = "Focus the area";
const focusField = "Focus the field";

const workRun: TextRun = { text: "the work", isBold: false, link: "https://example.test/work" };

const lineStrong = "rgb(200, 205, 213)";
const blue = "rgb(11, 98, 196)";
const red = "rgb(192, 48, 61)";
const chip = "rgb(211, 221, 236)";
const onChip = "rgb(20, 42, 69)";

/**
 * The props a test may set on the field of {@link TestForm}.
 */
interface TestFormProps extends Pick<FormattedTextFieldProps, "error" | "errorAlertKey" | "isOptional"> {
  /** The runs the field starts with. */
  readonly runs: readonly TextRun[];
}

/**
 * Shows the field above two buttons, each of which gives it focus in one of the two ways a form can.
 */
const TestForm = ({ runs, ...line }: TestFormProps) => {
  const areaRef = useRef<HTMLElement>(null);
  const fieldRef = useRef<FormattedTextHandle>(null);
  return (
    <I18nProvider>
      <FormattedTextField
        {...line}
        label={label}
        initialRuns={runs}
        maxLength={2000}
        onChange={onChange}
        onEnter={onEnter}
        onLinkTyped={vi.fn()}
        areaRef={areaRef}
        ref={fieldRef}
      />
      <button type="button" onClick={() => areaRef.current?.focus()}>
        {focusArea}
      </button>
      <button type="button" onClick={() => fieldRef.current?.focus()}>
        {focusField}
      </button>
    </I18nProvider>
  );
};

const renderForm = async (runs: readonly TextRun[], wrap: (form: ReactNode) => ReactNode = (form) => form) => {
  onChange.mockClear();
  onEnter.mockClear();
  const screen = await render(wrap(<TestForm runs={runs} />));
  const area = screen.getByRole("textbox", { name: label });
  await expect.element(area).toBeVisible();
  return { screen, area, bold: screen.getByRole("button", { name: "Bold" }) };
};

/**
 * Selects words with the pointer and the keyboard, from their end to their start. It comes from the end of the text,
 * because for 200 ms after it took focus the editor takes a cursor at the start of the text for one the browser set.
 *
 * @param area - The area.
 * @param start - The number of characters before the selection.
 * @param length - The number of selected characters; only the cursor is placed for 0.
 */
const select = async (area: Locator, start: number, length: number): Promise<void> => {
  const after = area.element().textContent.length - start - length;
  const back = (count: number): string => "{ArrowLeft}".repeat(count);
  await userEvent.click(area);
  await userEvent.keyboard(`{End}${back(after)}${length === 0 ? "" : `{Shift>}${back(length)}{/Shift}`}`);
};

const selectedText = (): string => window.getSelection()?.toString() ?? "";

test("shows the editor also when nobody loaded it before", async () => {
  const { area } = await renderForm([plainRun("Led a team")]);

  await expect.element(area).toHaveTextContent("Led a team");
});

test("is on the page in the same step once the editor is loaded", async () => {
  await loadFormattedTextEditor();
  const shownAtOnce = vi.fn<(isShown: boolean) => void>();
  const Watcher = ({ children }: { readonly children: ReactNode }) => {
    useEffect(() => {
      shownAtOnce(document.querySelector('[role="textbox"]') !== null);
    }, []);
    return children;
  };

  await renderForm([], (form) => <Watcher>{form}</Watcher>);

  expect(shownAtOnce.mock.calls).toEqual([[true]]);
});

test("names the area by its label and describes it by the error line and the hint line", async () => {
  const { screen, area } = await renderForm([]);

  await expect.element(area).toHaveAccessibleName(label);
  await expect.element(area).toHaveAccessibleDescription(hint);
  await expect.element(area).not.toHaveAttribute("aria-invalid");

  await screen.rerender(<TestForm runs={[]} error={errorText} />);

  await expect.element(area).toHaveAccessibleDescription(`${errorText} ${hint}`);
});

test("says that the area is required", async () => {
  const { area } = await renderForm([]);

  await expect.element(area).toBeRequired();
});

test("says nothing of it for a text that may be missing", async () => {
  const { screen, area } = await renderForm([]);

  await screen.rerender(<TestForm key="optional" runs={[]} isOptional />);

  await expect.element(area).toBeVisible();
  await expect.element(area).not.toBeRequired();
  await expect.element(area).not.toHaveAttribute("aria-required");
});

test("puts the cursor into the text when the label is pressed", async () => {
  const { screen, area } = await renderForm([plainRun("Led a team")]);

  await userEvent.click(screen.getByText(label, { exact: true }));
  await expect.element(area).toHaveFocus();
  await userEvent.keyboard("!");

  await expect.element(area).toHaveTextContent("Led a team!");
});

test("the error line has the look of the one of every other field", async () => {
  const { screen } = await renderForm([]);
  await screen.rerender(
    <>
      <TestForm runs={[]} error={errorText} />
      <TextField label="Another field" error="Another error" />
    </>,
  );
  const line = screen.getByText(errorText);
  const other = screen.getByText("Another error");
  const lookOf = (element: Element) => {
    const { color, fontSize, marginTop, overflowWrap } = getComputedStyle(element);
    return [element.tagName, element.className, color, fontSize, marginTop, overflowWrap];
  };

  expect(lookOf(line.element())).toEqual(lookOf(other.element()));
});

test("writes the greatest length in the format of the language", async () => {
  await initI18n("es");
  const screen = await render(<TestForm runs={[]} />);

  await expect.element(screen.getByText("un solo párrafo de 2000 caracteres", { exact: false })).toBeVisible();
  await expect.element(screen.getByRole("group", { name: "Formato del texto" })).toBeVisible();
});

test("has an area of at least 96 px that grows with its text", async () => {
  const { area } = await renderForm([]);
  const element = area.element();

  expect(element.getBoundingClientRect().height).toBe(96);

  await userEvent.fill(area, "word ".repeat(300));

  expect(element.getBoundingClientRect().height).toBeGreaterThan(96);
  expect(element.scrollHeight).toBeLessThanOrEqual(element.clientHeight);
  expect(element.scrollTop).toBe(0);
});

test("breaks a word of 2,000 characters inside a field of 222 px", async () => {
  const { area } = await renderForm([plainRun("w".repeat(2000))], (form) => <div style={{ width: 222 }}>{form}</div>);
  const element = area.element();

  expect(element.getBoundingClientRect().width).toBe(222);
  expect(element.scrollWidth).toBeLessThanOrEqual(element.clientWidth);
  expect(element.scrollHeight).toBeLessThanOrEqual(element.clientHeight);
});

test("takes a pasted text that is too long as a whole", async () => {
  const { area } = await renderForm([]);
  const clipboardData = new DataTransfer();
  clipboardData.setData("text/plain", "w".repeat(3000));

  await userEvent.click(area);
  area.element().dispatchEvent(new ClipboardEvent("paste", { clipboardData, bubbles: true, cancelable: true }));

  expect(onChange.mock.lastCall?.[0].map(({ text }) => text.length)).toEqual([3000]);
});

test.each([
  ["emoji", "👩‍💻 built 🚀"],
  ["right-to-left text", "قاد فريقا من ستة"],
  ["code", "if (a < b) { return <b>**x**</b>; }"],
])("shows text as it was typed: %s", async (_name, text) => {
  const { area } = await renderForm([plainRun(text)]);

  expect(area.element().textContent).toBe(text);
  expect(getComputedStyle(area.element()).direction).toBe(text.startsWith("ق") ? "rtl" : "ltr");
});

test("tells on the Bold button whether the words are bold", async () => {
  const { area, bold } = await renderForm([boldRun("Led "), plainRun("a team")]);

  await expect.element(bold).toHaveAttribute("aria-pressed", "false");
  await select(area, 1, 0);
  await expect.element(bold).toHaveAttribute("aria-pressed", "true");
  await expect.element(bold).toHaveStyle({ backgroundColor: chip, color: onChip });
  await select(area, 7, 0);
  await expect.element(bold).toHaveAttribute("aria-pressed", "false");
});

test("keeps the selection after a press on Bold", async () => {
  const { area, bold } = await renderForm([plainRun("Led a team")]);
  await select(area, 4, 6);

  await userEvent.click(bold);

  await expect.element(area).toHaveFocus();
  expect(selectedText()).toBe("a team");
  expect(onChange).toHaveBeenLastCalledWith([plainRun("Led "), boldRun("a team")]);

  await userEvent.click(bold);

  expect(selectedText()).toBe("a team");
  expect(onChange).toHaveBeenLastCalledWith([plainRun("Led a team")]);
});

test("gives focus back to the area after Bold is pressed with the keyboard", async () => {
  const { area, bold } = await renderForm([plainRun("Led a team")]);
  await select(area, 4, 6);

  bold.element().focus();
  await userEvent.keyboard("{Enter}");

  await expect.element(area).toHaveFocus();
  expect(selectedText()).toBe("a team");
  expect(onChange).toHaveBeenLastCalledWith([plainRun("Led "), boldRun("a team")]);
  expect(onEnter).not.toHaveBeenCalled();
});

test("tells on the Bold button what Ctrl+B did", async () => {
  const { area, bold } = await renderForm([plainRun("Led a team")]);
  await select(area, 4, 6);

  await userEvent.keyboard("{Control>}b{/Control}");

  await expect.element(bold).toHaveAttribute("aria-pressed", "true");
  expect(selectedText()).toBe("a team");
});

test("writes the next words bold when Bold is pressed with nothing selected", async () => {
  const { area, bold } = await renderForm([]);
  await userEvent.click(area);
  await userEvent.click(bold);

  await userEvent.keyboard("Led");

  expect(onChange).toHaveBeenLastCalledWith([boldRun("Led")]);
});

test("asks for a save with Enter and adds no line", async () => {
  const { area } = await renderForm([plainRun("Led a team")]);
  await userEvent.click(area);

  await userEvent.keyboard("{Enter}");

  expect(onEnter).toHaveBeenCalledTimes(1);
  expect(onChange).not.toHaveBeenCalled();
  expect(area.element().querySelectorAll("p, br")).toHaveLength(1);
});

test("does not ask for a save with the Enter that ends a composed character", async () => {
  const { area } = await renderForm([plainRun("Led a team")]);
  await userEvent.click(area);
  const enter = { key: "Enter", code: "Enter", isComposing: true, bubbles: true, cancelable: true };

  area.element().dispatchEvent(new KeyboardEvent("keydown", enter));

  expect(onEnter).not.toHaveBeenCalled();
});

test("leaves the area with Tab", async () => {
  const { screen, area } = await renderForm([plainRun("Led a team")]);
  await userEvent.click(area);

  await userEvent.keyboard("{Tab}");

  await expect.element(area).not.toHaveFocus();
  await expect.element(screen.getByRole("button", { name: focusArea })).toHaveFocus();
  expect(onChange).not.toHaveBeenCalled();
});

test("puts the cursor in a link without opening it", async () => {
  const wasStopped = vi.fn<(isStopped: boolean) => void>();
  const { screen, area } = await renderForm([plainRun("See "), workRun]);
  const link = area.getByRole("link", { name: "the work" });
  const watch = (event: MouseEvent): void => {
    wasStopped(event.defaultPrevented);
    event.preventDefault();
  };
  window.addEventListener("click", watch, { once: true });

  await expect.element(link).toHaveStyle({ color: blue, textDecorationLine: "underline" });
  await userEvent.click(link);

  expect(wasStopped.mock.calls).toEqual([[true]]);
  await expect.element(area).toHaveFocus();
  await expect.element(screen.getByRole("button", { name: "Link" })).not.toHaveAttribute("aria-disabled", "true");
});

test("marks the area invalid with an error and focuses it from outside", async () => {
  const { screen, area } = await renderForm([plainRun("Led a team")]);
  await expect.element(area).toHaveStyle({ borderTopColor: lineStrong });
  await userEvent.hover(area);
  await expect.element(area).toHaveStyle({ borderTopColor: blue });

  await screen.rerender(<TestForm runs={[]} error={errorText} />);

  await expect.element(area).toHaveAttribute("aria-invalid", "true");
  await expect.element(area).toHaveStyle({ borderTopColor: red });
  for (const name of [focusArea, focusField]) {
    await userEvent.click(screen.getByRole("button", { name }));
    await expect.element(area).toHaveFocus();
  }
  await expect.element(area).toHaveStyle({ outlineStyle: "solid", outlineColor: blue });

  await screen.rerender(<TestForm runs={[]} />);

  await expect.element(area).not.toHaveAttribute("aria-invalid");
});

test.each([focusArea, focusField])("keeps the selection when it is focused from outside: %s", async (name) => {
  const { screen, area } = await renderForm([plainRun("Led a team")]);
  await select(area, 4, 6);

  await userEvent.click(screen.getByRole("button", { name }));

  await expect.element(area).toHaveFocus();
  await expect.poll(selectedText).toBe("a team");
});

test("makes the error line a new alert for each alert key, and no alert without one", async () => {
  const { screen } = await renderForm([]);
  await screen.rerender(<TestForm runs={[]} error={errorText} />);
  await expect.element(screen.getByText(errorText)).not.toHaveAttribute("role");

  await screen.rerender(<TestForm runs={[]} error={errorText} errorAlertKey={1} />);
  const first = screen.getByRole("alert").element();
  await screen.rerender(<TestForm runs={[]} error={errorText} errorAlertKey={2} />);

  await expect.element(screen.getByRole("alert")).toHaveTextContent(errorText);
  expect(screen.getByRole("alert").element()).not.toBe(first);
});

test("keeps what was typed when the form renders again", async () => {
  const Counter = () => {
    const [count, setCount] = useState(0);
    return (
      <>
        <TestForm runs={[]} />
        <button
          type="button"
          onClick={() => {
            setCount(count + 1);
          }}
        >
          {`Count ${String(count)}`}
        </button>
      </>
    );
  };
  const screen = await render(<Counter />);
  const area = screen.getByRole("textbox", { name: label });
  await userEvent.click(area);
  await userEvent.keyboard("Led a team");

  await userEvent.click(screen.getByRole("button", { name: "Count 0" }));

  await expect.element(screen.getByRole("button", { name: "Count 1" })).toBeVisible();
  expect(area.element().textContent).toBe("Led a team");
});

test("starts with the cursor at the end of the text when a form gives it focus", async () => {
  const { screen, area } = await renderForm([plainRun("Led a "), boldRun("team")]);

  await screen.getByRole("button", { name: focusArea }).click();
  await userEvent.keyboard("!");

  await expect.element(area).toHaveTextContent("Led a team!");
  expect(onChange).toHaveBeenLastCalledWith([plainRun("Led a "), boldRun("team!")]);
});

if (server.browser === "chromium") {
  test("a pressed Bold looks like no other button with a contrast theme of the system", async () => {
    await showContrastTheme();
    const { area, bold } = await renderForm([boldRun("Led "), plainRun("a team")]);
    const lookOf = () => {
      const { borderTopColor, borderTopWidth, backgroundColor } = getComputedStyle(bold.element());
      const { width, height } = bold.element().getBoundingClientRect();
      return { edge: [borderTopColor, borderTopWidth], backgroundColor, size: [width, height] };
    };
    await expect.element(bold).toHaveAttribute("aria-pressed", "false");
    const atRest = lookOf();

    await select(area, 1, 0);

    await expect.element(bold).toHaveAttribute("aria-pressed", "true");
    const pressed = lookOf();
    expect([atRest.edge[1], pressed.edge[1]]).toEqual(["1px", "3px"]);
    expect(pressed.edge[0]).not.toBe(atRest.edge[0]);
    expect(pressed.backgroundColor).toBe(atRest.backgroundColor);
    expect(pressed.size).toEqual(atRest.size);
  });
}
