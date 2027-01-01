import type { TextRun } from "./text-run";

const blank = " ";

const whiteSpace = /\p{White_Space}/u;

/**
 * Cuts runs into runs of one sign each. Every sign of white space, also a line break, becomes a space.
 * A sign of several code points, such as some emoji, is cut too and is whole again when the signs are joined.
 */
const toSigns = (runs: readonly TextRun[]): TextRun[] =>
  runs.flatMap((run) => Array.from(run.text, (sign) => ({ ...run, text: whiteSpace.test(sign) ? blank : sign })));

/**
 * Keeps the first space of each stretch of spaces and drops the spaces at both ends.
 */
const withSingleBlanks = (signs: readonly TextRun[]): TextRun[] => {
  const kept = signs.filter(({ text }, index) => text !== blank || (signs[index - 1]?.text ?? blank) !== blank);
  return kept.at(-1)?.text === blank ? kept.slice(0, -1) : kept;
};

/**
 * Takes bold away from a space beside a sign that is not bold, because nobody can see a bold space.
 */
const withoutBoldEdges = (signs: readonly TextRun[]): TextRun[] =>
  signs.map((sign, index) => {
    const isInside = signs[index - 1]?.isBold === true && signs[index + 1]?.isBold === true;
    return sign.text === blank ? { ...sign, isBold: sign.isBold && isInside } : sign;
  });

const join = (signs: readonly TextRun[]): TextRun[] => {
  const runs: TextRun[] = [];
  for (const sign of signs) {
    const last = runs.at(-1);
    if (last?.isBold === sign.isBold && last.link === sign.link) {
      runs[runs.length - 1] = { ...last, text: last.text + sign.text };
    } else {
      runs.push(sign);
    }
  }
  return runs;
};

/**
 * Gives the one canonical form of a text, as the server makes it before it stores a text: white space is single
 * spaces with none at the ends, no run is empty, neighbours have different marks, and a space beside a sign that is
 * not bold is not bold. So two texts that look the same have equal runs. No sign is interpreted, and no limit is
 * checked.
 *
 * @param runs - The runs of the text, as they were typed.
 * @returns The runs of the canonical form; no run for a text of blanks only.
 */
export const toCanonicalRuns = (runs: readonly TextRun[]): TextRun[] =>
  join(withoutBoldEdges(withSingleBlanks(toSigns(runs))));

/**
 * Tells whether two texts say and look the same: whether their canonical forms have the same runs.
 *
 * @param first - The runs of one text.
 * @param second - The runs of the other text.
 * @returns Whether both texts have the same words, the same bold words and the same links.
 */
export const haveSameText = (first: readonly TextRun[], second: readonly TextRun[]): boolean => {
  const firstRuns = toCanonicalRuns(first);
  const secondRuns = toCanonicalRuns(second);
  return (
    firstRuns.length === secondRuns.length &&
    firstRuns.every((run, index) => {
      const other = secondRuns[index];
      return run.text === other?.text && run.isBold === other.isBold && run.link === other.link;
    })
  );
};
