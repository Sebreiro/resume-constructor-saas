import type { FieldErrorCode } from "@/api";
import type { FieldError } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { firstYear, lastYear } from "@/shared/library-view";
import type { StartAndEndValues } from "./date-fields";
import { isYear } from "./field-rules";
import type { LibraryTextKey } from "./item-kind";
import { libraryLimits } from "./library-limits";

/**
 * The last part of the key of a field error that names the box beside two dates.
 */
type BoxErrorKey = "startForBox" | "endForBox";

/**
 * The last part of the key of any other field error. `unknown` and `emailInvalid` are texts of the `account` files,
 * every other one is a text of the `library` files.
 */
type PlainErrorKey =
  | "unknown"
  | "emailInvalid"
  | "nameRequired"
  | "companyRequired"
  | "titleRequired"
  | "labelRequired"
  | "emailRequired"
  | "phoneRequired"
  | "linkRequired"
  | "contactLinkInvalid"
  | "bulletLinkInvalid"
  | "bulletRequired"
  | "bulletTooMixed"
  | "tooLong"
  | "character"
  | "startRequired"
  | "endRequired"
  | "yearInvalid"
  | "endBeforeStart"
  | "summaryRequired"
  | "qualificationRequired"
  | "institutionRequired"
  | "groupNameRequired"
  | "skillRequired"
  | "languageRequired"
  | "levelRequired"
  | "projectRequired"
  | "certificationRequired"
  | "sectionTitleRequired"
  | "itemTitleRequired"
  | "yearMissing"
  | "expiresBeforeIssued";

/**
 * The name of a text of a field error. One that names a box comes with the key of the text beside that box, so the
 * error and the box have the same words.
 */
export type FieldErrorKey = PlainErrorKey | { readonly key: BoxErrorKey; readonly box: LibraryTextKey };

/**
 * The texts of one field.
 */
export interface TextsOfField {
  /** The text of each code of the server. A new code of the contract fails the type check until it is decided. */
  readonly keys: Readonly<Record<FieldErrorCode, FieldErrorKey>>;

  /** The greatest length of the field, which the text of a length names when the error has no number. */
  readonly maxLength: number;

  /**
   * The text for a length error with another number than the greatest length: a formatted text has a bound of its own
   * for its parts and its addresses. A field with one bound leaves it out.
   */
  readonly mixed?: PlainErrorKey;
}

/**
 * The table of the error texts of one kind of item: the texts of each of its fields. The same field can have other
 * texts in the table of another kind. A field whose texts depend on what the form holds has a function of its values.
 *
 * @typeParam Field - The fields, by the paths of their members in the request body: the server names an error by it.
 * @typeParam Values - What the fields of the form hold.
 */
export type FieldTexts<Field extends string, Values = unknown> = Readonly<
  Record<Field, TextsOfField | ((values: Values) => TextsOfField)>
>;

/**
 * The texts of a field that has none of its own.
 */
export const generalTexts: TextsOfField = {
  keys: { Required: "unknown", InvalidEmail: "unknown", TooShort: "unknown", TooLong: "unknown", Invalid: "unknown" },
  maxLength: libraryLimits.name,
};

/**
 * Gives the texts of a field that holds a text on one line.
 *
 * @param required - The text for an empty field; the general one for a field that may stay empty.
 * @param maxLength - The greatest length; the one of a name when absent.
 * @returns The texts.
 */
export const lineTexts = (
  required: PlainErrorKey = "unknown",
  maxLength: number = libraryLimits.name,
): TextsOfField => ({
  keys: { ...generalTexts.keys, Required: required, TooLong: "tooLong", Invalid: "character" },
  maxLength,
});

/**
 * Gives the texts of a field that holds a link address.
 *
 * @param invalid - The text for an address that is not allowed; the one that asks for a web address when absent.
 * @returns The texts.
 */
export const linkTexts = (invalid: PlainErrorKey = "contactLinkInvalid"): TextsOfField => {
  const { keys, maxLength } = lineTexts("linkRequired", libraryLimits.link);
  return { keys: { ...keys, Invalid: invalid }, maxLength };
};

