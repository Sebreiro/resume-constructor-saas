/**
 * Joins two words with a space.
 *
 * @param first - The first word.
 * @param second - The second word.
 * @returns The joined words.
 */
export const joinWords = (first: string, second: string): string => {
  // a line comment inside a function body
  return `${first} ${second}`;
};

/**
 * A panel that greets the reader.
 *
 * @returns The panel.
 */
export const CommentedPanel = () => (
  <section>
    {/* a JSX comment inside a component body */}
    <p>{joinWords("Hello", "reader")}</p>
  </section>
);
