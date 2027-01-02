import { useState } from "react";
import { beforeEach, expect, onTestFinished, test, vi } from "vitest";
import { page, userEvent } from "vitest/browser";
import type { Locator } from "vitest/browser";
import { setLanguage } from "@/shared/i18n";
import type { Language } from "@/shared/i18n";
import { applyChange, changesOf, choicesOf, resolveResume } from "@/shared/resume";
import type { LibraryInput, ResumeInput, ResumePress } from "@/shared/resume";
import {
  fullResume,
  libraryItems,
  libraryOf,
  pressByKey,
  renderScreen,
  resumeLibrary,
  resumeOf,
  ticked,
} from "@/shared/testing";
import { CheckboxField } from "@/shared/ui";
import { ChoicesPart } from "./choices-part";
import { ContentArea } from "./content-area";

vi.mock("@/shared/ui", { spy: true });

interface TestPageProps {
  readonly library: LibraryInput;
  readonly stored: ResumeInput;
}

/**
 * The composer with nothing around it: it keeps the resume, applies what a press changes, and shows what the resolver
 * makes of it beside the choices.
 */
const TestPage = ({ library, stored }: TestPageProps) => {
  const [resume, setResume] = useState(stored);
  const resolved = resolveResume(library, resume);

  return (
    <>
      <ChoicesPart
        choices={choicesOf(library, resume)}
        person={resolved.head}
        sectionLinks={<nav aria-label="Links" />}
        onPress={(press: ResumePress) => {
          setResume((now) => changesOf(library, now, press).reduce(applyChange, now));
        }}
      />
      <ContentArea resume={resolved} />
    </>
  );
};

const region = page.getByRole("region", { name: /^(?:Choose items|Elige elementos)$/u });

const content = page.getByRole("region", { name: "Content", exact: true });

const box = (name: string): Locator => region.getByRole("checkbox", { name, exact: true });

/**
 * Opens the choices of a library for a resume, those of the shared fixture when none is given.
 */
const openChoices = async (library: LibraryInput = resumeLibrary, stored: ResumeInput = fullResume) => {
  await renderScreen(<TestPage library={library} stored={stored} />, { path: "/resumes/one" });
  await expect.element(region).toBeVisible();
};

const spaced = (text: string | null | undefined): string => (text ?? "").replaceAll(/\s+/gu, " ").trim();

/**
 * Gives every heading, sentence and box of the choices in the order of the page, without what is said beside a box.
 * A box stands with its state and with everything its label shows.
 */
const readChoices = (): readonly string[] =>
  Array.from(region.element().querySelectorAll("h2, h3:not(label h3), p:not([id]), input"), (element) =>
    element instanceof HTMLInputElement
      ? `[${element.checked ? "x" : " "}] ${spaced(element.labels?.[0]?.textContent)}`
      : `${element.tagName.toLowerCase()} ${spaced(element.textContent)}`,
  );

/**
 * What the choices of the shared fixture say: its headings, its sentences, and its boxes with their states.
 */
