/**
 * Puts a name that a user typed between the two signs that keep its direction to itself, for a sentence with the name
 * in it: a question or an announcement. So a name of Arabic or Hebrew letters reads from right to left up to its end,
 * and turns no word or sign of the sentence around it. Nobody sees the signs, and they are never stored or sent.
 *
 * A name that stands alone takes none, such as the one of a button, a link, a title or a card.
 *
 * @param name - The name, as it was typed.
 * @returns The name between the signs.
 */
export const isolatedName = (name: string): string => `\u2068${name}\u2069`;
