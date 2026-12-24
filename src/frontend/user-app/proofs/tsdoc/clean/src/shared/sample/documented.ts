const splitWords = (text: string): readonly string[] => text.split(/\s+/).filter((word) => word.length > 0);

/**
 * Counts the words of a text.
 *
 * @param text - The text to split on white space.
 * @returns The number of words.
 */
export function countWords(text: string): number {
  return splitWords(text).length;
}

/**
 * Reads the first word of a text.
 *
 * @param text - The text to split on white space.
 * @returns The first word, or an empty text.
 */
export const firstWord = (text: string): string => splitWords(text)[0] ?? "";

/**
 * The most words a sample text holds.
 */
export const maxWords = 3;

/**
 * The words of a text in order.
 */
export type WordList = readonly string[];

/**
 * A word and how often it occurs; see {@link countWords}.
 */
export interface WordCount {
  readonly word: string;
  readonly count: number;
}

/**
 * Collects words.
 */
export class WordCounter {
  public readonly words: WordList = [];
}
