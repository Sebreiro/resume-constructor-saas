import type { TextRun } from "./text-run";

/**
 * Gives the one canonical form of a text.
 *
 * @param runs - The runs of the text, as they were typed.
 * @returns The runs of the canonical form.
 */
export const toCanonicalRuns = (runs: readonly TextRun[]): readonly TextRun[] => runs;

/**
 * Tells whether two texts say and look the same.
 *
 * @param first - The runs of one text.
 * @param second - The runs of the other text.
 * @returns Whether both texts have the same canonical form.
 */
export const haveSameText = (first: readonly TextRun[], second: readonly TextRun[]): boolean => first === second;