const fullChoices = [
  "h2 Choose items",
  "p 1 item is new since this resume was made. It is shown only when you tick it.",
  "h3 Name and contacts",
  "p Your name and your location always stand at the top. A contact is shown only when you tick it.",
  "p Ines Halloran",
  "p Ghent",
  "[x] Phone +44 1632 960123",
  "[x] E-mail ines@example.test",
  "[x] Talks https://talks.example.test/ines",
  "[x] LinkedIn https://people.example.test/ines",
  "[ ] GitHub https://code.example.test/ines",
  "[ ] Website https://ines.example.test",
  "h3 Work experience",
  "[x] Example Harbour Systems Planning software for ports",
  "[x] Lead engineer March 2021 – present, Ghent",
  "[x] Led a team of four.",
  "[x] Cut the waiting time of ships by a third, as the tide report shows.",
  "[ ] Moved the berth plan to a new service.",
  "[x] Engineer September 2018 – February 2021",
  "[ ] Kept the build green.",
  "[x] Example Lantern Works Junior developer, 2015 – August 2018",
  "[x] Junior developer 2015 – August 2018, Bruges",
  "[x] Wrote the stock list.",
  "[x] Example Corner Bakery Weekend help, April 2012 – June 2013",
  "[ ] Weekend help April 2012 – June 2013",
  "[x] Opened the shop at five.",
  "h3 Summaries",
  "[x] For platform teams Builds systems that keep running when a harbour is at its busiest.",
  "[x] Writes short documents that people finish reading.",
  "[ ] For small firms Does a little of everything.",
  "[x] Volunteering",
  "[x] Repair evenings Example Hall, April 2018 – 2019 Mended forty lamps.",
  "[x] Beach clean-up",
  "h3 Skills",
  "[x] Tools",
  "[x] TypeScript",
  "[ ] Fortran",
  "[x] PostgreSQL",
  "[x] Ways of working",
  "[x] Pair programming",
  "[ ] Crafts",
  "[x] Bookbinding",
  "h3 Education",
  "[x] Master of Applied Computing Example University, 2013 – June 2015, Leuven Thesis on tide tables.",
  "[x] Evening course in bookkeeping Example Night School",
  "[x] Reading",
  "[ ] Sea stories",
  "h3 Languages",
  "[x] Dutch Native",
  "[x] English Advanced (C1)",
  "[ ] Danish Elementary (A2)",
  "h3 Certifications",
  "[x] Certified Port Planner Example Harbour Board, Issued May 2022, Valid until May 2027, " +
    "https://board.example.test/check/4711",
  "[x] First aid",
  "h3 Projects",
  "[x] Open tide tables May 2019 – 2020, https://tides.example.test Tides of forty ports in one file.",
  "[x] Kite log",
  "[x] Prizes",
  "[x] Lantern prize 2017 – present",
  "p Everything you can tick comes from your library. Add or change an item there.",
  "p Edit your library",
];

beforeEach(() => {
  vi.mocked(CheckboxField).mockClear();
});

test("the choices of the full resume stand in its order, each with everything its kind says", async () => {
  await openChoices();

  expect(readChoices()).toEqual(fullChoices);
  expect(region.element().querySelectorAll("label a, label button, label b, label strong")).toHaveLength(0);
});

test("in Spanish the words of the page are Spanish and the texts of the user stay", async () => {
  await setLanguage("es");

  await openChoices();

  expect(readChoices().slice(0, 8)).toEqual([
    "h2 Elige elementos",
    "p 1 elemento es nuevo desde que creaste este currículum. Solo se muestra si lo marcas.",
    "h3 Nombre y contactos",
    "p Tu nombre y tu ubicación siempre van al principio. Un contacto solo se muestra si lo marcas.",
    "p Ines Halloran",
    "p Ghent",
    "[x] Teléfono +44 1632 960123",
    "[x] Correo electrónico ines@example.test",
  ]);
  expect(readChoices()).toHaveLength(fullChoices.length);
});

test("a box is named by all its label shows, and a section by its heading or by the box of its title", async () => {
  await openChoices();

  await expect.element(box("Lead engineer March 2021 – present, Ghent")).toBeChecked();
  const headings = region
    .getByRole("heading", { level: 3 })
    .elements()
    .map(({ textContent }) => textContent);
  const sections = region.getByRole("region");
  expect(headings).toHaveLength(11);
  for (const [at, name] of headings.entries()) {
    await expect.element(sections.nth(at)).toHaveAccessibleName(name);
  }
  expect(
    sections
      .elements()
      .map(({ id }) => id)
      .slice(0, 4),
  ).toEqual(["contacts", "experience", "summaries", `section-${resumeLibrary.customSections[0]?.id ?? ""}`]);
});

test("the list under an item stands in the entry of that item and has its name", async () => {
  await openChoices();

  const bullets = region.getByRole("list", { name: "Lead engineer", exact: true });
  await expect.element(bullets.getByRole("checkbox", { name: "Led a team of four.", exact: true })).toBeVisible();
  const roles = region.getByRole("list", { name: "Example Harbour Systems", exact: true });
  expect(roles.element().contains(bullets.element())).toBe(true);
  expect(roles.element().closest("li")?.querySelector("input")).toBe(
    box("Example Harbour Systems Planning software for ports").element(),
  );
});

