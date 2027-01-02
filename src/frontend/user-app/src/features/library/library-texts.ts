import type { ProblemCode } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { contactValueKinds } from "@/shared/library-view";
import type { ContactValueKind } from "@/shared/library-view";
import { dateTexts, formattedTexts, generalTexts, lineTexts, linkTexts } from "./field-texts";
import type { FieldTexts, TextsOfField } from "./field-texts";
import type {
  BulletField,
  ContactField,
  ContactFormValues,
  JobField,
  NewJobField,
  NewJobFormValues,
  ProfileField,
  RoleField,
  RoleFormValues,
} from "./item-values";
import { libraryLimits } from "./library-limits";

/**
 * The texts of the field errors of the profile.
 */
export const profileTexts = {
  fullName: lineTexts("nameRequired"),
  location: lineTexts(),
} as const satisfies FieldTexts<ProfileField>;

/**
 * The texts of the value of a contact, by what the value has to be.
 */
const valueTexts: Readonly<Record<ContactValueKind, TextsOfField>> = {
  email: {
    ...generalTexts,
    keys: {
      ...generalTexts.keys,
      Required: "emailRequired",
      InvalidEmail: "emailInvalid",
      TooLong: "emailInvalid",
      Invalid: "emailInvalid",
    },
  },
  phone: lineTexts("phoneRequired", libraryLimits.phone),
  link: linkTexts(),
};

/**
 * The texts of the field errors of a contact. Those of its value follow the kind of the contact.
 */
export const contactTexts = {
  type: generalTexts,
  label: lineTexts("labelRequired"),
  value: ({ type }) => valueTexts[contactValueKinds[type]],
} as const satisfies FieldTexts<ContactField, Pick<ContactFormValues, "type">>;

/**
 * The texts of the field errors of a stored job.
 */
export const jobTexts = {
  company: lineTexts("companyRequired"),
  description: lineTexts("unknown", libraryLimits.description),
} as const satisfies FieldTexts<JobField>;

/**
 * The texts of the field errors of a role.
 */
export const roleTexts = {
  title: lineTexts("titleRequired"),
  location: lineTexts(),
  start: ({ startYear }) => dateTexts({ year: startYear, required: "startRequired" }),
  end: ({ endYear }) => dateTexts({ year: endYear, required: "endRequired", tooEarly: "endBeforeStart" }),
} as const satisfies FieldTexts<RoleField, Pick<RoleFormValues, "startYear" | "endYear">>;

/**
 * The texts of the field errors of a new job: those of a job and those of its first role.
 */
export const newJobTexts = {
  ...jobTexts,
  "role.title": roleTexts.title,
  "role.location": roleTexts.location,
  "role.start": ({ role }) => roleTexts.start(role),
  "role.end": ({ role }) => roleTexts.end(role),
} as const satisfies FieldTexts<NewJobField, Pick<NewJobFormValues, "role">>;

/**
 * The texts of the field errors of a bullet.
 */
export const bulletTexts = formattedTexts("bulletRequired") satisfies FieldTexts<BulletField>;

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
  /** Gives the finished text of a problem code, and nothing for a code without one. */
  readonly problemText: (code: ProblemCode) => string | undefined;
}

/**
 * Gives the texts of the library for the problem codes of the server, in the active language. No code is ever shown.
 * The texts of the field errors are in the tables above, one for each form.
 *
 * @returns The function that turns a code into a text.
 */
export const useLibraryTexts = (): LibraryTexts => {
  const { t, language } = useTranslation("library");
  const { t: accountText } = useTranslation("account");
  const numbers = new Intl.NumberFormat(language);

  return {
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
