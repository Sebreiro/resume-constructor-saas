import { requiredError } from "@/shared/forms";
import type { FieldError, FieldErrorsOf } from "@/shared/forms";
import { toRoleRequest, toSingleLine } from "./item-values";
import type { RoleField, RoleFormValues } from "./item-values";
import { libraryLimits } from "./library-limits";
import { isBefore, readPartialDate } from "./partial-date";

const invalidError: FieldError = { code: "Invalid" };

/**
 * A control character that is no white space, or half of a surrogate pair: what the server never stores.
 */
const refusedCharacter = /[^\P{Cc}\p{White_Space}]|\p{Cs}/u;

const checkOptionalLine = (text: string, limit: number): FieldError | undefined => {
  const line = toSingleLine(text);
  if (refusedCharacter.test(line)) {
    return invalidError;
  }
  return line.length > limit ? { code: "TooLong", limit } : undefined;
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
