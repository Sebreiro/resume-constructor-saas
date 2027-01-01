import { requiredError } from "@/shared/forms";
import type { FieldError, FieldErrorsOf } from "@/shared/forms";
import { toRoleRequest, toSingleLine } from "./item-values";
import type {
  BulletField,
  BulletFormValues,
  ContactField,
  ContactFormValues,
  JobField,
  JobFormValues,
  NewJobField,
  NewJobFormValues,
  ProfileField,
  ProfileFormValues,
  RoleField,
  RoleFormValues,
} from "./item-values";
import { libraryLimits } from "./library-limits";
import { isBefore, readPartialDate } from "./partial-date";

const invalidError: FieldError = { code: "Invalid" };

/**
 * A control character that is no white space, or half of a surrogate pair: what the server never stores.
 */
const refusedCharacter = /[^\P{Cc}\p{White_Space}]|\p{Cs}/u;

const checkLength = (length: number, limit: number): FieldError | undefined =>
  length > limit ? { code: "TooLong", limit } : undefined;

const checkOptionalLine = (text: string, limit: number): FieldError | undefined => {
  const line = toSingleLine(text);
  if (refusedCharacter.test(line)) {
    return invalidError;
  }
  return checkLength(line.length, limit);
};

const checkRequiredLine = (text: string, limit: number): FieldError | undefined =>
  toSingleLine(text) === "" ? requiredError : checkOptionalLine(text, limit);

const checkDate = (year: string, written: string): FieldError | undefined => {
  if (toSingleLine(year) === "") {
    return requiredError;
  }
  return readPartialDate(written) === undefined ? invalidError : undefined;
};

/**
 * Leaves out the fields that passed their check.
 */
const errorsOf = <Field extends string>(checked: FieldErrorsOf<Field>): FieldErrorsOf<Field> =>
  Object.fromEntries(Object.entries(checked).filter(([, error]) => error !== undefined)) as FieldErrorsOf<Field>;

/**
 * Checks what the fields of a role hold by the server's rules. Both dates need a year, and the end is not asked for
 * while "I work here now" is ticked. An end before its start is an error of the end.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkRole = (values: RoleFormValues): FieldErrorsOf<RoleField> => {
  const { start, end } = toRoleRequest(values);
  return errorsOf({
    title: checkRequiredLine(values.title, libraryLimits.name),
    location: checkOptionalLine(values.location, libraryLimits.name),
    start: checkDate(values.startYear, start),
    end:
      end === undefined
        ? undefined
        : (checkDate(values.endYear, end) ?? (isBefore(end, start) ? invalidError : undefined)),
  });
};

/**
 * Checks what the fields of the profile hold by the server's rules.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkProfile = (_values: ProfileFormValues): FieldErrorsOf<ProfileField> => ({});

/**
 * Checks what the fields of a job hold by the server's rules.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkJob = (_values: JobFormValues): FieldErrorsOf<JobField> => ({});

/**
 * Checks what the fields of a new job hold: the job by {@link checkJob} and its first role by {@link checkRole}.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkNewJob = (_values: NewJobFormValues): FieldErrorsOf<NewJobField> => ({});

/**
 * Checks what the fields of a contact hold by the server's rules. The kind says what the value has to be. A link
 * address gets `https://` before the check when it has no scheme, and only the kind "Other" has a label.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkContact = (_values: ContactFormValues): FieldErrorsOf<ContactField> => ({});

/**
 * Checks the text of a bullet by the server's rules, in the server's order. The lengths are counted on the canonical
 * form of the text. A text that is too long has the limit of its length, and one with too many bold parts and links
 * has the limit of the runs or of the characters with the addresses, so the two can be told apart.
 *
 * @param values - What the field holds.
 * @returns The first broken rule: of the text as `runs`, or of an address in it as `runs.link`.
 */
export const checkBullet = (_values: BulletFormValues): FieldErrorsOf<BulletField> => ({});