/**
 * Gives the texts of a formatted text: of the text itself, and of an address in it.
 *
 * @param required - The text for an empty text; the general one for a text that may be missing.
 * @returns The texts of both fields.
 */
export const formattedTexts = (required?: PlainErrorKey) =>
  ({
    runs: { ...lineTexts(required, libraryLimits.bulletText), mixed: "bulletTooMixed" },
    "runs.link": linkTexts("bulletLinkInvalid"),
  }) as const satisfies FieldTexts<"runs" | "runs.link">;

/**
 * What the texts of a date depend on.
 */
interface DateCase {
  /** The chosen month of a date that may be missing; left out for a date that has to be there, which needs its year. */
  readonly month?: string;

  /** What the year field holds. */
  readonly year: string;

  /** The text for a missing date; the one of a month without a year when absent. */
  readonly required?: FieldErrorKey;

  /** The text for a date that lies before the one it follows; left out for a date that follows none. */
  readonly tooEarly?: PlainErrorKey;
}

/**
 * Gives the texts of a date. Two codes of the server have two meanings each, which what the fields hold tells apart: a
 * wrong date is a year that is none or a date that is too early, and a missing one can be a month without its year.
 *
 * @param date - What the fields hold, and the texts of the date.
 * @returns The texts.
 */
export const dateTexts = ({
  month = "",
  year,
  required = "yearMissing",
  tooEarly = "yearInvalid",
}: DateCase): TextsOfField => {
  const missing = month === "" ? required : "yearMissing";
  const keys = { ...generalTexts.keys, Required: missing, Invalid: isYear(year) ? tooEarly : "yearInvalid" } as const;
  return { ...generalTexts, keys };
};

/**
 * Gives the texts of two dates that may be missing, which name the box beside them.
 *
 * @param box - The key of the words beside the box, as the form shows them.
 * @returns The texts of both fields.
 */
export const dateRangeTexts = (box: LibraryTextKey) =>
  ({
    start: ({ startMonth, startYear }) =>
      dateTexts({ month: startMonth, year: startYear, required: { key: "startForBox", box } }),
    end: ({ endMonth, endYear }) =>
      dateTexts({
        month: endMonth,
        year: endYear,
        required: { key: "endForBox", box },
        tooEarly: "endBeforeStart",
      }),
  }) as const satisfies FieldTexts<"start" | "end", StartAndEndValues>;

/**
 * Gives the function that turns an error on a field of a form into a finished text in the active language: an error of
 * a check of the browser or of the server. No code is ever shown. A code the app does not know has the general text.
 *
 * @typeParam Field - The fields of the form.
 * @typeParam Values - What the fields of the form hold.
 * @param table - The texts of the kind of item.
 * @returns The function. It is given what the fields hold, because some texts depend on it.
 */
export const useFieldErrorText = <Field extends string, Values>(table: FieldTexts<Field, Values>) => {
  const { t, language } = useTranslation("library");
  const { t: accountText } = useTranslation("account");

  return (field: Field, { code, limit }: FieldError, values: Values): string => {
    const entry = table[field];
    const { keys, maxLength, mixed } = typeof entry === "function" ? entry(values) : entry;
    const known: Readonly<Partial<Record<string, FieldErrorKey>>> = keys;
    const isMixed = code === "TooLong" && limit !== undefined && limit !== maxLength;
    const key = (isMixed ? mixed : undefined) ?? known[code] ?? "unknown";

    if (typeof key === "object") {
      return t(`fieldError.${key.key}`, { box: t(key.box) });
    }
    if (key === "unknown" || key === "emailInvalid") {
      return accountText(`fieldError.${key}`);
    }
    return key === "yearInvalid"
      ? t("fieldError.yearInvalid", { min: firstYear, max: lastYear })
      : t(`fieldError.${key}`, { max: new Intl.NumberFormat(language).format(limit ?? maxLength) });
  };
};
