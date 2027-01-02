import { expect, test } from "vitest";
import { page } from "vitest/browser";
import { render } from "vitest-browser-react";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import type { ResolvedResume } from "@/shared/resume";
import { fullResolvedResume } from "@/shared/testing";
import { ContentArea } from "./content-area";

const unsafeAddress = "javascript:alert(1)";

const emptyResume: ResolvedResume = { format: 1, head: { contacts: [] }, sections: [] };

const renderContent = async (resume: ResolvedResume, name = "Content") => {
  await render(<ContentArea resume={resume} />, { wrapper: I18nProvider });
  const region = page.getByRole("region", { name, exact: true });
  await expect.element(region).toBeVisible();
  return region.element();
};

/**
 * Gives every line of the region with the element it stands in, in the order of the page. An entry of a list that
 * holds a paragraph counts once, by the paragraph.
 */
const linesOf = (region: Element): string[] =>
  Array.from(region.querySelectorAll("h1, h2, h3, h4, h5, h6, p, li:not(:has(p))"), (element) =>
    [element.tagName.toLowerCase(), element.textContent].join(" "),
  );

/**
 * Gives the lines of the head, and nothing of the region around it.
 */
const headLinesOf = async (resume: ResolvedResume): Promise<string[]> => linesOf(await renderContent(resume)).slice(1);

const fullLines = [
  "h2 Content",
  "h3 Ines Halloran",
  "p Ghent",
  "li Phone +44 1632 960123",
  "li E-mail ines@example.test",
  "li Talks https://talks.example.test/ines",
  "li LinkedIn https://people.example.test/ines",
  "h4 Work experience",
  "h5 Example Harbour Systems",
  "p Planning software for ports",
  "h6 Lead engineer",
  "p March 2021 – present",
  "p Ghent",
  "p Led a team of four.",
  "p Cut the waiting time of ships by a third, as the tide report shows.",
  "h6 Engineer",
  "p September 2018 – February 2021",
  "h5 Example Lantern Works",
  "h6 Junior developer",
  "p 2015 – August 2018",
  "p Bruges",
  "p Wrote the stock list.",
  "h4 Summaries",
  "p Builds systems that keep running when a harbour is at its busiest.",
  "p Writes short documents that people finish reading.",
  "h4 Volunteering",
  "h5 Repair evenings",
  "p Example Hall",
  "p April 2018 – 2019",
  "p Mended forty lamps.",
  "h5 Beach clean-up",
  "h4 Skills",
  "h5 Tools",
  "li TypeScript",
  "li PostgreSQL",
  "h5 Ways of working",
  "li Pair programming",
  "h4 Education",
  "h5 Master of Applied Computing",
  "p Example University",
  "p 2013 – June 2015",
  "p Leuven",
  "p Thesis on tide tables.",
  "h5 Evening course in bookkeeping",
  "p Example Night School",
  "h4 Languages",
  "h5 Dutch",
  "p Native",
  "h5 English",
  "p Advanced (C1)",
  "h4 Certifications",
  "h5 Certified Port Planner",
  "p Example Harbour Board",
  "p Issued May 2022",
  "p Valid until May 2027",
  "p https://board.example.test/check/4711",
  "h5 First aid",
  "h4 Projects",
  "h5 Open tide tables",
  "p May 2019 – 2020",
  "p https://tides.example.test",
  "p Tides of forty ports in one file.",
  "h5 Kite log",
  "h4 Prizes",
  "h5 Lantern prize",
  "p 2017 – present",
];

/**
 * The lines of the full resume that are not the same in Spanish, by their English form.
 */
const spanishLines = new Map([
  ["h2 Content", "h2 Contenido"],
  ["li Phone +44 1632 960123", "li Teléfono +44 1632 960123"],
  ["li E-mail ines@example.test", "li Correo electrónico ines@example.test"],
  ["h4 Work experience", "h4 Experiencia laboral"],
  ["p March 2021 – present", "p marzo de 2021 – actualidad"],
  ["p September 2018 – February 2021", "p septiembre de 2018 – febrero de 2021"],
  ["p 2015 – August 2018", "p 2015 – agosto de 2018"],
  ["h4 Summaries", "h4 Resúmenes"],
  ["p April 2018 – 2019", "p abril de 2018 – 2019"],
  ["h4 Skills", "h4 Habilidades"],
  ["h4 Education", "h4 Formación"],
  ["p 2013 – June 2015", "p 2013 – junio de 2015"],
  ["h4 Languages", "h4 Idiomas"],
  ["p Native", "p Nativo"],
  ["p Advanced (C1)", "p Avanzado (C1)"],
  ["h4 Certifications", "h4 Certificaciones"],
  ["p Issued May 2022", "p Emitida en mayo de 2022"],
  ["p Valid until May 2027", "p Válida hasta mayo de 2027"],
  ["h4 Projects", "h4 Proyectos"],
  ["p May 2019 – 2020", "p mayo de 2019 – 2020"],
  ["p 2017 – present", "p 2017 – actualidad"],
]);

/**
 * The members of a resolved resume that are no text of the user: a mark, or a value that is shown in other words.
 */
const wordedMembers = new Set(["id", "kind", "type", "level", "start", "end", "issued", "expires"]);

