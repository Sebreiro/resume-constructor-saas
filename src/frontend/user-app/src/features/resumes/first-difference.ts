import type { ResolvedContact, ResolvedResume, ResolvedRole, ResolvedSection, ResolvedSkill } from "@/shared/resume";

/**
 * A section or an item under one, or a contact of the head.
 */
type Part = ResolvedSection | ResolvedSection["items"][number] | ResolvedContact | ResolvedRole | ResolvedSkill;

/**
 * The name of the head of a resume as a place of the content.
 */
export const headPlace = "head";

/**
 * Gives the name of a section as a place of the content.
 *
 * @param section - The section.
 * @returns Its kind, or for an own section its id, because a resume can have several of them.
 */
export const placeOfSection = (section: ResolvedSection): string =>
  section.kind === "Own" ? section.id : section.kind;

const placeOf = (part: Part): string => ("kind" in part ? placeOfSection(part) : part.id);

const partsIn = (part: Part): readonly Part[] => {
  if ("items" in part) {
    return part.items;
  }
  if ("roles" in part) {
    return part.roles;
  }
  if ("bullets" in part) {
    return part.bullets;
  }
  return "skills" in part ? part.skills : [];
};

/**
 * The members that hold the parts under a part. They are compared by themselves.
 */
const listNames: ReadonlySet<string> = new Set(["contacts", "items", "roles", "bullets", "skills"]);

/**
 * Gives what a part says itself, without the parts under it, as one text. The value is plain JSON and is always built
 * in one way, so two parts that say the same give the same text.
 */
const ownTextOf = (part: object): string =>
  JSON.stringify(part, (name, value: unknown) => (listNames.has(name) ? undefined : value));

/**
 * Gives the last line of a part: the last one under it, or the part itself when nothing stands under it.
 */
const lastLineOf = (part: Part): Part => {
  const last = partsIn(part).at(-1);
  return last === undefined ? part : lastLineOf(last);
};

/**
 * Finds the first difference between two lists of parts, and in the parts under them.
 *
 * @param before - The parts before.
 * @param after - The parts now.
 * @param around - The place the list stands in.
 * @returns The place; nothing when the lists say the same.
 */
const differenceIn = (before: readonly Part[], after: readonly Part[], around: string): string | undefined => {
  for (const [index, part] of after.entries()) {
    const old = before[index];
    if (old !== part) {
      const place = placeOf(part);
      const isSame = old !== undefined && placeOf(old) === place && ownTextOf(old) === ownTextOf(part);
      const found = isSame ? differenceIn(partsIn(old), partsIn(part), place) : place;
      if (found !== undefined) {
        return found;
      }
    }
  }
  const last = after.at(-1);
  if (before.length <= after.length) {
    return undefined;
  }
  return last === undefined ? around : placeOf(lastLineOf(last));
};

/**
 * Finds the first place in the order of the page where a resume says something else than before. It reads the two
 * values alone, so it needs no word about what was pressed.
 *
 * - A part that is new, that stands elsewhere or whose own text has changed is the place itself.
 * - For a part that is gone it is the part that stands there now. When nothing of its list comes after it, it is the
 *   last line before the gap, and when the list is empty, what the list stood in.
 *
 * @param before - What the resume showed.
 * @param after - What it shows now.
 * @returns The id of an item, the name of a section ({@link placeOfSection}) or {@link headPlace}; nothing when both
 * say the same.
 */
export const firstDifference = (before: ResolvedResume, after: ResolvedResume): string | undefined => {
  if (ownTextOf(before.head) !== ownTextOf(after.head)) {
    return headPlace;
  }
  return (
    differenceIn(before.head.contacts, after.head.contacts, headPlace) ??
    differenceIn(before.sections, after.sections, headPlace)
  );
};
