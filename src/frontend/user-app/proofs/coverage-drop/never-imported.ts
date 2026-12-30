/**
 * The size class of a word length.
 */
export type WordLengthClass = "empty" | "short" | "medium" | "long" | "very long";

/**
 * A source file no test imports. The coverage proof measures it together with `src/shared/ui/`, so its lines count
 * as uncovered and the lines of that measured set fall below the 90% line threshold, which fails the coverage run.
 * The app's own coverage set is larger: there, one untested file of this size does not fail the run by itself.
 *
 * @param word - The word to measure.
 * @returns The size class of the word's length.
 */
export const classifyWordLength = (word: string): WordLengthClass => {
  const length = [...word.trim()].length;
  if (length === 0) {
    return "empty";
  }
  if (length < 4) {
    return "short";
  }
  if (length < 8) {
    return "medium";
  }
  if (length < 14) {
    return "long";
  }
  return "very long";
};

/**
 * Counts the words of each size class in a text.
 *
 * @param text - The text to split on white space.
 * @returns The number of words per size class.
 */
export const countWordLengthClasses = (text: string): Readonly<Record<WordLengthClass, number>> => {
  const counts: Record<WordLengthClass, number> = {
    empty: 0,
    short: 0,
    medium: 0,
    long: 0,
    "very long": 0,
  };
  const words = text.split(/\s+/).filter((word) => word.length > 0);
  for (const word of words) {
    const lengthClass = classifyWordLength(word);
    counts[lengthClass] += 1;
  }
  return counts;
};

/**
 * Picks the longest word of a text; the first one wins a tie.
 *
 * @param text - The text to split on white space.
 * @returns The longest word, or `undefined` for a text with no word.
 */
export const longestWord = (text: string): string | undefined => {
  let longest: string | undefined;
  for (const word of text.split(/\s+/)) {
    if (word.length === 0) {
      continue;
    }
    if (longest === undefined || word.length > longest.length) {
      longest = word;
    }
  }
  return longest;
};
