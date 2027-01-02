import type { TextRunRequestDto } from "@/api";
import type { TextRun } from "@/shared/formatted-text";

/**
 * Turns the runs of the module of formatted text into those of a request.
 *
 * @param runs - The runs of a text.
 * @returns The same text; a run without a link leaves the member out.
 */
export const toRunRequests = (runs: readonly TextRun[]): TextRunRequestDto[] =>
  runs.map(({ text, isBold, link }) => ({ text, bold: isBold, ...(link === undefined ? {} : { link }) }));
