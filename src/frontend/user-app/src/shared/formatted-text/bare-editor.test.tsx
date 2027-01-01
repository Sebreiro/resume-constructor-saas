import { StrictMode } from "react";
import type { ReactNode } from "react";
import { expect, onTestFinished, test, vi } from "vitest";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { BareEditor } from "./bare-editor";
import type { TextRun } from "./text-run";

const label = "What you did";
const hint = "One sentence.";
const other = "Save";

const plain = (text: string): TextRun => ({ text, isBold: false, link: undefined });

const bold = (text: string): TextRun => ({ text, isBold: true, link: undefined });

const startRuns: readonly TextRun[] = [
  plain("Led "),
  bold("a team"),
  plain(", see "),
  { text: "the work", isBold: false, link: "https://example.test/work" },
];

const startText = "Led a team, see the work";

/**
 * Renders the editor with its label and its line above a button, as a form does.
 *
 * @param initialRuns - The runs the editor starts with.
 * @param wrap - Puts the rendered parts into an outer element.
 * @returns The text area, the change function it calls, and the render result.
 */
const renderEditor = async (
  initialRuns: readonly TextRun[],
  wrap: (parts: ReactNode) => ReactNode = (parts) => parts,
) => {
  const onChange = vi.fn<(runs: TextRun[]) => void>();
  const screen = await render(
    wrap(
      <>
        <span id="label">{label}</span>
        <BareEditor initialRuns={initialRuns} onChange={onChange} labelId="label" lineIds="hint" />
        <p id="hint">{hint}</p>
        <input aria-label={other} />
      </>,
    ),
  );
  const area = screen.getByRole("textbox", { name: label });
  await expect.element(area).toBeVisible();
  return { area, onChange, screen };
};

const styleElements = (): Element[] => [...document.querySelectorAll("style")];

const styledElements = (): Element[] => [...document.querySelectorAll("[style]")];

test("shows the runs it starts with", async () => {
  const { area, onChange } = await renderEditor(startRuns);

  expect(area.element().textContent).toBe(startText);
  expect(area.element().querySelector("strong")?.textContent).toBe("a team");
  await expect
    .element(area.getByRole("link", { name: "the work" }))
    .toHaveAttribute("href", "https://example.test/work");
  expect(onChange).not.toHaveBeenCalled();
});

test("has the name of its label and the description of its lines", async () => {
  const { area } = await renderEditor([]);

  await expect.element(area).toHaveAccessibleName(label);
  await expect.element(area).toHaveAccessibleDescription(hint);
});

test("has no description when no line describes it", async () => {
  const screen = await render(
    <>
      <span id="label">{label}</span>
      <BareEditor initialRuns={[]} onChange={vi.fn()} labelId="label" lineIds={undefined} />
    </>,
  );

  await expect.element(screen.getByRole("textbox", { name: label })).not.toHaveAttribute("aria-describedby");
});

test("gives typed text as runs", async () => {
  const { area, onChange } = await renderEditor([]);

  await userEvent.click(area);
  await userEvent.keyboard("Led a team");

  expect(onChange).toHaveBeenLastCalledWith([plain("Led a team")]);
});

test("keeps typed text that looks like markup as text", async () => {
  const typed = "**a** _b_ <b>c</b> https://example.test ";
  const { area, onChange } = await renderEditor([]);

  await userEvent.click(area);
  await userEvent.keyboard(typed);

  expect(onChange).toHaveBeenLastCalledWith([plain(typed)]);
  expect(area.element().querySelectorAll("a, b, strong, em")).toHaveLength(0);
});

test("stays one paragraph when Enter is pressed", async () => {
  const { area, onChange } = await renderEditor([]);

  await userEvent.click(area);
  await userEvent.keyboard("a{Enter}b{Shift>}{Enter}{/Shift}c");

  expect(onChange).toHaveBeenLastCalledWith([plain("abc")]);
  expect(area.element().querySelectorAll("p")).toHaveLength(1);
});

test("makes selected text bold with Ctrl+B", async () => {
  const { area, onChange } = await renderEditor([plain("a team")]);

  await userEvent.click(area);
  await userEvent.keyboard("{Control>}a{/Control}");
  await userEvent.keyboard("{Control>}b{/Control}");

  expect(onChange).toHaveBeenLastCalledWith([bold("a team")]);
});

test("brings a cleared text back with undo", async () => {
  const { area, onChange } = await renderEditor(startRuns);

  await userEvent.click(area);
  await userEvent.keyboard("{Control>}a{/Control}");
  await userEvent.keyboard("{Delete}");
  expect(onChange).toHaveBeenLastCalledWith([]);
  await userEvent.keyboard("{Control>}z{/Control}");

  expect(onChange).toHaveBeenLastCalledWith(startRuns);
  expect(area.element().textContent).toBe(startText);
});

test("leaves the area with Tab", async () => {
  const { area, onChange, screen } = await renderEditor(startRuns);

  await userEvent.click(area);
  await expect.element(area).toHaveFocus();
  await userEvent.keyboard("{Tab}");

  await expect.element(screen.getByRole("textbox", { name: other })).toHaveFocus();
  expect(onChange).not.toHaveBeenCalled();
});

test("has one editor under StrictMode", async () => {
  const error = vi.spyOn(console, "error");
  const warn = vi.spyOn(console, "warn");
  onTestFinished(() => {
    vi.restoreAllMocks();
  });
  const { area, onChange, screen } = await renderEditor([], (parts) => <StrictMode>{parts}</StrictMode>);

  await userEvent.click(area);
  await userEvent.keyboard("once");

  expect(screen.container.querySelectorAll("[contenteditable]")).toHaveLength(1);
  expect(onChange).toHaveBeenLastCalledWith([plain("once")]);
  expect(onChange).toHaveBeenCalledTimes("once".length);
  expect(error).not.toHaveBeenCalled();
  expect(warn).not.toHaveBeenCalled();
});

test("adds no style element and no style attribute to the page", async () => {
  const elementsBefore = styleElements();
  const attributesBefore = styledElements();
  const { area, screen } = await renderEditor(startRuns);

  await userEvent.click(area);
  await userEvent.keyboard("more{Control>}a{/Control}{Control>}b{/Control}");

  expect(styleElements()).toEqual(elementsBefore);
  expect(styledElements().filter((element) => !attributesBefore.includes(element))).toEqual([]);
  expect(screen.container.querySelectorAll("[style]")).toHaveLength(0);
  expect(getComputedStyle(area.element()).whiteSpace).toBe("break-spaces");
  expect(getComputedStyle(area.element()).overflowWrap).toBe("anywhere");
});
