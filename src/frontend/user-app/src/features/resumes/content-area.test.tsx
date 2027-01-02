import { expect, onTestFinished, test } from "vitest";
import { page, userEvent } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider } from "@/shared/i18n";
import type { ResolvedResume, ResolvedSection } from "@/shared/resume";
import { fullResolvedResume } from "@/shared/testing";
import { ContentArea } from "./content-area";

const wide = { width: 1280, height: 600 };

const { head, sections } = fullResolvedResume;

const showWindow = async ({ width, height }: typeof wide): Promise<void> => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(width, height);
};

/**
 * The region on a page that scrolls: with room above it, as the title and the links of a page take it, and much under
 * it, as a long list beside it makes it.
 */
const TestPage = ({ resume }: { readonly resume: ResolvedResume }) => (
  <div>
    <div style={{ height: 300 }} />
    <ContentArea resume={resume} />
    <div style={{ height: 1500 }} />
  </div>
);

/**
 * Renders the region and gives its scrolled area, and a function that hands it another value.
 */
const renderArea = async (resume: ResolvedResume) => {
  const { rerender } = await render(<TestPage resume={resume} />, { wrapper: I18nProvider });
  const region = page.getByRole("region", { name: "Content", exact: true });
  await expect.element(region).toBeVisible();
  const area = region.element().lastElementChild ?? region.element();

  return { area, show: (next: ResolvedResume) => rerender(<TestPage resume={next} />) };
};

const withKind = (kind: ResolvedSection["kind"], items: (stored: readonly unknown[]) => readonly unknown[]) => ({
  ...fullResolvedResume,
  sections: sections.map((section) =>
    section.kind === kind ? ({ ...section, items: items(section.items) } as ResolvedSection) : section,
  ),
});

const withoutKiteLog = withKind("Projects", (items) => items.slice(0, 1));

const withoutPrizes: ResolvedResume = { ...fullResolvedResume, sections: sections.slice(0, -1) };

const withoutPhone: ResolvedResume = { ...fullResolvedResume, head: { ...head, contacts: head.contacts.slice(1) } };

/**
 * Tells how far a text stands over the upper edge of the area and under its lower one, in pixels. Neither is above
 * zero when all of it is in sight.
 */
const hiddenOf = (area: Element, text: string) => {
  const line = page.getByText(text, { exact: true }).element().getBoundingClientRect();
  const edges = area.getBoundingClientRect();
  return { above: edges.top - line.top, below: line.bottom - edges.bottom };
};

const expectInSight = (area: Element, text: string): void => {
  const { above, below } = hiddenOf(area, text);
  expect(above).toBeLessThanOrEqual(0);
  expect(below).toBeLessThanOrEqual(0);
};

test("an item that is added near the end comes into sight, and the page does not move", async () => {
  await showWindow(wide);
  const { area, show } = await renderArea(withoutKiteLog);
  window.scrollTo(0, 100);
  expect(hiddenOf(area, "Open tide tables").below).toBeGreaterThan(0);

  await show(fullResolvedResume);

  expectInSight(area, "Kite log");
  expect(hiddenOf(area, "Kite log").below).toBeGreaterThan(-4);
  expect(window.scrollY).toBe(100);
});

test("a section that is added at the end comes into sight with its heading and its first item", async () => {
  await showWindow(wide);
  const { area, show } = await renderArea(withoutPrizes);

  await show(fullResolvedResume);

  expectInSight(area, "Prizes");
  expectInSight(area, "Lantern prize");
  expect(window.scrollY).toBe(0);
});

test("a change above what is in sight is brought to the upper edge", async () => {
  await showWindow(wide);
  const { area, show } = await renderArea(withoutPhone);
  area.scrollTop = area.scrollHeight;
  expect(area.scrollTop).toBeGreaterThan(500);

  await show(fullResolvedResume);

  expectInSight(area, "Phone");
  expect(hiddenOf(area, "Phone").above).toBeGreaterThan(-8);
  expect(window.scrollY).toBe(0);
});

test("a change that is in sight already scrolls nothing", async () => {
  await showWindow(wide);
  const { area, show } = await renderArea(withoutPhone);
  area.scrollTop = 20;

  await show(fullResolvedResume);

  expectInSight(area, "Phone");
  expect(area.scrollTop).toBe(20);
});

test("a text that is higher than the area is shown from its beginning", async () => {
  await showWindow(wide);
  const { area, show } = await renderArea(fullResolvedResume);
  const long = { id: "long", title: "Long list", runs: [{ text: "word ".repeat(8000), bold: false }] };

  await show({
    ...fullResolvedResume,
    sections: [...sections, { kind: "Own", id: "own", title: "Notes", items: [long] }],
  });

  expect(area.scrollTop).toBeGreaterThan(500);
  expectInSight(area, "Notes");
  expect(hiddenOf(area, "Notes").above).toBeGreaterThan(-2);
});