test.for([
  { way: "a press on the box", press: (choice: Locator) => choice.click() },
  { way: "a press on the label", press: () => region.getByText("Moved the berth plan to a new service.").click() },
  {
    way: "the Space key",
    press: async (choice: Locator) => {
      choice.element().focus();
      await userEvent.keyboard(" ");
    },
  },
])("$way ticks an item and puts it into the resume, and the next one takes it out", async ({ press }) => {
  await openChoices();
  const choice = box("Moved the berth plan to a new service.");
  const shown = content.getByText("Moved the berth plan to a new service.");
  expect(shown.elements()).toHaveLength(0);

  await press(choice);

  await expect.element(choice).toBeChecked();
  await expect.element(shown).toBeVisible();
  await press(choice);
  await expect.element(choice).not.toBeChecked();
  expect(shown.elements()).toHaveLength(0);
});

test("the title of an own section ticks its box", async () => {
  await openChoices();

  await region.getByRole("heading", { name: "Prizes", exact: true }).click();

  await expect.element(box("Prizes")).not.toBeChecked();
  expect(content.getByText("Lantern prize").elements()).toHaveLength(0);
});

test("an empty library has a sentence and a link in the place of every section", async () => {
  await openChoices(libraryOf({ profile: { fullName: "Iris Falk" } }), resumeOf());

  expect(readChoices()).toEqual([
    "h2 Choose items",
    "p Your library has nothing to tick yet. Enter your experience there first.",
    "p Edit your library",
  ]);
  expect(region.getByRole("navigation").elements()).toHaveLength(0);
  await region.getByRole("link", { name: "Edit your library", exact: true }).click();
  await expect.element(page.getByText("/library", { exact: true })).toBeVisible();
});

test("a library without a name says so, and an item without anything under it has no list", async () => {
  const { job, ownSection } = libraryItems();

  await openChoices(libraryOf({ jobs: [job("j")], customSections: [ownSection("s")] }), resumeOf());

  expect(readChoices()).toEqual([
    "h2 Choose items",
    "h3 Name and contacts",
    "p Your name and your location always stand at the top. A contact is shown only when you tick it.",
    "p No name yet. Enter it in your library.",
    "h3 Work experience",
    "[ ] The j",
    "[ ] The s",
    "p Everything you can tick comes from your library. Add or change an item there.",
    "p Edit your library",
  ]);
  expect(region.getByRole("list").elements()).toHaveLength(1);
});

test("a tick draws the row of its item again and no other one", async () => {
  await openChoices();
  const fortran = box("Fortran");
  expect(vi.mocked(CheckboxField).mock.calls.length).toBeGreaterThan(40);
  vi.mocked(CheckboxField).mockClear();

  await fortran.click();

  await expect.element(content.getByText("Fortran")).toBeVisible();
  expect(vi.mocked(CheckboxField).mock.calls.map(([{ id }]) => id)).toEqual([fortran.element().id]);
});

/**
 * A library with a resume in which every reason keeps a ticked item out. Each item is called by the reason of it.
 */
const withReasons = (): readonly [LibraryInput, ResumeInput] => {
  const { job, role, bullet, skillGroup, skill, ownSection, ownItem } = libraryItems();
  const library = libraryOf({
    jobs: [job("open job", role("job")), job("needsRole", role("open role", bullet("role")))],
    skillGroups: [skillGroup("open group", skill("group")), skillGroup("needsSkill", skill("s")), skillGroup("empty")],
    customSections: [ownSection("open section", ownItem("section")), ownSection("needsItem", ownItem("i"))],
  });
  return [library, resumeOf(ticked(...Object.keys(reasonSentences)))];
};

const reasonSentences = {
  job: "Not shown: tick its job too.",
  role: "Not shown: tick its role too.",
  group: "Not shown: tick its group too.",
  section: "Not shown: tick its section too.",
  needsRole: "Not shown: tick a role under it.",
  needsSkill: "Not shown: tick a skill under it.",
  needsItem: "Not shown: tick an item under it.",
  empty: "Not shown: there is nothing in it.",
};

