import { expect, test } from "vitest";
import { render } from "vitest-browser-react";
import { FormattedText } from "./index";
import { boldRun, plainRun } from "./text-run";
import type { TextRun } from "./text-run";

const workAddress = "https://example.test/work";

const workRun: TextRun = { text: "the work", isBold: false, link: workAddress };

/**
 * Shows a text in a box of a fixed width.
 *
 * @param runs - The runs of the text.
 * @param width - The width of the box in pixels.
 * @returns The render result and the element of the text.
 */
const renderText = async (runs: readonly TextRun[], width = 560) => {
  const screen = await render(
    <div style={{ width }}>
      <FormattedText runs={runs} />
    </div>,
  );
  const element = screen.container.querySelector("p");
  if (element === null) {
    throw new Error("The text is not on the page.");
  }
  return { screen, element };
};

const staticImport = /(?:^|[;\n}])\s*(?:import|export)\s*(?:[^"'();]*?\bfrom\s*)?["']([^"']+)["']/g;

/**
 * Reads which modules the browser loads for a file of this folder, as the test server serves them: every import that
 * is not an `import()` call, through all files under `src/`. A package is listed and not read.
 *
 * @param file - The name of the file.
 * @returns The address of every module.
 */
const loadedModulesOf = async (file: string): Promise<readonly string[]> => {
  const waiting = [new URL(`/src/shared/formatted-text/${file}`, window.location.origin).href];
  const found = new Set<string>();
  for (let address = waiting.pop(); address !== undefined; address = waiting.pop()) {
    if (!found.has(address) && new URL(address).pathname.startsWith("/src/")) {
      const code = await (await fetch(address)).text();
      waiting.push(...[...code.matchAll(staticImport)].map(([, path = ""]) => new URL(path, address).href));
    }
    found.add(address);
  }
  return [...found];
};

const editorModules = (modules: readonly string[]): readonly string[] =>
  modules.filter((address) => /tiptap|prosemirror/i.test(address));

test("shows plain runs, bold runs and links in their order", async () => {
  const runs = [plainRun("Led "), boldRun("a team"), plainRun(", see "), workRun, plainRun(".")];
  const { screen, element } = await renderText(runs);

  expect(element.textContent).toBe("Led a team, see the work.");
  expect([...element.children].map(({ tagName, textContent }) => [tagName, textContent])).toEqual([
    ["STRONG", "a team"],
    ["A", "the work"],
  ]);
  await expect.element(screen.getByRole("link", { name: "the work" })).toHaveAttribute("href", workAddress);
});

test("shows a bold link bold and as a link", async () => {
  const { screen } = await renderText([{ ...workRun, isBold: true }]);
  const link = screen.getByRole("link", { name: "the work" });

  await expect.element(link).toHaveAttribute("href", workAddress);
  expect(link.element().querySelector("strong")?.textContent).toBe("the work");
});

test("shows neighbouring runs with one address as one link, with the bold part inside it", async () => {
  const part = (text: string, isBold: boolean, link = workAddress): TextRun => ({ text, isBold, link });
  const runs = [
    part("see the ", false),
    part("whole", true),
    part("", false, "https://example.test/nothing"),
    part(" work", false),
    part(" and", false, "https://example.test/other"),
    plainRun(" "),
    part("more", true),
  ];
  const { screen, element } = await renderText(runs);

  expect([...element.querySelectorAll("a")].map(({ href, innerHTML }) => [href, innerHTML])).toEqual([
    [workAddress, "see the <strong>whole</strong> work"],
    ["https://example.test/other", " and"],
    [workAddress, "<strong>more</strong>"],
  ]);
  await expect.element(screen.getByRole("link", { name: "see the whole work", exact: true })).toBeVisible();
  expect(element.textContent).toBe("see the whole work and more");
});

test("shows neighbouring runs with one address that fails the check as text", async () => {
  const link = "javascript:alert(1)";
  const { element } = await renderText([
    { text: "see ", isBold: false, link },
    { text: "this", isBold: true, link },
  ]);

  expect(element.innerHTML).toBe("see <strong>this</strong>");
});

test("opens a link in a new tab without giving the page to it", async () => {
  const mail: TextRun = { text: "write", isBold: false, link: "mailto:ana@example.test" };
  const { screen } = await renderText([workRun, plainRun(" or "), mail]);

  for (const name of ["the work", "write"]) {
    const link = screen.getByRole("link", { name });
    await expect.element(link).toHaveAttribute("target", "_blank");
    await expect.element(link).toHaveAttribute("rel", "noopener noreferrer");
  }
});

test.each([
  ["a script", "javascript:alert(1)"],
  ["a script in mixed case", "JaVaScRiPt:alert(1)"],
  ["a script with a control character in its scheme", "java\tscript:alert(1)"],
  ["a data address", "data:text/html,<script>alert(1)</script>"],
  ["a leading blank", " https://example.test"],
  ["a user name", "https://ana@example.test"],
  ["no host", "https://"],
  ["no scheme", "example.test"],
  ["an empty address", ""],
])("shows plain text for an address that fails the check: %s", async (_name, link) => {
  const { element } = await renderText([plainRun("See "), { text: "this", isBold: true, link }]);

  expect(element.textContent).toBe("See this");
  expect(element.querySelector("a")).toBeNull();
  expect(element.querySelector("strong")?.textContent).toBe("this");
});

test.each([
  ["HTML", "<b>x</b> <img src=x onerror=alert(1)> &amp;"],
  ["Markdown", "**x** [y](https://example.test) https://example.test"],
  ["a placeholder", "{{name}} $t(format.bold) ${name} %s"],
  ["code", "if (a < b && c > d) { return `x`; }"],
  ["emoji", "👩‍💻 built 🚀"],
  ["right-to-left text", "قاد فريقا من ستة"],
])("shows text that looks like markup, a placeholder or code as it is: %s", async (_name, text) => {
  const { element } = await renderText([plainRun(text)]);

  expect(element.textContent).toBe(text);
  expect(element.children).toHaveLength(0);
});

test("shows nothing for an empty run", async () => {
  const { element } = await renderText([{ ...workRun, text: "" }, plainRun("Led a team")]);

  expect(element.textContent).toBe("Led a team");
  expect(element.children).toHaveLength(0);
});

test("shows right-to-left text in its own direction", async () => {
  const { element } = await renderText([plainRun("قاد فريقا من ستة")]);

  expect(getComputedStyle(element).direction).toBe("rtl");
});

test.each([
  ["plain", plainRun("w".repeat(2000))],
  ["bold", boldRun("w".repeat(2000))],
  ["a link", { ...workRun, text: "w".repeat(2000) }],
])("shows a word of 2,000 characters inside a box of 222 px: %s", async (_name, run) => {
  const { element } = await renderText([run], 222);

  expect(element.textContent).toHaveLength(2000);
  expect(element.getBoundingClientRect().width).toBe(222);
  expect(element.scrollWidth).toBeLessThanOrEqual(222);
});

test("loads no editor code", async () => {
  const modules = await loadedModulesOf("index.ts");

  expect(modules.some((address) => address.includes("/formatted-text.tsx"))).toBe(true);
  expect(editorModules(modules)).toEqual([]);
  expect(editorModules(await loadedModulesOf("bare-editor.tsx"))).not.toEqual([]);
});
