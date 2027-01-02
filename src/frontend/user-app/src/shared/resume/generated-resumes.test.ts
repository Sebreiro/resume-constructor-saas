import { expect, test } from "vitest";
import type { GeneratedCase } from "@/shared/testing";
import { generatedCase } from "@/shared/testing";
import { applyChange } from "./apply-change";
import { changesOf } from "./changes-of";
import { choicesOf, everyChoice } from "./choices-of";
import { indexOfLibrary, itemsUnder } from "./library-index";
import { resolveResume } from "./resolve-resume";
import type {
  ItemChoice,
  LibraryInput,
  ResolvedResume,
  ResolvedSection,
  ResumeChoices,
  ResumeInput,
  ResumePress,
  SectionChoice,
  SectionMoves,
} from "./resume-types";

const seeds = Array.from({ length: 300 }, (_, at) => at + 1);

const cases: readonly (GeneratedCase & { readonly seed: number })[] = seeds.map((seed) => ({
  seed,
  ...generatedCase(seed),
}));

/**
 * Walks a value and gives every id in it, in the order in which they stand there.
 */
const idsIn = (value: unknown): readonly unknown[] =>
  typeof value === "object" && value !== null
    ? Object.entries(value).flatMap(([name, part]) => (name === "id" ? [part] : idsIn(part)))
    : [];

const shownIdsIn = (choices: ResumeChoices): readonly string[] =>
  everyChoice(choices)
    .filter(({ isShown }) => isShown)
    .map(({ id }) => id);

const listsUnder = (section: ResolvedSection): readonly (readonly unknown[])[] => {
  switch (section.kind) {
    case "WorkExperience":
      return [section.items, ...section.items.map(({ roles }) => roles)];
    case "Skills":
      return [section.items, ...section.items.map(({ skills }) => skills)];
    default:
      return [section.items];
  }
};

const hasEmptyHeading = ({ sections }: ResolvedResume): boolean =>
  sections.flatMap(listsUnder).some((list) => list.length === 0);

const seedsWhere = (isMet: (generated: GeneratedCase) => boolean): readonly number[] =>
  cases.filter(isMet).map(({ seed }) => seed);

const after = (library: LibraryInput, resume: ResumeInput, press: ResumePress): ResumeInput =>
  changesOf(library, resume, press).reduce(applyChange, resume);

test("the choices call shown what the result holds, in its order", () => {
  for (const { seed, library, resume } of cases) {
    expect(shownIdsIn(choicesOf(library, resume)), `seed ${String(seed)}`).toEqual(
      idsIn(resolveResume(library, resume)),
    );
  }
});

test("no result holds a section, a job, a group or an own section without a shown item", () => {
  expect(seedsWhere(({ library, resume }) => hasEmptyHeading(resolveResume(library, resume)))).toEqual([]);
});

test("a second call gives the same text, and the order of the rows means nothing", () => {
  for (const { seed, library, resume, shuffled } of cases) {
    const resolved = resolveResume(library, resume);
    const choices = choicesOf(library, resume);

    expect(JSON.stringify(resolveResume(library, resume)), `seed ${String(seed)}`).toBe(JSON.stringify(resolved));
    expect(resolveResume(library, shuffled), `seed ${String(seed)}`).toStrictEqual(resolved);
    expect(choicesOf(library, shuffled), `seed ${String(seed)}`).toStrictEqual(choices);
  }
});

test("a tick leaves the pressed item ticked or not as asked, and the result says the same as the choices", () => {
  for (const { seed, library, resume } of cases) {
    const presses = [...indexOfLibrary(library).keys()].flatMap((itemId) => [
      { kind: "tick", itemId, isShown: true } as const,
      { kind: "tick", itemId, isShown: false } as const,
    ]);
    for (const press of presses) {
      const name = `seed ${String(seed)}, ${press.itemId}, ${String(press.isShown)}`;
      const pressed = after(library, resume, press);
      const choices = choicesOf(library, pressed);
      const choice = everyChoice(choices).find(({ id }) => id === press.itemId);

      expect(choice, name).toMatchObject({ isTicked: press.isShown, isNew: false });
      expect(choice?.isShown, name).toBe(press.isShown && choice?.notShown === undefined);
      expect(choice?.notShown ?? "empty", name).toMatch(/^(?:empty|needs)/);
      expect(shownIdsIn(choices), name).toEqual(idsIn(resolveResume(library, pressed)));
    }
  }
});