const button = (name: string): Locator => region.getByRole("button", { name, exact: true });

const buttonNames = (): readonly string[] =>
  region
    .getByRole("button")
    .elements()
    .map((element) => element.getAttribute("aria-label") ?? "");

/**
 * Gives the values of the contacts in the order of the choices.
 */
const contactOrder = (): readonly string[] =>
  readChoices().flatMap((line) => /^\[.\] (?:Phone|E-mail|Talks|LinkedIn|GitHub|Website)/u.exec(line)?.[0] ?? []);

test("a ticked item that is not shown says why beside its box, and its box is described by it", async () => {
  await openChoices(...withReasons());

  const described = Array.from(region.element().querySelectorAll("input"), (input) => [
    spaced(input.labels?.[0]?.querySelector("[dir]")?.textContent),
    spaced(document.getElementById(input.getAttribute("aria-describedby") ?? "")?.textContent),
  ]).filter(([, sentence]) => sentence !== "");
  expect(Object.fromEntries(described)).toEqual(
    Object.fromEntries(Object.entries(reasonSentences).map(([reason, sentence]) => [`The ${reason}`, sentence])),
  );
  await expect.element(box("The empty")).toHaveAccessibleDescription(reasonSentences.empty);
  expect(buttonNames()).toEqual([]);
  expect(page.getByRole("alert").elements()).toHaveLength(0);
  const color = getComputedStyle(region.getByText(reasonSentences.empty).element()).color;
  expect(color).toBe("rgb(85, 93, 104)");
});

test("only a shown item beside another shown one has move buttons, and at an end one is unavailable", async () => {
  await openChoices();

  expect(buttonNames().filter((name) => /(?:Phone|LinkedIn|GitHub|Junior|Lantern prize|waiting)/u.test(name))).toEqual([
    "Move up Phone +44 1632 960123",
    "Move down Phone +44 1632 960123",
    "Move up LinkedIn https://people.example.test/ines",
    "Move down LinkedIn https://people.example.test/ines",
    "Move up Cut the waiting time of ships by a third, as the tide report…",
    "Move down Cut the waiting time of ships by a third, as the tide report…",
  ]);
  await expect.element(button("Move up Phone +44 1632 960123")).toHaveAttribute("aria-disabled", "true");
  await expect.element(button("Move down Phone +44 1632 960123")).not.toHaveAttribute("aria-disabled", "true");
  await expect
    .element(button("Move down LinkedIn https://people.example.test/ines"))
    .toHaveAttribute("aria-disabled", "true");
});

test("a move goes past the next shown item, and a button at the end keeps focus and does no more", async () => {
  await openChoices();
  const moveDown = button("Move down TypeScript");

  await pressByKey(moveDown);

  await expect.element(moveDown).toHaveAttribute("aria-disabled", "true");
  await expect.element(moveDown).toHaveFocus();
  const moved = ["[ ] Fortran", "[x] PostgreSQL", "[x] TypeScript"];
  expect(readChoices().slice(35, 38)).toEqual(moved);
  await userEvent.keyboard("{Enter}");
  await expect.element(moveDown).toHaveFocus();
  expect(readChoices().slice(35, 38)).toEqual(moved);
});

test("a key that is held down moves once", async () => {
  await openChoices();
  const moveDown = button("Move down Phone +44 1632 960123");
  moveDown.element().focus();

  await userEvent.keyboard("{Enter>3/}");

  await expect.element(moveDown).toHaveFocus();
  expect(contactOrder().slice(0, 4)).toEqual(["[x] E-mail", "[x] Phone", "[x] Talks", "[x] LinkedIn"]);
});

