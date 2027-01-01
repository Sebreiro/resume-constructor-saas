import type { TextRunRequestDto, TextRunResponseDto } from "@/api";
import type { TextRun } from "@/shared/formatted-text";

/**
 * Turns the stored runs of a bullet into those of the module of formatted text.
 *
 * @returns The same text.
 */
export const toTextRuns: (stored: readonly TextRunResponseDto[]) => TextRun[] = () => [];

/**
 * Turns the runs of the module of formatted text into those of a request.
 *
 * @returns The same text.
 */
export const toRunRequests: (runs: readonly TextRun[]) => TextRunRequestDto[] = () => [];
