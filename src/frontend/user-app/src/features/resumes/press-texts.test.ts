import { expect, test } from "vitest";
import { renderHook } from "vitest-browser-react";
import { I18nProvider, isolatedName, setLanguage, useTranslation } from "@/shared/i18n";
import { applyChange, changesOf, choicesOf } from "@/shared/resume";
import type { LibraryInput, ResumeInput, ResumePress } from "@/shared/resume";
import { libraryItems, libraryOf, resumeOf, ticked } from "@/shared/testing";
import { useChoiceTexts } from "./choice-texts";
import { pressTexts } from "./press-texts";

const [old, late] = [libraryItems(), libraryItems("2027-02-01T00:00:00+00:00")];

const library = libraryOf({
  contacts: [old.contact("ana"), old.contact("bea"), old.contact("cai")],
  jobs: [old.job("j", old.role("r", old.bullet("b1"), old.bullet("b2")), old.role("r2")), old.job("bare")],
  skillGroups: [old.skillGroup("g", old.skill("s1"), old.skill("s2"))],
  customSections: [old.ownSection("o", old.ownItem("i")), late.ownSection("new o", late.ownItem("new i"))],
});

const tick = (itemId: string): ResumePress => ({ kind: "tick", itemId, isShown: true });

const takeOut = (itemId: string): ResumePress => ({ kind: "tick", itemId, isShown: false });

/**
 * Makes a press on a resume and gives the texts it has.
 */
const textsOf = async (press: ResumePress, resume: ResumeInput, held: LibraryInput = library) => {
  const { result } = await renderHook(() => useChoiceTexts(), { wrapper: I18nProvider });
  const after = changesOf(held, resume, press).reduce(applyChange, resume);
  return pressTexts(choicesOf(held, resume), choicesOf(held, after), press, result.current);
};

const all = resumeOf(ticked("ana", "bea", "cai", "j", "r", "b1", "b2", "r2", "g", "s1", "s2", "o", "i"));

const the = (name: string): string => isolatedName(`The ${name}`);

