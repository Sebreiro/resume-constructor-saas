export function countWords(text: string): number {
  return text.split(/\s+/).filter((word) => word.length > 0).length;
}

export const firstWord = (text: string): string => text.split(/\s+/)[0] ?? "";

export const maxWords = 3;

export type WordList = readonly string[];

export interface WordCount {
  readonly word: string;
  readonly count: number;
}

export class WordCounter {
  public readonly words: WordList = [];
}