const textsOf = (value: unknown): string[] => {
  if (typeof value === "string") {
    return [value];
  }
  return typeof value === "object" && value !== null
    ? Object.entries(value).flatMap(([name, member]) => (wordedMembers.has(name) ? [] : textsOf(member)))
    : [];
};

test("the full resume is read as headings and lines in its order, and nothing else", async () => {
  expect(linesOf(await renderContent(fullResolvedResume))).toEqual(fullLines);
});

test("in Spanish the words of the page are Spanish and the texts of the user stay", async () => {
  await setLanguage("es");

  const lines = linesOf(await renderContent(fullResolvedResume, "Contenido"));

  expect(lines).toEqual(fullLines.map((line) => spanishLines.get(line) ?? line));
});

test("every text and every address of the resume is in the region, and no private label", async () => {
  const region = await renderContent(fullResolvedResume);
  const addresses = Array.from(region.querySelectorAll("a"), (link) => link.getAttribute("href") ?? "");
  const shown = [region.textContent, ...addresses].join("\n");

  const texts = textsOf(fullResolvedResume);

  expect(texts.length).toBeGreaterThan(50);
  expect(texts.filter((text) => !shown.includes(text))).toEqual([]);
  expect(shown).not.toContain("For platform teams");
});

test("bullets and skills are points of a list, and a bullet keeps its bold words and its link", async () => {
  const region = await renderContent(fullResolvedResume);

  const points = page.elementLocator(region).getByRole("listitem");
  await expect.element(points.filter({ hasText: "TypeScript" })).toHaveStyle({ listStyleType: "disc" });
  const bullet = points.filter({ hasText: "Cut the waiting time" });
  await expect.element(bullet).toHaveStyle({ listStyleType: "disc" });
  await expect.element(bullet.getByText("a third", { exact: true })).toHaveStyle({ fontWeight: "700" });
  const link = bullet.getByRole("link", { name: "tide report", exact: true });
  await expect.element(link).toHaveAttribute("href", "https://tides.example.test/report");
  await expect.element(link).toHaveAttribute("target", "_blank");
});

test("an address that is not one of a web page is plain text in a contact, an item and a text", async () => {
  const region = await renderContent({
    format: 1,
    head: { contacts: [{ id: "contact", type: "Website", value: unsafeAddress }] },
    sections: [
      { kind: "Summaries", items: [{ id: "summary", runs: [{ text: "My page", bold: false, link: unsafeAddress }] }] },
      { kind: "Projects", items: [{ id: "project", name: "Kite log", link: unsafeAddress }] },
      { kind: "Certifications", items: [{ id: "certification", name: "First aid", link: unsafeAddress }] },
    ],
  });

  expect(region.querySelector("a, [href]")).toBeNull();
  expect(linesOf(region)).toEqual([
    "h2 Content",
    "p No name yet. Enter it in your library.",
    `li Website ${unsafeAddress}`,
    "h4 Summaries",
    "p My page",
    "h4 Projects",
    "h5 Kite log",
    `p ${unsafeAddress}`,
    "h4 Certifications",
    "h5 First aid",
    `p ${unsafeAddress}`,
  ]);
});

test.for<readonly [string, ResolvedResume["head"], readonly string[]]>([
  [
    "a name and a location",
    { name: "Ines Halloran", location: "Ghent", contacts: [] },
    ["h3 Ines Halloran", "p Ghent", "p Nothing is shown yet. Tick an item to see it here."],
  ],
  [
    "no name",
    { contacts: [] },
    ["p No name yet. Enter it in your library.", "p Nothing is shown yet. Tick an item to see it here."],
  ],
  [
    "a contact",
    { name: "Ines Halloran", contacts: [{ id: "contact", type: "Phone", value: "+44 1632 960123" }] },
    ["h3 Ines Halloran", "li Phone +44 1632 960123"],
  ],
])("without a section the head stands alone: %s", async ([, head, expected]) => {
  expect(await headLinesOf({ ...emptyResume, head })).toEqual(expected);
});

test("a part with nothing in it leaves no heading and no empty list", async () => {
  const job = { id: "job", company: "Example Works" };
  const role = { id: "role", title: "Engineer", start: "2021", bullets: [] };

  const region = await renderContent({
    ...emptyResume,
    head: { name: "Ines Halloran", contacts: [] },
    sections: [{ kind: "WorkExperience", items: [{ ...job, roles: [role] }] }],
  });

  expect(linesOf(region).slice(1)).toEqual([
    "h3 Ines Halloran",
    "h4 Work experience",
    "h5 Example Works",
    "h6 Engineer",
    "p 2021 – present",
  ]);
  expect(region.querySelectorAll("ul")).toHaveLength(0);
});

test("the region holds no control and no message, and has the font of the page", async () => {
  const region = await renderContent(fullResolvedResume);

  const controls = region.querySelectorAll("button, input, select, [role='status'], [role='alert'], [aria-live]");
  expect(controls).toHaveLength(0);
  const { fontFamily } = window.getComputedStyle(document.body);
  const fonts = Array.from(region.querySelectorAll("*"), (element) => window.getComputedStyle(element).fontFamily);
  expect(new Set(fonts)).toEqual(new Set([fontFamily]));
});