test("leave out all leaves no new item and changes nothing in the result", () => {
  for (const { seed, library, resume } of cases) {
    const pressed = after(library, resume, { kind: "leaveOutNew" });

    expect(choicesOf(library, pressed).newItemIds, `seed ${String(seed)}`).toEqual([]);
    expect(resolveResume(library, pressed), `seed ${String(seed)}`).toStrictEqual(resolveResume(library, resume));
  }
});

const nameOf = ({ place }: SectionChoice): string => ("itemId" in place ? place.itemId : place.section);

/**
 * Gives what is shown of every list, each as one text, by the name of what the list stands under.
 */
const shownLists = (choices: ResumeChoices): ReadonlyMap<string, string> => {
  const shownOf = (list: readonly ItemChoice[]) =>
    list
      .filter(({ isShown }) => isShown)
      .map(({ id }) => id)
      .join();
  const sections = choices.sections.filter(({ items }) => items.some(({ isShown }) => isShown));
  return new Map([
    ["the head", shownOf(choices.contacts)],
    ["the sections", sections.map(nameOf).join()],
    ...choices.sections.map((section) => [nameOf(section), shownOf(section.items)] as const),
    ...everyChoice(choices).map(({ id, children }) => [id, shownOf(children)] as const),
  ]);
};

const directions = ["up", "down"] as const;

/**
 * Gives a press for each move button of the choices, also for one that is unavailable or not there.
 */
const movesIn = (choices: ResumeChoices) => {
  const both = ({ canMoveUp, canMoveDown }: Omit<SectionMoves, "items">, pressOf: (to: "up" | "down") => ResumePress) =>
    directions.map((to) => ({
      isOffered: to === "up" ? canMoveUp : canMoveDown,
      press: pressOf(to),
      back: pressOf(to === "up" ? "down" : "up"),
    }));
  return [
    ...everyChoice(choices).flatMap((choice) =>
      both(choice, (direction) => ({ kind: "move", itemId: choice.id, direction })),
    ),
    ...choices.sections.flatMap((section) =>
      both(section, (direction) => ({ kind: "moveSection", section: section.place, direction })),
    ),
  ];
};

test("a move that is offered changes the order of exactly one list, and a move back gives the old order", () => {
  for (const { seed, library, resume } of cases) {
    const choices = choicesOf(library, resume);
    const before = shownLists(choices);
    const resolved = JSON.stringify(resolveResume(library, resume));
    for (const { press, back } of movesIn(choices).filter(({ isOffered }) => isOffered)) {
      const name = `seed ${String(seed)}, ${JSON.stringify(press)}`;
      const moved = after(library, resume, press);
      const changed = [...shownLists(choicesOf(library, moved))].filter(([list, shown]) => before.get(list) !== shown);

      expect(changed, name).toHaveLength(1);
      expect(JSON.stringify(resolveResume(library, after(library, moved, back))), name).toBe(resolved);
    }
  }
});

test("a move that is not offered gives no change", () => {
  const seedsWithChange = seedsWhere(({ library, resume }) =>
    movesIn(choicesOf(library, resume)).some(
      ({ isOffered, press }) => !isOffered && changesOf(library, resume, press).length > 0,
    ),
  );

  expect(seedsWithChange).toEqual([]);
});

test("the generated cases hold every kind, an unknown name, an item with a place only and a new one", () => {
  const kinds = cases.flatMap(({ library }) => [...indexOfLibrary(library).values()].map(({ kind }) => kind));
  const isPlaceOnly = ({ resume }: GeneratedCase) =>
    resume.items.some(({ isShown, position }) => isShown === undefined && position !== undefined);

  expect(seedsWhere(({ library, resume }) => !Object.isFrozen(library.jobs) || !Object.isFrozen(resume.items))).toEqual(
    [],
  );
  expect(new Set(kinds)).toEqual(new Set(Object.keys(itemsUnder)));
  expect(seedsWhere(({ resume }) => resume.items.some(({ itemId }) => itemId === "gone"))).not.toEqual([]);
  expect(seedsWhere(({ resume }) => resume.sections.some(({ section }) => section === "Hobbies"))).not.toEqual([]);
  expect(seedsWhere(isPlaceOnly)).not.toEqual([]);
  expect(seedsWhere(({ library, resume }) => choicesOf(library, resume).newItemIds.length > 0)).not.toEqual([]);
});