const cases: readonly {
  readonly what: string;
  readonly press: ResumePress;
  readonly on: ResumeInput;
  readonly texts: Awaited<ReturnType<typeof textsOf>>;
}[] = [
  { what: "a tick of a single item", press: tick("ana"), on: resumeOf(), texts: [] },
  { what: "a single item that is taken out", press: takeOut("b1"), on: all, texts: [] },
  { what: "one of two children that is taken out", press: takeOut("s1"), on: all, texts: [] },
  { what: "a new item that is left out", press: takeOut("new o"), on: all, texts: [] },
  {
    what: "the first tick of a parent",
    press: tick("j"),
    on: resumeOf(),
    texts: [{ about: "j", key: "announce.alsoTicked", values: { name: the("j"), count: 4 } }],
  },
  {
    what: "a tick that ticks its parents",
    press: tick("b1"),
    on: resumeOf(),
    texts: [{ about: "b1", key: "announce.parentsTicked", values: { names: `${the("j")}, ${the("r")}` } }],
  },
  {
    what: "a first tick between a parent and its children",
    press: tick("r"),
    on: resumeOf(),
    texts: [
      { about: "r", key: "announce.alsoTicked", values: { name: the("r"), count: 2 } },
      { about: "r", key: "announce.parentsTicked", values: { names: the("j") } },
    ],
  },
  {
    what: "a ticked item that is not shown",
    press: tick("bare"),
    on: resumeOf(),
    texts: [{ about: "bare", key: "notShown.empty", values: {} }],
  },
  {
    what: "a parent without a shown child",
    press: tick("g"),
    on: resumeOf([{ itemId: "s1", isShown: false }]),
    texts: [{ about: "g", key: "notShown.needsSkill", values: {} }],
  },
  {
    what: "a parent that is taken out",
    press: takeOut("j"),
    on: all,
    texts: [{ about: "j", key: "announce.notShownNow", values: { name: the("j"), count: 4 } }],
  },
  { what: "a parent whose children were not shown", press: takeOut("r"), on: resumeOf(ticked("r", "b1")), texts: [] },
  {
    what: "the last shown child that is taken out",
    press: takeOut("i"),
    on: all,
    texts: [{ about: "i", key: "announce.parentNotShown", values: { name: the("o") } }],
  },
  {
    what: "the last shown child that is a parent too",
    press: takeOut("r"),
    on: resumeOf(ticked("j", "r", "b1")),
    texts: [
      { about: "r", key: "announce.notShownNow", values: { name: the("r"), count: 1 } },
      { about: "r", key: "announce.parentNotShown", values: { name: the("j") } },
    ],
  },
  {
    what: "all new items that are left out",
    press: { kind: "leaveOutNew" },
    on: all,
    texts: [{ about: "new", key: "announce.leftOut", values: { count: 2 } }],
  },
  {
    what: "a move, counted among the shown items",
    press: { kind: "move", itemId: "cai", direction: "up" },
    on: resumeOf(ticked("ana", "cai")),
    texts: [
      {
        about: "list-contact",
        key: "library:announce.moved",
        values: { name: isolatedName("E-mail cai@example.test"), position: 1, total: 2 },
      },
    ],
  },
  {
    what: "a move in the list of a parent",
    press: { kind: "move", itemId: "b1", direction: "down" },
    on: all,
    texts: [{ about: "list-r", key: "library:announce.moved", values: { name: the("b1"), position: 2, total: 2 } }],
  },
  {
    what: "a fixed section that is moved, counted among the shown sections",
    press: { kind: "moveSection", section: { section: "Skills" }, direction: "down" },
    on: all,
    texts: [
      {
        about: "sections",
        key: "library:announce.moved",
        values: { name: isolatedName("Skills"), position: 3, total: 3 },
      },
    ],
  },
  {
    what: "an own section that is moved",
    press: { kind: "moveSection", section: { itemId: "o" }, direction: "up" },
    on: all,
    texts: [{ about: "sections", key: "library:announce.moved", values: { name: the("o"), position: 2, total: 3 } }],
  },
  { what: "a move at the end", press: { kind: "move", itemId: "cai", direction: "down" }, on: all, texts: [] },
  {
    what: "a move of a section at the end",
    press: { kind: "moveSection", section: { itemId: "o" }, direction: "down" },
    on: all,
    texts: [],
  },
];

test.for(cases)("$what says what it did beside the press", async ({ press, on, texts }) => {
  expect(await textsOf(press, on)).toEqual(texts);
});

test("an item that the library does not hold any more says nothing", async () => {
  expect(await textsOf(tick("gone"), all)).toEqual([]);
  expect(await textsOf({ kind: "move", itemId: "gone", direction: "up" }, all)).toEqual([]);
});

test.for([
  {
    language: "en",
    sentences: [
      `${the("r")}: 2 items under it are ticked too.`,
      `Also ticked: ${the("j")}.`,
      `${the("b1")}: now 2 of 2.`,
      `${isolatedName("E-mail ana@example.test")}: now 2 of 3.`,
    ],
  },
  {
    language: "es",
    sentences: [
      `${the("r")}: también se marcaron 2 elementos que contiene.`,
      `También se marcó: ${the("j")}.`,
      `${the("b1")}: ahora en el lugar 2 de 2.`,
      `${isolatedName("Correo electrónico ana@example.test")}: ahora en el lugar 2 de 3.`,
    ],
  },
] as const)("the keys and the values make the sentences, in $language", async ({ language, sentences }) => {
  await setLanguage(language);
  const { result } = await renderHook(
    () => ({ resumes: useTranslation("resumes").t, library: useTranslation("library").t }),
    { wrapper: I18nProvider },
  );
  const { resumes, library: libraryText } = result.current;

  const texts = [
    ...(await textsOf(tick("r"), resumeOf())),
    ...(await textsOf({ kind: "move", itemId: "b1", direction: "down" }, all)),
    ...(await textsOf({ kind: "move", itemId: "ana", direction: "down" }, all)),
  ];

  expect(
    texts.map((text) =>
      text.key === "library:announce.moved"
        ? libraryText("announce.moved", text.values)
        : resumes(text.key, text.values),
    ),
  ).toEqual(sentences);
});
