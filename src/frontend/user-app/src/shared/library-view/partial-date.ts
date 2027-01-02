/**
 * The earliest year of a date. It is a copy of the constant of `PartialDate` in `Dates/` of the backend project
 * `ResumeConstructor.Core.Domain`, as {@link lastYear} is; the two sides change together.
 */
export const firstYear = 1900;

/**
 * The latest year of a date.
 */
export const lastYear = 2100;

/**
 * The months of a year in order, by the last part of their keys in the `library` texts.
 */
export const monthNames = [
  "january",
  "february",
  "march",
  "april",
  "may",
  "june",
  "july",
  "august",
  "september",
  "october",
  "november",
  "december",
] as const;

/**
 * A date as a person writes it in a resume: a year with an optional month. It is no moment, so it has no day and no
 * time zone. Its written form, which a request and an answer carry, is `YYYY-MM`, or `YYYY` without a month.
 */
export interface PartialDate {
  /** The year. */
  readonly year: number;

  /** The month, from 1 to 12; only the year is known when undefined. */
  readonly month: number | undefined;
}

const writtenForm = /^(\d{4})(?:-(0[1-9]|1[0-2]))?$/;

/**
 * Writes a date from the two fields of a form.
 *
 * @param year - The year, without blanks around it.
 * @param month - The month in two digits, or an empty text for a year alone.
 * @returns The written form of the date, which {@link readPartialDate} still has to accept.
 */
export const joinPartialDate = (year: string, month: string): string => (month === "" ? year : `${year}-${month}`);

/**
 * Reads a date from its written form by the server's rule. Nothing else is read as a date: no day, no blank, no month
 * of one digit, and no year outside the range of the server.
 *
 * @param written - The text.
 * @returns The date, or nothing when the text is none.
 */
export const readPartialDate = (written: string): PartialDate | undefined => {
  const [, yearDigits, monthDigits] = writtenForm.exec(written) ?? [];
  const year = Number(yearDigits);
  return year >= firstYear && year <= lastYear
    ? { year, month: monthDigits === undefined ? undefined : Number(monthDigits) }
    : undefined;
};

/**
 * Tells whether a date lies before another one by the server's rule. The months count only when both dates have one;
 * otherwise only the years are compared, so a date is never before another date of the same year.
 *
 * @param first - The written form of a date.
 * @param second - The written form of the other date.
 * @returns Whether the first date lies before the second; `false` when one of the texts is no date.
 */
export const isBefore = (first: string, second: string): boolean => {
  const [date, other] = [readPartialDate(first), readPartialDate(second)];
  if (date === undefined || other === undefined) {
    return false;
  }
  if (date.year !== other.year) {
    return date.year < other.year;
  }
  return date.month !== undefined && other.month !== undefined && date.month < other.month;
};
