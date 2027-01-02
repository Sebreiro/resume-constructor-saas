import { isSafeLink, isSafeWebLink, toCanonicalRuns } from "@/shared/formatted-text";
import { checkEmail, requiredError } from "@/shared/forms";
import type { FieldError, FieldErrorsOf } from "@/shared/forms";
import { contactValueKinds, toContactRequest, toRoleRequest, toSingleLine } from "./item-values";
import type {
  BulletField,
  BulletFormValues,
  ContactField,
  ContactFormValues,
  ContactValueKind,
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
export const checkProfile = ({ fullName, location }: ProfileFormValues): FieldErrorsOf<ProfileField> =>
  errorsOf({
    fullName: checkRequiredLine(fullName, libraryLimits.name),
    location: checkOptionalLine(location, libraryLimits.name),
  });

/**
 * Checks what the fields of a job hold by the server's rules.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkJob = ({ company, description }: JobFormValues): FieldErrorsOf<JobField> =>
  errorsOf({
    company: checkRequiredLine(company, libraryLimits.name),
    description: checkOptionalLine(description, libraryLimits.description),
  });

/**
 * Checks what the fields of a new job hold: the job by {@link checkJob} and its first role by {@link checkRole}.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkNewJob = (values: NewJobFormValues): FieldErrorsOf<NewJobField> => {
  const role = checkRole(values.role);
  return errorsOf({
    ...checkJob(values),
    "role.title": role.title,
    "role.location": role.location,
    "role.start": role.start,
    "role.end": role.end,
  });
};

const isAllowedBy = (rule: (address: string) => boolean, address: string): boolean =>
  rule(address) && !refusedCharacter.test(address);

const checkWebLink = (address: string): FieldError | undefined => {
  if (address === "") {
    return requiredError;
  }
  return (
    checkLength(address.length, libraryLimits.link) ?? (isAllowedBy(isSafeWebLink, address) ? undefined : invalidError)
  );
};

/**
 * The check of each kind of value, on the value a request would carry.
 */
const valueChecks: Readonly<Record<ContactValueKind, (value: string) => FieldError | undefined>> = {
  email: (value) => checkEmail(value) ?? (refusedCharacter.test(value) ? { code: "InvalidEmail" } : undefined),
  phone: (value) => checkRequiredLine(value, libraryLimits.phone),
  link: checkWebLink,
};

/**
 * Checks what the fields of a contact hold by the server's rules. The kind says what the value has to be. A link
 * address gets `https://` before the check when it has no scheme, and only the kind "Other" has a label.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkContact = (values: ContactFormValues): FieldErrorsOf<ContactField> =>
  errorsOf({
    label: values.type === "Other" ? checkRequiredLine(values.label, libraryLimits.name) : undefined,
    value: valueChecks[contactValueKinds[values.type]](toContactRequest(values).value),
  });

const lengthOf = (texts: readonly string[]): number => texts.reduce((length, text) => length + text.length, 0);

const checkBulletLinks = (links: readonly string[]): FieldError | undefined =>
  checkLength(Math.max(0, ...links.map(({ length }) => length)), libraryLimits.link) ??
  (links.every((link) => isAllowedBy(isSafeLink, link)) ? undefined : invalidError);

/**
 * Checks the text of a bullet by the server's rules, in the server's order. The lengths are counted on the canonical
 * form of the text. A text that is too long has the limit of its length, and one with too many bold parts and links
 * has the limit of the runs or of the characters with the addresses, so the two can be told apart.
 *
 * @param values - What the field holds.
 * @returns The first broken rule: of the text as `runs`, or of an address in it as `runs.link`.
 */
export const checkBullet = ({ runs }: Pick<BulletFormValues, "runs">): FieldErrorsOf<BulletField> => {
  if (runs.some(({ text }) => refusedCharacter.test(text))) {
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
  const linkError = checkBulletLinks(links);
  if (textError === undefined && linkError !== undefined) {
    return { "runs.link": linkError };
  }
  return errorsOf({
    runs: textError ?? checkLength(textLength + lengthOf(links), libraryLimits.bulletCharacters),
  });
};
