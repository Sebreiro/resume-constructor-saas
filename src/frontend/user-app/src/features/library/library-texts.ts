import type { FieldErrorCode, ProblemCode } from "@/api";
import type { FieldError } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { contactValueKinds, toSingleLine } from "./item-values";
import type {
  BulletField,
  ContactField,
  ContactFormValues,
  ContactValueKind,
  NewJobField,
  ProfileField,
  RoleField,
  RoleFormValues,
} from "./item-values";
import { libraryLimits } from "./library-limits";
import { readPartialDate } from "./partial-date";

/**
 * A field of any form of the library, by the path of its member in the request body: the server names a field error
 * by it.
 */
export type LibraryField = ProfileField | ContactField | NewJobField | RoleField | BulletField;

/**
 * What the text of a field error depends on beside the field and the code. The values of a contact and of a role have
 * these members, so a form passes its values as they are.
 */
export type FieldErrorValues = Partial<Pick<ContactFormValues, "type"> & Pick<RoleFormValues, "endYear">>;

/**
 * The last part of the key of a field error. `unknown` and `emailInvalid` are texts of the `account` files, every
 * other one is a text of the `library` files.
 */
type FieldErrorKey =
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
  | "endBeforeStart";

/**
 * The text of each field code on one field, and the greatest length the field can have.
 */
type FieldTexts = Readonly<Record<FieldErrorCode, FieldErrorKey>> & { readonly maxLength: number };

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
  maxLength: libraryLimits.name,
};

/**
 * The texts of a field that holds a text on one line.
 */
const lineTexts = (required: FieldErrorKey, maxLength: number = libraryLimits.name): FieldTexts => ({
  ...generalTexts,
  Required: required,
  TooLong: "tooLong",
  Invalid: "character",
  maxLength,
});

const titleTexts = lineTexts("titleRequired");

const locationTexts = lineTexts("unknown");

const startTexts: FieldTexts = { ...generalTexts, Required: "startRequired", Invalid: "yearInvalid" };

const endTexts: FieldTexts = { ...generalTexts, Required: "endRequired", Invalid: "endBeforeStart" };

/**
 * The texts of every field but the value of a contact.
 */
const fieldTexts: Readonly<Record<Exclude<LibraryField, "value">, FieldTexts>> = {
  fullName: lineTexts("nameRequired"),
  location: locationTexts,
  type: generalTexts,
  label: lineTexts("labelRequired"),
  company: lineTexts("companyRequired"),
  description: lineTexts("unknown", libraryLimits.description),
  title: titleTexts,
  start: startTexts,
  end: endTexts,
  "role.title": titleTexts,
  "role.location": locationTexts,
  "role.start": startTexts,
  "role.end": endTexts,
  runs: lineTexts("bulletRequired", libraryLimits.bulletText),
  "runs.link": { ...lineTexts("linkRequired", libraryLimits.link), Invalid: "bulletLinkInvalid" },
};

/**
 * The texts of the value of a contact, by what the value has to be.
 */
const valueTexts: Readonly<Record<ContactValueKind, FieldTexts>> = {
  email: {
    ...generalTexts,
    Required: "emailRequired",
    InvalidEmail: "emailInvalid",
    TooLong: "emailInvalid",
    Invalid: "emailInvalid",
  },
  phone: lineTexts("phoneRequired", libraryLimits.phone),
  link: { ...lineTexts("linkRequired", libraryLimits.link), Invalid: "contactLinkInvalid" },
};

const textsOf = (field: LibraryField, type: FieldErrorValues["type"]): FieldTexts => {
  if (field === "value") {
    return type === undefined ? generalTexts : valueTexts[contactValueKinds[type]];
  }
  return fieldTexts[field];
};

const isYear = (text: string): boolean => readPartialDate(toSingleLine(text)) !== undefined;

/**
 * Picks the text of an error. Two codes of the server have two meanings each: a wrong end is a year that is none or
 * an end before the start, and a bullet that is too long has too much text or too many bold parts and links, which
 * the limit of the error tells. A code the app does not know has the general text.
 */
const keyOf = (texts: FieldTexts, { code, limit }: FieldError, endYear: string): FieldErrorKey => {
  const keys: Readonly<Partial<Record<string, FieldErrorKey | number>>> = texts;
  const key = keys[code];
  if (texts === fieldTexts.runs && code === "TooLong" && limit !== undefined && limit !== texts.maxLength) {
    return "bulletTooMixed";
  }
  if (key === "endBeforeStart" && !isYear(endYear)) {
    return "yearInvalid";
  }
  return typeof key === "string" ? key : "unknown";
};

/**
 * The text of each problem code. Every code of the contract has an entry, so a new code fails the type check here
 * until it is decided. A code with `undefined` has no text here and shows the common text of a failed request. What
 * `NotFound`, `ItemChanged`, `OrderChanged` and `LastRole` mean depends on what the user did, so the part of the page
 * that sent the request shows it. No library route answers the other codes without a text.
 */
const problemKeys: Readonly<Record<ProblemCode, "rateLimited" | "full" | undefined>> = {
  ListFull: "full",
  LibraryFull: "full",
  RateLimited: "rateLimited",
  ItemChanged: undefined,
  OrderChanged: undefined,
  LastRole: undefined,
  NotFound: undefined,
  ValidationFailed: undefined,
  NotSignedIn: undefined,
  RequestHeaderMissing: undefined,
  InvalidCredentials: undefined,
  EmailNotVerified: undefined,
  DocumentsChanged: undefined,
  LinkInvalid: undefined,
  PasswordAlreadySet: undefined,
  LastSignInMethod: undefined,
  GoogleSignUpExpired: undefined,
  GoogleAlreadyConnected: undefined,
};

/**
 * What {@link useLibraryTexts} gives a form.
 */
export interface LibraryTexts {
  /**
   * Gives the finished text of an error on a field: of a check of the browser or of the server. A form of a contact or
   * of a role passes its values, because the text of a value follows the kind and the text of an end follows its year.
   */
  readonly fieldErrorText: (field: LibraryField, error: FieldError, values?: FieldErrorValues) => string;

  /** Gives the finished text of a problem code, and nothing for a code without one. */
  readonly problemText: (code: ProblemCode) => string | undefined;
}

/**
 * Gives the texts of the library forms for the codes of the server, in the active language. No code is ever shown.
 * The two functions are what the shared form parts ask a form for.
 *
 * @returns The functions that turn a code into a text.
 */
export const useLibraryTexts = (): LibraryTexts => {
  const { t, language } = useTranslation("library");
  const { t: accountText } = useTranslation("account");
  const numbers = new Intl.NumberFormat(language);

  return {
    fieldErrorText: (field, error, { type, endYear = "" } = {}) => {
      const texts = textsOf(field, type);
      const key = keyOf(texts, error, endYear);
      if (key === "unknown" || key === "emailInvalid") {
        return accountText(`fieldError.${key}`);
      }
      return key === "yearInvalid"
        ? t("fieldError.yearInvalid", { min: libraryLimits.firstYear, max: libraryLimits.lastYear })
        : t(`fieldError.${key}`, { max: numbers.format(error.limit ?? texts.maxLength) });
    },
    problemText: (code) => {
      const limits = {
        list: numbers.format(libraryLimits.itemsInList),
        library: numbers.format(libraryLimits.itemsInLibrary),
      };
      const key = problemKeys[code];
      return key === "full" ? t("problem.full", limits) : key && accountText(`problem.${key}`);
    },
  };
};
