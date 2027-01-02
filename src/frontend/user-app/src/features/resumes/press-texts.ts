import { isolatedName } from "@/shared/i18n";
import type { ItemChoice, NotShownReason, ResumeChoices, ResumePress, SectionChoice } from "@/shared/resume";
import { notShownKeys } from "./choice-texts";
import type { ChoiceTexts } from "./choice-texts";

/**
 * A text with its key and its values. A key without a prefix is one of the texts of the resumes.
 */
type KeyedText =
  | {
      readonly key: "announce.alsoTicked" | "announce.notShownNow";
      readonly values: { readonly name: string; readonly count: number };
    }
  | { readonly key: "announce.parentsTicked"; readonly values: { readonly names: string } }
  | { readonly key: "announce.parentNotShown"; readonly values: { readonly name: string } }
  | { readonly key: "announce.leftOut"; readonly values: { readonly count: number } }
  | { readonly key: (typeof notShownKeys)[NotShownReason]; readonly values: Readonly<Record<string, never>> }
  | {
      readonly key: "library:announce.moved";
      readonly values: { readonly name: string; readonly position: number; readonly total: number };
    };

/**
 * A text that is announced after a press.
 */
export type PressText = KeyedText & {
  /**
   * What the text is about: an item, a list, the sections or the new items. All texts of one press have the same one. A
   * text of a later press about the same thing makes the ones of the earlier press untrue.
   */
  readonly about: string;
};

type Tick = Extract<ResumePress, { readonly kind: "tick" }>;

/**
 * Where an item stands: under which items, from the top of the page down, and in which list.
 */
interface ChoicePlace {
  readonly choice: ItemChoice;
  readonly parents: readonly ItemChoice[];
  readonly list: readonly ItemChoice[];
}

const placesIn = (list: readonly ItemChoice[], parents: readonly ItemChoice[]): readonly ChoicePlace[] =>
  list.flatMap((choice) => [{ choice, parents, list }, ...placesIn(choice.children, [...parents, choice])]);

const placesOf = ({ contacts, sections }: ResumeChoices): ReadonlyMap<string, ChoicePlace> => {
  const lists = sections.map((section) => (section.kind === "Own" ? [section.own] : section.items));
  return new Map([contacts, ...lists].flatMap((list) => placesIn(list, [])).map((place) => [place.choice.id, place]));
};

const textsOfTick = (
  before: ResumeChoices,
  after: ResumeChoices,
  tick: Tick,
  nameOf: (choice: ItemChoice) => string,
): readonly KeyedText[] => {
  const [earlier, places] = [placesOf(before), placesOf(after)];
  const pressedPlace = places.get(tick.itemId);
  if (pressedPlace === undefined) {
    return [];
  }
  const { choice: pressed, parents } = pressedPlace;
  const under = [...places.values()].filter((place) => place.parents.includes(pressed)).map(({ choice }) => choice);
  const isNowTicked = (choice: ItemChoice): boolean =>
    choice.isTicked && earlier.get(choice.id)?.choice.isTicked === false;
  const isNowHidden = (choice: ItemChoice): boolean =>
    !choice.isShown && earlier.get(choice.id)?.choice.isShown === true;
  const name = nameOf(pressed);
  const count = under.filter(tick.isShown ? isNowTicked : isNowHidden).length;
  const counted: KeyedText = {
    key: tick.isShown ? "announce.alsoTicked" : "announce.notShownNow",
    values: { name, count },
  };
  const names = parents.filter(isNowTicked).map(nameOf).join(", ");
  const { notShown } = pressed;
  return [
    ...(count === 0 ? [] : [counted]),
    ...(names === "" ? [] : [{ key: "announce.parentsTicked", values: { names } } as const]),
    ...(notShown === undefined ? [] : [{ key: notShownKeys[notShown], values: {} }]),
    ...parents
      .filter(isNowHidden)
      .map((parent) => ({ key: "announce.parentNotShown", values: { name: nameOf(parent) } }) as const),
  ];
};

/**
 * An entry of a list that can be moved: an item, or a section by its id.
 */
type Entry = Pick<ItemChoice, "id" | "isShown">;

const sectionId = ({ place }: Pick<SectionChoice, "place">): string =>
  "itemId" in place ? place.itemId : place.section;

const sectionEntries = ({ sections }: ResumeChoices): readonly Entry[] =>
  sections.map((section) => ({ id: sectionId(section), isShown: section.items.some(({ isShown }) => isShown) }));

/**
 * Gives the text of a move from a list before and after it. Only the shown entries are counted. There is no text when
 * the entry stands where it stood, as after a press at an end.
 */
const textOfMove = (
  before: readonly Entry[],
  after: readonly Entry[],
  moved: string,
  name: string,
): readonly KeyedText[] => {
  const shown = after.filter(({ isShown }) => isShown);
  const at = shown.findIndex(({ id }) => id === moved);
  const earlier = before.filter(({ isShown }) => isShown).findIndex(({ id }) => id === moved);
  return earlier === at
    ? []
    : [{ key: "library:announce.moved", values: { name, position: at + 1, total: shown.length } }];
};

/**
 * Says what a press did beside what the pressed control says by itself. It compares the choices before and after the
 * press and knows no rule of its own: it reads what is ticked and shown, and the order. A tick that changed only its
 * own item, "Leave out" and a press that did nothing have no text.
 *
 * Every name in the values keeps its direction to itself, each of several by itself, so they are fit for a sentence.
 *
 * @param before - The choices before the press.
 * @param after - The choices after it.
 * @param press - The press.
 * @param texts - What the choices are called in the active language.
 * @returns The texts in the order in which they are said, all about the same thing.
 */
export const pressTexts = (
  before: ResumeChoices,
  after: ResumeChoices,
  press: ResumePress,
  texts: ChoiceTexts,
): readonly PressText[] => {
  const nameOf = (choice: ItemChoice): string => isolatedName(texts.linesOf(choice).shortName);
  const about = (thing: string, said: readonly KeyedText[]): readonly PressText[] =>
    said.map((text) => ({ about: thing, ...text }));

  switch (press.kind) {
    case "tick":
      return about(press.itemId, textsOfTick(before, after, press, nameOf));
    case "leaveOutNew": {
      const count = before.newItemIds.length - after.newItemIds.length;
      return count === 0 ? [] : about("new", [{ key: "announce.leftOut", values: { count } }]);
    }
    case "move": {
      const place = placesOf(after).get(press.itemId);
      if (place === undefined) {
        return [];
      }
      const listBefore = placesOf(before).get(press.itemId)?.list ?? [];
      const list = place.parents.at(-1)?.id ?? place.choice.kind;
      return about(`list-${list}`, textOfMove(listBefore, place.list, press.itemId, nameOf(place.choice)));
    }
    case "moveSection": {
      const moved = sectionId({ place: press.section });
      const section = after.sections.find((listed) => sectionId(listed) === moved);
      const name = section && isolatedName(texts.headingOf(section));
      return name === undefined
        ? []
        : about("sections", textOfMove(sectionEntries(before), sectionEntries(after), moved, name));
    }
  }
};
