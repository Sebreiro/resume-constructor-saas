/**
 * Checks the translation files of a folder: every language has the same files and the same keys as English, no text
 * is empty, and a text carries the same placeholders as the English text of its key.
 *
 * @param root - The app folder to check.
 * @returns One message per problem.
 */
export const checkTranslations = (root: string): readonly string[] => [
  `${root}: the translation check is not written yet`,
];