test("a section is moved from its heading row, past an own one and past a fixed one", async () => {
  await openChoices();
  const sectionOrder = (): readonly (string | null)[] =>
    region
      .getByRole("heading", { level: 3 })
      .elements()
      .slice(1, 4)
      .map(({ textContent }) => textContent);
  const moveDown = button("Move down Summaries");
  const heading = region.getByRole("heading", { name: "Summaries", exact: true });
  const topOf = (locator: Locator): number => locator.element().getBoundingClientRect().top;
  await page.viewport(1000, 800);
  onTestFinished(() => page.viewport(414, 896));
  expect(Math.abs(topOf(moveDown) - topOf(heading))).toBeLessThan(1);

  await pressByKey(moveDown);

  await expect.poll(sectionOrder).toEqual(["Work experience", "Volunteering", "Summaries"]);
  await expect.element(moveDown).toHaveFocus();
  await pressByKey(button("Move up Volunteering"));
  await expect.poll(sectionOrder).toEqual(["Volunteering", "Work experience", "Summaries"]);
  await expect.element(button("Move up Volunteering")).toHaveAttribute("aria-disabled", "true");
  expect(buttonNames().filter((name) => name.endsWith(" Reading"))).toEqual([]);
});

test("a new item has the mark as the description of its box, and is left out with focus on the box", async () => {
  await openChoices();
  const text = "Moved the berth plan to a new service.";
  await expect.element(box(text)).toHaveAccessibleDescription("New");

  await pressByKey(button(`Leave out ${text}`));

  await expect.element(box(text)).toHaveFocus();
  await expect.element(box(text)).not.toHaveAccessibleDescription();
  await expect.element(box(text)).not.toBeChecked();
  expect(region.getByText("New", { exact: true }).elements()).toHaveLength(0);
  expect(buttonNames().filter((name) => name.startsWith("Leave out"))).toEqual([]);
});

test("a new own section has the mark and its button in its heading row", async () => {
  const { ownSection } = libraryItems("2027-02-01T00:00:00+00:00");
  await openChoices(libraryOf({ customSections: [ownSection("s")] }), resumeOf());
  await expect.element(box("The s")).toHaveAccessibleDescription("New");

  await button("Leave out The s").click();

  await expect.element(box("The s")).not.toHaveAccessibleDescription();
  await box("The s").click();
  await expect.element(box("The s")).toHaveAccessibleDescription(reasonSentences.empty);
});

test("the line on new items follows a tick, and says when none is left", async () => {
  await openChoices();
  await expect.element(region.getByText(/^1 item is new since/u)).toBeVisible();

  await box("Moved the berth plan to a new service.").click();

  await expect.element(region.getByText("No new items are left.", { exact: true })).toBeVisible();
});

/**
 * Shows the choices in a window of a width, with the room that every page of the app has at both sides.
 */
const openInWindow = async (width: number, language: Language, ...given: Parameters<typeof openChoices>) => {
  onTestFinished(async () => {
    document.body.style.padding = "";
    await page.viewport(414, 896);
  });
  await page.viewport(width, 800);
  await setLanguage(language);
  document.body.style.padding = "16px 24px";
  await openChoices(...given);
};

const windows = [320, 599, 600, 1000].flatMap((width) =>
  (["en", "es"] as const).map((language) => ({ width, language })),
);

test.for(windows)("no tick moves another row, at $width px in $language", async ({ width, language }) => {
  await openInWindow(width, language, ...withReasons());
  const boxes = Array.from(region.element().querySelectorAll("input"));
  const places = (): readonly number[] => boxes.map((input) => input.getBoundingClientRect().top + window.scrollY);
  const before = places();
  expect(boxes).toHaveLength(14);

  for (const input of [...boxes, ...boxes]) {
    const wasTicked = input.checked;
    input.click();
    await expect.poll(() => input.checked).toBe(!wasTicked);
    expect(places()).toEqual(before);
  }
});

test.for(windows)("nothing scrolls sideways, at $width px in $language", async ({ width, language }) => {
  await openInWindow(width, language);

  expect(document.documentElement.scrollWidth).toBe(width);
  const bullet = region.getByRole("listitem").filter({ hasText: /^Led a team/u });
  const rows = new Set(
    bullet
      .getByRole("button")
      .elements()
      .map((element) => element.getBoundingClientRect().top),
  );
  expect(bullet.getByRole("button").elements()).toHaveLength(2);
  expect(rows.size).toBe(1);
  for (const row of region.element().querySelectorAll<HTMLElement>("li, h3, button")) {
    expect(row.getBoundingClientRect().right).toBeLessThanOrEqual(width - 24);
  }
});
