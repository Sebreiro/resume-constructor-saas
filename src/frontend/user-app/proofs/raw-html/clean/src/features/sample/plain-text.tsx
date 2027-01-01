/**
 * Shows a text a user typed as a React element, so a sign of the text that looks like markup stays a sign.
 *
 * @param props - The text to show.
 * @returns The paragraph with the text.
 */
export const PlainText = ({ text }: { readonly text: string }) => <p>{text}</p>;
