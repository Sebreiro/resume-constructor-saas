import { expect, test, vi } from "vitest";
import type { Locator } from "vitest/browser";
import { userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { BareEditor } from "./bare-editor";
import type { BareEditorProps } from "./bare-editor";
import { boldRun, plainRun } from "./text-run";

const ranMark = "pasteRan";

/**
 * Writes a table without any white space between its tags, as many programs put one on the clipboard.
 *
 * @param rows - The cells of each row.
 * @returns The HTML.
 */
const table = (...rows: readonly string[]): string =>
  `<table><tbody>${rows.map((cells) => `<tr>${cells}</tr>`).join("")}</tbody></table>`;

/**
 * Renders the editor and puts the cursor into it.
 *
 * @param initialText - The plain text the editor starts with.
 * @returns The text area and the change function it calls.
 */
const renderFocusedEditor = async (initialText = "") => {
  const onChange = vi.fn<BareEditorProps["onChange"]>();
  const screen = await render(
    <>
      <span id="label">Pasted text</span>
      <BareEditor
        initialRuns={[plainRun(initialText)]}
        onChange={onChange}
        labelId="label"
        lineIds={undefined}
        isRequired
      />
    </>,
  );
  const area = screen.getByRole("textbox", { name: "Pasted text" });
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

  expect(onChange).toHaveBeenLastCalledWith([plainRun("one two")]);
  expect(area.element().querySelectorAll("p")).toHaveLength(1);
});

test.each([
  ["a heading and a list", "<h2>one</h2><ul><li>two</li><li><p>three</p></li></ul>", "one two three"],
  ["an empty paragraph between two others", "<p>one</p><p></p><p>two</p>", "one two"],
  ["a line break", "<p>one<br>two</p>", "one two"],
  ["text with no block around it", "one <span>two</span>", "one two"],
  ["the cells of a table", table("<td>one</td><td>two</td>", "<td>three</td>"), "one two three"],
  [
    "the heading cells of a table",
    table("<th>one</th><th>two</th>", "<td>three</td><td>four</td>"),
    "one two three four",
  ],
  [
    "a table with blanks and line breaks between its tags",
    "<table>\n  <tbody>\n    <tr>\n      <td>\n one </td>\n      <td>two</td>\n    </tr>\n" +
      "    <tr>\n      <td>three</td>\n    </tr>\n  </tbody>\n</table>\n",
    "one two three",
  ],
  [
    "a table with empty cells",
    table("<td></td><td>one</td><td> </td><td><br></td>", "<td>two</td><td></td>"),
    "one two",
  ],
  ["paragraphs in the cells of a table", table("<td><p>one</p><p>two</p></td><td><p>three</p></td>"), "one two three"],
  ["a list in a cell", table("<td><ul><li>one</li><li>two</li></ul></td><td>three</td>"), "one two three"],
  [
    "a list after a text in a cell",
    table("<td>zero<ul><li>one</li><li><p>two</p></li></ul>after</td><td>three</td>"),
    "zero one two after three",
  ],
  [
    "a table between two paragraphs",
    `<p>one</p>${table("<td>two</td><td>three</td>")}<p>four</p>`,
    "one two three four",
  ],
  ["two terms with one meaning", "<dl><dt>one</dt><dt>two</dt><dd>three</dd></dl>", "one two three"],
  ["a list of terms", "<dl><dt>one</dt><dd>two</dd><dt>three</dt><dd>four</dd></dl>", "one two three four"],
])("makes one line of pasted HTML: %s", async (_name, html, text) => {
  const { area, onChange } = await renderFocusedEditor();

  paste(area, { "text/html": html });

  expect(onChange).toHaveBeenLastCalledWith([plainRun(text)]);
});

test("keeps a bold word and a link in a cell, and puts a plain blank between the cells", async () => {
  const { area, onChange } = await renderFocusedEditor();

  paste(area, {
    "text/html": table('<td><b>Acme</b></td><td><a href="https://example.test/work">the work</a></td><td>2019</td>'),
  });

  expect(onChange).toHaveBeenLastCalledWith([
    boldRun("Acme"),
    plainRun(" "),
    { text: "the work", isBold: false, link: "https://example.test/work" },
    plainRun(" 2019"),
  ]);
  expect(area.element().querySelectorAll("p")).toHaveLength(1);
});

test("joins the lines of a plain text paste with a space", async () => {
  const { area, onChange } = await renderFocusedEditor();

  paste(area, { "text/plain": "one\r\ntwo\n\nthree" });

  expect(onChange).toHaveBeenLastCalledWith([plainRun("one two three")]);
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
    plainRun("Led "),
    boldRun("a team"),
    plainRun(" and wrote "),
    { text: "the work", isBold: false, link: "https://example.test/work" },
  ]);
  expect(area.element().querySelector("a")?.getAttributeNames().toSorted()).toEqual(["href", "rel"]);
  expect(area.element().querySelectorAll("i, em, [style], [class='x']")).toHaveLength(0);
});

test("drops a javascript: link and keeps its text", async () => {
  const { area, onChange } = await renderFocusedEditor();

  paste(area, { "text/html": '<p>see <a href="javascript:alert(1)">this page</a></p>' });

  expect(onChange).toHaveBeenLastCalledWith([plainRun("see this page")]);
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

  expect(onChange).toHaveBeenLastCalledWith([plainRun("beforeafter")]);
  expect(area.element().querySelectorAll("script, svg, img[src], [onclick], [onerror]")).toHaveLength(0);
  expect(document.documentElement.dataset[ranMark]).toBeUndefined();
});

test("keeps markup signs of a plain text paste as text", async () => {
  const text = "<b>x</b> **y** https://example.test";
  const { area, onChange } = await renderFocusedEditor();

  paste(area, { "text/plain": text });

  expect(onChange).toHaveBeenLastCalledWith([plainRun(text)]);
  expect(area.element().querySelectorAll("a, b, strong")).toHaveLength(0);
});

test("replaces the selected text with the pasted one", async () => {
  const { area, onChange } = await renderFocusedEditor("old text");

  await userEvent.keyboard("{Control>}a{/Control}");
  paste(area, { "text/html": "<p>new</p><p>text</p>" });

  expect(onChange).toHaveBeenLastCalledWith([plainRun("new text")]);
});
