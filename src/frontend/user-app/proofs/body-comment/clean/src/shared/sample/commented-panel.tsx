// A comment outside every function body passes.
const greeting = "Hello"; // a trailing comment outside every function body passes too

/**
 * Joins two words with a space. TSDoc above a function passes.
 *
 * @param first - The first word.
 * @param second - The second word.
 * @returns The joined words.
 */
export const joinWords = (first: string, second: string): string => `${first} ${second}`;

/**
 * A panel that greets the reader.
 *
 * @returns The panel.
 */
export const CommentedPanel = () => (
  <section>
    <p>{joinWords(greeting, "reader")}</p>
  </section>
);
