import { expect, test, vi } from "vitest";
import type { Locator } from "vitest/browser";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { BareEditor } from "./bare-editor";
import type { TextRun } from "./text-run";

const label = "What you did";

const ranMark = "pasteRan";

const plain = (text: string): TextRun => ({ text, isBold: false, link: undefined });

const bold = (text: string): TextRun => ({ text, isBold: true, link: undefined });

/**
 * Renders the editor and puts the cursor into it.
 *
 * @param initialRuns - The runs the editor starts with.
 * @returns The text area and the change function it calls.
 */
const renderFocusedEditor = async (initialRuns: readonly TextRun[] = []) => {
  const onChange = vi.fn<(runs: TextRun[]) => void>();
  const screen = await render(
    <>
      <span id="label">{label}</span>
      <BareEditor initialRuns={initialRuns} onChange={onChange} labelId="label" lineIds={undefined} />
    </>,
  );
  const area = screen.getByRole("textbox", { name: label });
  await userEvent.click(area);
  await expect.element(area).toHaveFocus();
  return { area, onChange };
};

/**
 * Pastes into the text area with a paste event, as the browser sends one for a real paste.
 *
 * @param area - The text area.
 * @param contents - The contents of the clipboard, each under its type.
 */
const paste = (area: Locator, contents: Readonly<Record<string, string>>): void => {
  const clipboardData = new DataTransfer();
  for (const [type, content] of Object.entries(contents)) {
    clipboardData.setData(type, content);
  }
  area.element().dispatchEvent(new ClipboardEvent("paste", { clipboardData, bubbles: true, cancelable: true }));
};

/**
 * Gives code a page would use in a pasted script or handler. It marks the page when it runs.
 */
const markingCode = `document.documentElement.dataset.${ranMark}='yes'`;

const waitForLateHandlers = (): Promise<void> =>
  new Promise((resolve) => {
    setTimeout(resolve, 200);
  });

test("joins two pasted paragraphs with a space", async () => {
  const { area, onChange } = await renderFocusedEditor();

  paste(area, { "text/html": "<p>one</p><p>two</p>" });

  expect(onChange).toHaveBeenLastCalledWith([plain("one two")]);
  expect(area.element().querySelectorAll("p")).toHaveLength(1);
});

test.each([
  ["a heading and a list", "<h2>one</h2><ul><li>two</li><li><p>three</p></li></ul>", "one two three"],
  ["an empty paragraph between two others", "<p>one</p><p></p><p>two</p>", "one two"],
  ["a line break", "<p>one<br>two</p>", "one two"],
  ["text with no block around it", "one <span>two</span>", "one two"],
])("makes one line of pasted HTML: %s", async (_name, html, text) => {
  const { area, onChange } = await renderFocusedEditor();

  paste(area, { "text/html": html });

  expect(onChange).toHaveBeenLastCalledWith([plain(text)]);
});

test("joins the lines of a plain text paste with a space", async () => {
  const { area, onChange } = await renderFocusedEditor();

  paste(area, { "text/plain": "one\r\ntwo\n\nthree" });

  expect(onChange).toHaveBeenLastCalledWith([plain("one two three")]);
});

test("keeps bold and an https link of a pasted page", async () => {
  const { area, onChange } = await renderFocusedEditor();

  paste(area, {
    "text/html":
      '<p class="x" style="color:red">Led <b>a team</b> and <i>wrote</i> ' +
      '<a href="https://example.test/work" target="_blank" style="color:red" onclick="x()">the work</a></p>',
    "text/plain": "Led a team and wrote the work",
  });

  expect(onChange).toHaveBeenLastCalledWith([
    plain("Led "),
    bold("a team"),
    plain(" and wrote "),
    { text: "the work", isBold: false, link: "https://example.test/work" },
  ]);
  expect(area.element().querySelector("a")?.getAttributeNames().toSorted()).toEqual(["href", "rel"]);
  expect(area.element().querySelectorAll("i, em, [style], [class='x']")).toHaveLength(0);
});

test("drops a javascript: link and keeps its text", async () => {
  const { area, onChange } = await renderFocusedEditor();

  paste(area, { "text/html": '<p>see <a href="javascript:alert(1)">this page</a></p>' });

  expect(onChange).toHaveBeenLastCalledWith([plain("see this page")]);
  expect(area.element().querySelectorAll("a")).toHaveLength(0);
});

test("drops an image, a script and a handler, and runs nothing", async () => {
  const { area, onChange } = await renderFocusedEditor();

  paste(area, {
    "text/html":
      `<p onclick="${markingCode}">before<img src="data:image/png;base64,x" onerror="${markingCode}">` +
      `<script>${markingCode}</script><svg onload="${markingCode}"></svg>after</p>`,
  });
  await userEvent.click(area);
  await waitForLateHandlers();

  expect(onChange).toHaveBeenLastCalledWith([plain("beforeafter")]);
  expect(area.element().querySelectorAll("script, svg, img[src], [onclick], [onerror]")).toHaveLength(0);
  expect(document.documentElement.dataset[ranMark]).toBeUndefined();
});

test("keeps markup signs of a plain text paste as text", async () => {
  const text = "<b>x</b> **y** https://example.test";
  const { area, onChange } = await renderFocusedEditor();

  paste(area, { "text/plain": text });

  expect(onChange).toHaveBeenLastCalledWith([plain(text)]);
  expect(area.element().querySelectorAll("a, b, strong")).toHaveLength(0);
});

test("replaces the selected text with the pasted one", async () => {
  const { area, onChange } = await renderFocusedEditor([plain("old text")]);

  await userEvent.keyboard("{Control>}a{/Control}");
  paste(area, { "text/html": "<p>new</p><p>text</p>" });

  expect(onChange).toHaveBeenLastCalledWith([plain("new text")]);
});
