import type { FieldErrorCode, ProblemCode } from "@/api";
import type { FieldError } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { toSingleLine } from "./item-values";
import type {
  BulletField,
  ContactField,
  ContactFormValues,
  NewJobField,
  ProfileField,
  RoleField,
  RoleFormValues,
} from "./item-values";
import { libraryLimits } from "./library-limits";
import { readPartialDate } from "./partial-date";

/**
 * A field of any form of the library.
 */
export type LibraryField = ProfileField | ContactField | NewJobField | RoleField | BulletField;

/**
 * What the text of a field error depends on beside the field and the code.
 */
export type FieldErrorValues = Partial<Pick<ContactFormValues, "type"> & Pick<RoleFormValues, "endYear">>;

/**
 * The last part of the key of a field error. `unknown` is the general text of the `account` files, every other one
 * is a text of the `library` files.
 */
type FieldErrorKey =
  | "unknown"
  | "titleRequired"
  | "tooLong"
  | "character"
  | "startRequired"
  | "endRequired"
  | "yearInvalid"
  | "endBeforeStart";

type FieldTexts = Readonly<Record<FieldErrorCode, FieldErrorKey>>;

/**
 * The text of a code that has none of its own on a field. Every code of the contract has an entry here, so a new code
 * fails the type check until it is decided.
 */
const generalTexts: FieldTexts = {
  Required: "unknown",
  InvalidEmail: "unknown",
  TooShort: "unknown",
  TooLong: "unknown",
  Invalid: "unknown",
};

const lineTexts = (required: FieldErrorKey): FieldTexts => ({
  ...generalTexts,
  Required: required,
  TooLong: "tooLong",
  Invalid: "character",
});

const fieldTexts: Readonly<Partial<Record<LibraryField, FieldTexts>>> = {
  title: lineTexts("titleRequired"),
  location: lineTexts("unknown"),
  start: { ...generalTexts, Required: "startRequired", Invalid: "yearInvalid" },
  end: { ...generalTexts, Required: "endRequired", Invalid: "endBeforeStart" },
};

const keyOf = (field: LibraryField, code: FieldErrorCode, endYear: string): FieldErrorKey => {
  const key = (fieldTexts[field] ?? generalTexts)[code];
  const isYear = readPartialDate(toSingleLine(endYear)) !== undefined;
  return key === "endBeforeStart" && !isYear ? "yearInvalid" : key;
};

/**
 * What {@link useLibraryTexts} gives a form.
 */
export interface LibraryTexts {
  /** Gives the finished text of an error on a field: of a check of the browser or of the server. */
  readonly fieldErrorText: (field: LibraryField, error: FieldError, values?: FieldErrorValues) => string;

  /** Gives the finished text of a problem code; no code has one yet. */
  readonly problemText: (code: ProblemCode) => string | undefined;
}

/**
 * Gives the texts of the library forms for the codes of the server, in the active language. No code is ever shown.
 *
 * @returns The functions that turn a code into a text.
 */
export const useLibraryTexts = (): LibraryTexts => {
  const { t, language } = useTranslation("library");
  const { t: accountText } = useTranslation("account");
  const numbers = new Intl.NumberFormat(language);

  return {
    fieldErrorText: (field, { code, limit = libraryLimits.name }, { endYear = "" } = {}) => {
      const key = keyOf(field, code, endYear);
      if (key === "unknown") {
        return accountText("fieldError.unknown");
      }
      return key === "yearInvalid"
        ? t("fieldError.yearInvalid", { min: libraryLimits.firstYear, max: libraryLimits.lastYear })
        : t(`fieldError.${key}`, { max: numbers.format(limit) });
    },
    problemText: () => undefined,
  };
};
