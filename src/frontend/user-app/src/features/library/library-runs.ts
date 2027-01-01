import type { TextRunRequestDto, TextRunResponseDto } from "@/api";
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

/**
 * Turns the runs of the module of formatted text into those of a request.
 *
 * @param runs - The runs of a text.
 * @returns The same text; a run without a link leaves the member out.
 */
export const toRunRequests = (runs: readonly TextRun[]): TextRunRequestDto[] =>
  runs.map(({ text, isBold, link }) => ({ text, bold: isBold, ...(link === undefined ? {} : { link }) }));
