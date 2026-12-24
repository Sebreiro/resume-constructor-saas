const joinWords = (first: string, second: string, third: string, fourth: string): string =>
  [first, second, third, fourth].join(" ");

/**
 * The same greeting as Prettier prints it: a 2-space indent, and the long call wrapped at 120 characters.
 */
export const greeting = joinWords(
  "Hello there, reader of this sample",
  "the frontend formats",
  "every file",
  "with Prettier",
);
