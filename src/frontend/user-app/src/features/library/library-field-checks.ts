import { checkEmail } from "@/shared/forms";
import type { FieldError, FieldErrorsOf } from "@/shared/forms";
import { contactValueKinds, isBefore } from "@/shared/library-view";
import type { ContactValueKind } from "@/shared/library-view";
import {
  checkOptionalLine,
  checkRequiredDate,
  checkRequiredLine,
  checkRequiredText,
  checkRequiredWebLink,
  errorsOf,
  hasRefusedCharacter,
  invalidError,
} from "./field-rules";
import { toContactRequest, toRoleRequest } from "./item-values";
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
    start: checkRequiredDate(values.startYear, start),
    end:
      end === undefined
        ? undefined
        : (checkRequiredDate(values.endYear, end) ?? (isBefore(end, start) ? invalidError : undefined)),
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

/**
 * The check of each kind of value, on the value a request would carry.
 */
const valueChecks: Readonly<Record<ContactValueKind, (value: string) => FieldError | undefined>> = {
  email: (value) => checkEmail(value) ?? (hasRefusedCharacter(value) ? { code: "InvalidEmail" } : undefined),
  phone: (value) => checkRequiredLine(value, libraryLimits.phone),
  link: checkRequiredWebLink,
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

/**
 * Checks the text of a bullet by {@link checkRequiredText}.
 *
 * @param values - What the field holds.
 * @returns The first broken rule: of the text as `runs`, or of an address in it as `runs.link`.
 */
export const checkBullet = ({ runs }: Pick<BulletFormValues, "runs">): FieldErrorsOf<BulletField> =>
  checkRequiredText(runs);
