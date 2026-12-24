/**
 * Reads the last word of a text.
 *
 * @param text the text, with the parameter name and its description not joined by a hyphen.
 * @returns The last word, or an empty text.
 */
export const lastWord = (text: string): string => text.split(/\s+/).at(-1) ?? "";
