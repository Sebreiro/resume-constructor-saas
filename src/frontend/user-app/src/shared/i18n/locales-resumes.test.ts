import { expect, test } from "vitest";
import { languages, resources } from "./resources";
import type { Language } from "./resources";

const resumeKeys = [
  "list.title",
  "list.sentence",
  "list.loading",
  "list.savedNotShown",
  "list.empty",
  "list.emptyLibrary",
  "list.toLibrary",
  "list.new",
  "list.create",
  "list.rename",
  "list.renameTitle",
  "list.made",
  "list.moment",
  "list.unsaved",
  "list.dropped",
  "field.name",
  "hint.name",
  "fieldError.nameRequired",
  "problem.full",
  "problem.goneName",
  "delete.question",
  "delete.confirm",
  "composer.title",
  "composer.loading",
  "composer.sentence",
  "composer.toList",
  "composer.toLibrary",
  "gone.title",
  "gone.text",
  "save.saved",
  "save.failed",
  "save.changedElsewhere",
  "save.close",
  "bar.toSections",
  "bar.toContent",
  "choices.heading",
  "choices.sections",
  "choices.emptyLibrary",
  "choices.fromLibrary",
  "head.heading",
  "head.text",
  "head.noName",
  "new.mark",
  "new.count_one",
  "new.count_other",
  "new.none",
  "new.first",
  "new.leaveOut",
  "new.leaveOutAll",
  "notShown.job",
  "notShown.role",
  "notShown.group",
  "notShown.section",
  "notShown.needsRole",
  "notShown.needsSkill",
  "notShown.needsItem",
  "notShown.empty",
  "content.heading",
  "content.nothing",
  "announce.alsoTicked_one",
  "announce.alsoTicked_other",
  "announce.parentsTicked",
  "announce.notShownNow_one",
  "announce.notShownNow_other",
  "announce.parentNotShown",
  "announce.leftOut_one",
  "announce.leftOut_other",
  "announce.elsewhere",
  "announce.sentAgain",
];

/**
 * The texts that count something, each with one form for one and one form for every other number.
 */
const countedKeys = ["announce.alsoTicked", "announce.leftOut", "announce.notShownNow", "new.count"];

const placeholderPattern = /\{\{(\w+)\}\}/g;

const unsafePattern = /[<>]|\$t\(|\{\{-/;

/**
 * The words of the code that no screen uses: a person reads of a resume, and of what it shows.
 */
const codeWords = /composition|override|statement|resolver/i;

/**
 * The Spanish word for a summary, which is never the word for a resume.
 */
const summaryWord = /res[uú]men/i;

/**
 * The texts of a file by dotted key.
 */
type Texts = Readonly<Record<string, string>>;

/**
 * Reads the texts of the namespace of the resumes: groups of texts, one level deep.
 *
 * @param language - The language whose texts are read.
 * @returns Every text by its dotted key.
 */
const resumeTextsOf = (language: Language): Texts => {
  const groups: Readonly<Record<string, Texts>> = resources[language].resumes;
  return Object.fromEntries(
    Object.entries(groups).flatMap(([group, texts]) =>
      Object.entries(texts).map(([name, text]) => [`${group}.${name}`, text] as const),
    ),
  );
};

const placeholdersOf = (text: string): readonly string[] =>
  [...text.matchAll(placeholderPattern)].map((match) => match[1] ?? "").toSorted();

const placeholdersByKey = (language: Language): Readonly<Record<string, readonly string[]>> =>
  Object.fromEntries(Object.entries(resumeTextsOf(language)).map(([key, text]) => [key, placeholdersOf(text)]));

/**
 * Lists the texts of a language that a pattern finds.
 *
 * @param language - The language whose texts are read.
 * @param pattern - The words or the signs to look for.
 * @returns The language and the dotted key of each text that holds one.
 */
const keysWith = (language: Language, pattern: RegExp): readonly string[] =>
  Object.entries(resumeTextsOf(language))
    .filter(([, text]) => pattern.test(text))
    .map(([key]) => `${language}:${key}`);

test("the resumes namespace holds the keys of the design contract", () => {
  const keysByLanguage = languages.map((language) => Object.keys(resumeTextsOf(language)).toSorted());

  expect(keysByLanguage).toEqual(languages.map(() => resumeKeys.toSorted()));
  expect(resumeKeys).toHaveLength(69);
});

test("a resume text has the same placeholders in every language", () => {
  const english = placeholdersByKey("en");

  expect(languages.map(placeholdersByKey)).toEqual(languages.map(() => english));
  expect(english["list.moment"]).toEqual(["day", "month", "time", "year"]);
});

test("a resume text that counts has a form for one and a form for every other number", () => {
  const formsByLanguage = languages.map((language) =>
    Object.entries(placeholdersByKey(language))
      .filter(([, placeholders]) => placeholders.includes("count"))
      .map(([key]) => key)
      .toSorted(),
  );

  expect(formsByLanguage).toEqual(languages.map(() => countedKeys.flatMap((key) => [`${key}_one`, `${key}_other`])));
});

test("no resume text holds a tag or asks for another text, so a typed name inside it stays plain text", () => {
  expect(languages.flatMap((language) => keysWith(language, unsafePattern))).toEqual([]);
});

test("the resume texts use the words of the screens", () => {
  expect(keysWith("en", codeWords)).toEqual([]);
  expect(keysWith("es", summaryWord)).toEqual([]);
});

test("the text of an unsaved resume quotes the button that sends the changes again", () => {
  for (const language of languages) {
    expect(resumeTextsOf(language)["list.unsaved"]).toContain(resources[language].common.request.tryAgain);
  }
});
