import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider } from "@/shared/i18n";
import { DatedTextLines } from "./stored-lines";
import type { StoredDatedText } from "./stored-lines";
import { StoredLink } from "./stored-link";

const runs = [
  { text: "Graduated with ", bold: false },
  { text: "honours", bold: true },
];

const linesOf = async (item: StoredDatedText, between?: string) => {
  const line = between === undefined ? undefined : <p style={{ margin: 0 }}>{between}</p>;
  const { container } = await render(<DatedTextLines item={item}>{line}</DatedTextLines>, { wrapper: I18nProvider });
  return Array.from(container.querySelectorAll("p"), ({ textContent }) => textContent);
};

test.for([
  ["nothing", {}, []],
  ["null for everything", { start: null, end: null, runs: null }, []],
  ["an empty text", { end: "2016-06", runs: [] }, ["June 2016"]],
  ["a start alone", { start: "2021" }, ["2021 – present"]],
  ["a text alone", { runs }, ["Graduated with honours"]],
] as const)("the lines of a stored item with %s", async ([, item, expected]) => {
  expect(await linesOf(item)).toEqual(expected);
});

test("the lines of a kind stand between the dates and the text", async () => {
  const lines = await linesOf({ start: "2012", end: "2016-06", runs }, "Lisbon");

  expect(lines).toEqual(["2012 – June 2016", "Lisbon", "Graduated with honours"]);
  await expect.element(page.getByText("honours", { exact: true })).toHaveStyle({ fontWeight: "700" });
  const [between, text] = page.getByRole("paragraph").elements().slice(1);
  const gapPx = Number(text?.getBoundingClientRect().top) - Number(between?.getBoundingClientRect().bottom);
  expect(Math.round(gapPx)).toBe(8);
});

test.for(["https://example.test/work", "http://example.test"])(
  "a stored %s is a link in a new tab",
  async (address) => {
    await render(<StoredLink address={address} />);

    const link = page.getByRole("link", { name: address, exact: true });
    await expect.element(link).toHaveAttribute("href", address);
    await expect.element(link).toHaveAttribute("target", "_blank");
    await expect.element(link).toHaveAttribute("rel", "noopener noreferrer");
  },
);

test.for([
  "javascript:alert(1)",
  "JaVaScRiPt:alert(1)",
  "data:text/html,hello",
  "ftp://example.test",
  "mailto:ada@example.test",
  "example.test",
  "https://ada@example.test",
])("a stored %s is plain text and never a link", async (address) => {
  const { container } = await render(<StoredLink address={address} />);

  expect(container.textContent).toBe(address);
  expect(container.querySelector("a, [href]")).toBeNull();
});
