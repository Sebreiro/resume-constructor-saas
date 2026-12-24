const joinWords = (first: string, second: string, third: string, fourth: string): string =>
    [first, second, third, fourth].join(" ");

/**
 * A greeting written with a 4-space indent and a call longer than 120 characters, which Prettier wraps.
 */
export const greeting = joinWords("Hello there, reader of this sample", "the frontend formats", "every file", "with Prettier");