test("after the value has no item any more the head is in sight", async () => {
  await showWindow(wide);
  const { area, show } = await renderArea(fullResolvedResume);
  area.scrollTop = area.scrollHeight;

  await show({ format: 1, head: { name: "Ines Halloran", contacts: [] }, sections: [] });

  expectInSight(area, "Ines Halloran");
  expectInSight(area, "Nothing is shown yet. Tick an item to see it here.");
});

test("below 960 pixels the area has no scroll of its own, and nothing scrolls", async () => {
  await showWindow({ width: 959, height: 600 });
  const { area, show } = await renderArea(withoutKiteLog);
  window.scrollTo(0, 100);

  await show(fullResolvedResume);

  expect(area.scrollHeight).toBe(area.clientHeight);
  expect(area.scrollTop).toBe(0);
  expect(window.scrollY).toBe(100);
  expect(area.hasAttribute("tabindex")).toBe(false);
  await expect.element(page.getByRole("group")).not.toBeInTheDocument();
});

test("the area takes focus with Tab, is named Content and scrolls with the keyboard", async () => {
  await showWindow(wide);
  const { area } = await renderArea(fullResolvedResume);

  await userEvent.tab();

  const group = page.getByRole("group", { name: "Content", exact: true });
  await expect.element(group).toHaveFocus();
  expect(group.element()).toBe(area);
  const { scrollY } = window;
  await userEvent.keyboard("{End}");
  await expect.poll(() => area.scrollTop).toBeGreaterThan(0);
  expect(window.scrollY).toBe(scrollY);
});

test("the area becomes a stop of Tab when the window gets wide, and is none when it gets narrow", async () => {
  await showWindow({ width: 959, height: 600 });
  const { area } = await renderArea(fullResolvedResume);

  await page.viewport(960, 600);
  await expect.poll(() => area.getAttribute("tabindex")).toBe("0");

  await page.viewport(959, 600);
  await expect.poll(() => area.getAttribute("tabindex")).toBeNull();
});

test.for([
  ["no bar", undefined, 0],
  ["a bar", "80px", 80],
] as const)(
  "with %s the region stays 16 pixels under it and ends 16 pixels over the end of the window",
  async ([, height, heightPx]) => {
    const root = document.documentElement.style;
    onTestFinished(() => void root.removeProperty("--bar-height"));
    root.setProperty("--bar-height", height ?? null);
    await showWindow(wide);
    const { area } = await renderArea(fullResolvedResume);

    window.scrollTo(0, 320);

    const heading = page.getByRole("heading", { name: "Content", exact: true }).element().getBoundingClientRect();
    expect(heading.top).toBe(heightPx + 16);
    expect(area.getBoundingClientRect().bottom).toBe(wide.height - 16);
  },
);

test("the heading is where the address of the content leads, and no stop of Tab", async () => {
  await renderArea(fullResolvedResume);

  const region = document.getElementById("content");
  const heading = document.getElementById(region?.getAttribute("aria-labelledby") ?? "");
  heading?.focus();

  await expect.element(page.getByRole("heading", { name: "Content", level: 2, exact: true })).toHaveFocus();
  expect(heading?.tabIndex).toBe(-1);
});

test.for([320, 960])("at %d pixels a name and an address of 200 characters cause no sideways scroll", async (width) => {
  await showWindow({ width, height: 600 });
  const long = "W".repeat(200);
  const address = `https://example.test/${"a".repeat(179)}`;
  const { area } = await renderArea({
    format: 1,
    head: { name: long, location: long, contacts: [{ id: "contact", type: "Other", label: long, value: address }] },
    sections: [
      { kind: "Own", id: "own", title: long, items: [{ id: "item", title: long, subtitle: long }] },
      { kind: "Skills", items: [{ id: "group", name: long, skills: [{ id: "skill", name: long }] }] },
      { kind: "Projects", items: [{ id: "project", name: long, link: address }] },
    ],
  });

  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width);
  expect(area.scrollWidth).toBe(area.clientWidth);
});

test("an item that is the same object is not drawn again", async () => {
  let readCount = 0;
  const counted = {
    id: "counted",
    get name() {
      readCount += 1;
      return "Kite log";
    },
  };
  const showing = (...others: readonly { readonly id: string; readonly name: string }[]): ResolvedResume => ({
    format: 1,
    head: { contacts: [] },
    sections: [{ kind: "Projects", items: [counted, ...others] }],
  });
  const { show } = await renderArea(showing());
  const readBefore = readCount;

  await show(showing({ id: "other", name: "Tide log" }));

  await expect.element(page.getByText("Tide log", { exact: true })).toBeVisible();
  expect(readCount).toBe(readBefore);
});
