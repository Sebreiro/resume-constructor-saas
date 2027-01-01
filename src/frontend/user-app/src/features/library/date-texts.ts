/**
 * Gives the texts of the dates of the library, without behaviour yet.
 *
 * @returns The functions that turn the written form of a date into a text.
 */
export const useDateTexts = () => ({
  dateText: (_written: string): string => "",
  rangeText: (_start: string, _end: string | null | undefined): string => "",
});
