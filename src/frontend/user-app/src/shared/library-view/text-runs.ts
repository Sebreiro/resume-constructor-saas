import type { TextRunResponseDto } from "@/api";
import type { TextRun } from "@/shared/formatted-text";

/**
 * Turns the stored runs of a bullet into those of the module of formatted text. No sign of a text is read as code, and
 * an address stays as it is stored: the module checks it each time it shows one.
 *
 * @param stored - The runs as an answer of the server carries them. A run without a link has none or null.
 * @returns The same text.
 */
export const toTextRuns = (stored: readonly TextRunResponseDto[]): TextRun[] =>
  stored.map(({ text, bold, link }) => ({ text, isBold: bold, link: link ?? undefined }));
