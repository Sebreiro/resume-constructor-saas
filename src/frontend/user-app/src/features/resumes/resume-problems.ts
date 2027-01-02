import { ApiHttpError } from "@/api";
import type { FieldErrorCode, ProblemCode } from "@/api";
import { requiredError } from "@/shared/forms";
import type { FieldError } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";

/**
 * The bounds of the resumes of an account, as the server has them. They are copies of the constants of `ResumeLimits`
 * in `Resumes/` of the backend project `ResumeConstructor.Core.Domain`; the two sides change together. The server
 * checks both again.
 */
const resumeLimits = { nameLength: 200, resumes: 200 } as const;

/**
 * A control character that is no white space, or half of a surrogate pair: what the server never stores.
 */
const refusedCharacter = /[^\P{Cc}\p{White_Space}]|\p{Cs}/u;

/**
 * Puts a typed name into the form the server stores: each stretch of white space becomes one space, and there is none
 * at both ends.
 *
 * @param typed - What the field holds, as the user typed it.
 * @returns The name; an empty text for blanks only.
 */
export const toStoredName = (typed: string): string =>
  typed
    .split(/\p{White_Space}+/u)
    .filter((word) => word !== "")
    .join(" ");

/**
 * Checks the name of a resume by the server's rules. The check is a convenience: the server checks the name again.
 *
 * @param typed - What the field holds, as the user typed it.
 * @returns The first broken rule, or nothing for a name that can be stored. Names may repeat, so that is no error.
 */
export const checkResumeName = (typed: string): FieldError | undefined => {
  const name = toStoredName(typed);
  if (name === "") {
    return requiredError;
  }
  if (refusedCharacter.test(name)) {
    return { code: "Invalid" };
  }
  return name.length > resumeLimits.nameLength ? { code: "TooLong", limit: resumeLimits.nameLength } : undefined;
};

/**
 * The text of each problem code. Every code of the contract has an entry, so a new code fails the type check here until
 * it is decided. A code with `undefined` has no text here and shows the common text of a failed request. What
 * `NotFound` and `ItemChanged` mean depends on what the user did, so the part of the page that sent the request shows
 * it. No route of the list answers the other codes without a text.
 */
const problemKeys = {
  DocumentsChanged: undefined,
  EmailNotVerified: undefined,
  GoogleAlreadyConnected: undefined,
  GoogleSignUpExpired: undefined,
  InvalidCredentials: undefined,
  ItemChanged: undefined,
  LastRole: undefined,
  LastSignInMethod: undefined,
  LibraryFull: undefined,
  LinkInvalid: undefined,
  ListFull: "full",
  NotFound: undefined,
  NotSignedIn: undefined,
  OrderChanged: undefined,
  PasswordAlreadySet: undefined,
  RateLimited: "rateLimited",
  RequestHeaderMissing: undefined,
  ValidationFailed: undefined,
} as const satisfies Record<ProblemCode, string | undefined>;

/**
 * What {@link useResumeTexts} gives the forms of the list.
 */
export interface ResumeTexts {
  /** Gives the finished text of a problem code, and nothing for a code without one. */
  readonly problemText: (code: ProblemCode) => string | undefined;

  /** Gives the finished text of an error on the name, of the check of the browser or of the server. */
  readonly nameErrorText: (error: FieldError) => string;
}

/**
 * Gives the texts of the list of the resumes for the codes of the server, in the active language. No code is ever
 * shown.
 *
 * @returns The two functions that turn a code into a text.
 */
export const useResumeTexts = (): ResumeTexts => {
  const { t, language } = useTranslation("resumes");
  const { t: libraryText } = useTranslation("library");
  const { t: accountText } = useTranslation("account");
  const numberText = (value: number): string => new Intl.NumberFormat(language).format(value);

  return {
    problemText: (code) => {
      const key = problemKeys[code];
      return key === "full"
        ? t("problem.full", { max: numberText(resumeLimits.resumes) })
        : key && accountText(`problem.${key}`);
    },
    nameErrorText: ({ code, limit = resumeLimits.nameLength }) => {
      const texts: Readonly<Partial<Record<FieldErrorCode, string>>> = {
        Required: t("fieldError.nameRequired"),
        TooLong: libraryText("fieldError.tooLong", { max: numberText(limit) }),
        Invalid: libraryText("fieldError.character"),
      };
      return texts[code] ?? accountText("fieldError.unknown");
    },
  };
};

/**
 * Reads the problem code of an error.
 *
 * @param error - What a call rejected with.
 * @returns The code; nothing for an error without one.
 */
export const problemCodeOf = (error: unknown): ProblemCode | undefined =>
  error instanceof ApiHttpError ? error.code : undefined;
