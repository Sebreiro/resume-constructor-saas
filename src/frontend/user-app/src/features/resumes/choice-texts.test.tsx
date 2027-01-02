import { expect, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { I18nProvider, setLanguage } from "@/shared/i18n";
import type { Language } from "@/shared/i18n";
import { choicesOf } from "@/shared/resume";
import type { ItemChoice, LibraryInput } from "@/shared/resume";
import { fullResume, libraryItems, libraryOf, resumeLibrary } from "@/shared/testing";
import { useChoiceTexts } from "./choice-texts";

const withChildren = (choices: readonly ItemChoice[]): readonly ItemChoice[] =>
  choices.flatMap((choice) => [choice, ...withChildren(choice.children)]);

/**
 * Gives what every choice of a library says, by the id of its item: its lines from the first to the last, and the
 * name its buttons have.
 */
const textsIn = async (library: LibraryInput, language: Language = "en") => {
  await setLanguage(language);
  const { result } = await renderHook(() => useChoiceTexts(), { wrapper: I18nProvider });
  const { contacts, sections } = choicesOf(library, fullResume);
  const tops = [...contacts, ...sections.flatMap((section) => (section.kind === "Own" ? section.own : section.items))];
  const textOf = (choice: ItemChoice): readonly [readonly string[], string] => {
    const { above, name, details, beginning, shortName } = result.current.linesOf(choice);
    return [[above, name, details, beginning].filter((line) => line !== undefined), shortName];
  };
  return new Map(withChildren(tops).map((choice) => [choice.id, textOf(choice)]));
};

const idOf = (end: string): string => resumeLibrary.libraryId.slice(0, -2) + end;

const waitingTime = "Cut the waiting time of ships by a third, as the tide report shows.";

const waitingTimeStart = "Cut the waiting time of ships by a third, as the tide report…";

const busiest = "Builds systems that keep running when a harbour is at its busiest.";

const documents = "Writes short documents that people finish reading.";

const planner = "Certified Port Planner";

const plannerLine =
  "Example Harbour Board, Issued May 2022, Valid until May 2027, https://board.example.test/check/4711";

const spanishPlannerLine = plannerLine
  .replace("Issued May", "Emitida en mayo de")
  .replace("Valid until May", "Válida hasta mayo de");

/**
 * What an item with every part says, and one with no more than it must have, for each of the thirteen kinds.
 */
const englishTexts: readonly (readonly [end: string, lines: readonly string[], shortName: string])[] = [
  ["11", ["E-mail", "ines@example.test"], "E-mail ines@example.test"],
  ["14", ["Talks", "https://talks.example.test/ines"], "Talks https://talks.example.test/ines"],
  ["21", ["For platform teams", busiest], "For platform teams"],
  ["22", [documents], documents],
  ["31", ["Example Harbour Systems", "Planning software for ports"], "Example Harbour Systems"],
  ["32", ["Example Lantern Works", "Junior developer, 2015 – August 2018"], "Example Lantern Works"],
  ["41", ["Lead engineer", "March 2021 – present, Ghent"], "Lead engineer"],
  ["42", ["Engineer", "September 2018 – February 2021"], "Engineer"],
  ["51", [waitingTime], waitingTimeStart],
  [
    "61",
    ["Master of Applied Computing", "Example University, 2013 – June 2015, Leuven", "Thesis on tide tables."],
    "Master of Applied Computing",
  ],
  ["62", ["Evening course in bookkeeping", "Example Night School"], "Evening course in bookkeeping"],
  ["71", ["Tools"], "Tools"],
  ["81", ["TypeScript"], "TypeScript"],
  ["92", ["English", "Advanced (C1)"], "English"],
  [
    "a1",
    ["Open tide tables", "May 2019 – 2020, https://tides.example.test", "Tides of forty ports in one file."],
    "Open tide tables",
  ],
  ["a2", ["Kite log"], "Kite log"],
  ["b1", [planner, plannerLine], planner],
  ["b2", ["First aid"], "First aid"],
  ["c1", ["Volunteering"], "Volunteering"],
  ["d1", ["Repair evenings", "Example Hall, April 2018 – 2019", "Mended forty lamps."], "Repair evenings"],
  ["d2", ["Beach clean-up"], "Beach clean-up"],
];

test("each kind says what its item holds, and leaves out what it does not hold", async () => {
  const texts = await textsIn(resumeLibrary);

  expect(englishTexts.map(([end]) => [end, ...(texts.get(idOf(end)) ?? [])])).toEqual(englishTexts);
});

test("in Spanish the words of the page are Spanish and the texts of the user stay", async () => {
  const texts = await textsIn(resumeLibrary, "es");

  expect(["11", "32", "41", "92", "b1"].map((end) => texts.get(idOf(end)))).toEqual([
    [["Correo electrónico", "ines@example.test"], "Correo electrónico ines@example.test"],
    [["Example Lantern Works", "Junior developer, 2015 – agosto de 2018"], "Example Lantern Works"],
    [["Lead engineer", "marzo de 2021 – actualidad, Ghent"], "Lead engineer"],
    [["English", "Avanzado (C1)"], "English"],
    [[planner, spanishPlannerLine], planner],
  ]);
});

test("a heading says the title that it has in the library, in both languages", async () => {
  const headingsIn = async (language: Language): Promise<readonly string[]> => {
    await setLanguage(language);
    const { result } = await renderHook(() => useChoiceTexts(), { wrapper: I18nProvider });
    return choicesOf(resumeLibrary, fullResume).sections.map(result.current.headingOf);
  };

  expect(await headingsIn("en")).toEqual([
    "Work experience",
    "Summaries",
    "Volunteering",
    "Skills",
    "Education",
    "Reading",
    "Languages",
    "Certifications",
    "Projects",
    "Prizes",
  ]);
  expect((await headingsIn("es")).slice(0, 3)).toEqual(["Experiencia laboral", "Resúmenes", "Volunteering"]);
});

const sixty = `${"four ".repeat(11)}fives`;

test.for([
  { what: "60 signs stay whole", text: sixty, short: sixty },
  { what: "a word that ends at the 60th sign stays", text: `${sixty} more`, short: `${sixty}…` },
  { what: "a word that is cut goes", text: `${sixty}ix`, short: `${"four ".repeat(10)}four…` },
  { what: "a text without a space is cut after 60 signs", text: "x".repeat(200), short: `${"x".repeat(60)}…` },
  { what: "a sign of two units is one sign", text: "🚢".repeat(61), short: `${"🚢".repeat(60)}…` },
  { what: "60 signs of two units stay whole", text: "🚢".repeat(60), short: "🚢".repeat(60) },
])("the short name of a text is its beginning: $what", async ({ text, short }) => {
  const summary = { ...libraryItems().summary("s"), runs: [{ text, bold: false }] };

  const texts = await textsIn(libraryOf({ summaries: [summary] }));

  expect(texts.get("s")).toEqual([[text], short]);
});

test("a job without a role and without a description is its company alone", async () => {
  const texts = await textsIn(libraryOf({ jobs: [libraryItems().job("j")] }));

  expect(texts.get("j")).toEqual([["The j"], "The j"]);
});
