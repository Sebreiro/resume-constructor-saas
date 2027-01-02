import { isSafeLink, isSafeWebLink, toCanonicalRuns } from "@/shared/formatted-text";
import type { TextRun } from "@/shared/formatted-text";
import { requiredError } from "@/shared/forms";
import type { FieldError, FieldErrorsOf } from "@/shared/forms";
import { toSingleLine } from "./item-values";
import { libraryLimits } from "./library-limits";
import { readPartialDate } from "./partial-date";

/**
 * The error of a value that is wrong in another way than by its length.
 */
export const invalidError: FieldError = { code: "Invalid" };

/**
 * A control character that is no white space, or half of a surrogate pair: what the server never stores.
 */
const refusedCharacter = /[^\P{Cc}\p{White_Space}]|\p{Cs}/u;

/**
 * Tells whether a text holds a character the server never stores.
 *
 * @param text - The text.
 * @returns Whether it has such a character.
 */
export const hasRefusedCharacter = (text: string): boolean => refusedCharacter.test(text);

/**
 * Leaves out the fields that passed their check.
 *
 * @typeParam Field - The fields of a form.
 * @param checked - The result of each check.
 * @returns The errors alone.
 */
export const errorsOf = <Field extends string>(checked: FieldErrorsOf<Field>): FieldErrorsOf<Field> =>
  Object.fromEntries(Object.entries(checked).filter(([, error]) => error !== undefined)) as FieldErrorsOf<Field>;

const checkLength = (length: number, limit: number): FieldError | undefined =>
  length > limit ? { code: "TooLong", limit } : undefined;

/**
 * Checks a text on one line that may be missing.
 *
 * @param text - What the field holds, as the user typed it.
 * @param limit - The greatest length of the line.
 * @returns The first broken rule.
 */
export const checkOptionalLine = (text: string, limit: number): FieldError | undefined => {
  const line = toSingleLine(text);
  return hasRefusedCharacter(line) ? invalidError : checkLength(line.length, limit);
};

/**
 * Checks a text on one line that has to be there. Blanks alone are no text.
 *
 * @param text - What the field holds, as the user typed it.
 * @param limit - The greatest length of the line.
 * @returns The first broken rule.
 */
export const checkRequiredLine = (text: string, limit: number): FieldError | undefined =>
  toSingleLine(text) === "" ? requiredError : checkOptionalLine(text, limit);

/**
 * Tells whether a year field holds a year that the server takes.
 *
 * @param text - What the field holds, as the user typed it.
 * @returns Whether it is one.
 */
export const isYear = (text: string): boolean => readPartialDate(toSingleLine(text)) !== undefined;

/**
 * Checks a date that has to be there. It needs a year, and a month is never asked for.
 *
 * @param year - What the year field holds, as the user typed it.
 * @param written - The written form of the date with its month.
 * @returns The first broken rule.
 */
export const checkRequiredDate = (year: string, written: string): FieldError | undefined => {
  if (toSingleLine(year) === "") {
    return requiredError;
  }
  return readPartialDate(written) === undefined ? invalidError : undefined;
};

const isAllowedBy = (rule: (address: string) => boolean, address: string): boolean =>
  rule(address) && !hasRefusedCharacter(address);

/**
 * Checks the address of a web page that has to be there.
 *
 * @param address - The address a request would carry.
 * @returns The first broken rule.
 */
export const checkRequiredWebLink = (address: string): FieldError | undefined => {
  if (address === "") {
    return requiredError;
  }
  return (
    checkLength(address.length, libraryLimits.link) ?? (isAllowedBy(isSafeWebLink, address) ? undefined : invalidError)
  );
};

const lengthOf = (texts: readonly string[]): number => texts.reduce((length, text) => length + text.length, 0);

const checkTextLinks = (links: readonly string[]): FieldError | undefined =>
  checkLength(Math.max(0, ...links.map(({ length }) => length)), libraryLimits.link) ??
  (links.every((link) => isAllowedBy(isSafeLink, link)) ? undefined : invalidError);

/**
 * Checks a formatted text that has to be there by the server's rules, in the server's order. The lengths are counted on
 * the canonical form of the text. A text that is too long has the limit of its length, and one with too many bold parts
 * and links has the limit of the runs or of the characters with the addresses, so the two can be told apart.
 *
 * @param runs - The runs of the text, as they were typed.
 * @returns The first broken rule: of the text as `runs`, or of an address in it as `runs.link`.
 */
export const checkRequiredText = (runs: readonly TextRun[]): FieldErrorsOf<"runs" | "runs.link"> => {
  if (runs.some(({ text }) => hasRefusedCharacter(text))) {
    return { runs: invalidError };
  }
  const canonical = toCanonicalRuns(runs);
  if (canonical.length === 0) {
    return { runs: requiredError };
  }
  const links = canonical.flatMap(({ link }) => link ?? []);
  const textLength = lengthOf(canonical.map(({ text }) => text));
  const textError =
    checkLength(textLength, libraryLimits.bulletText) ?? checkLength(canonical.length, libraryLimits.bulletRuns);
  const linkError = checkTextLinks(links);
  if (textError === undefined && linkError !== undefined) {
    return { "runs.link": linkError };
  }
  return errorsOf({
    runs: textError ?? checkLength(textLength + lengthOf(links), libraryLimits.bulletCharacters),
  });
};
