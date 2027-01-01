import type { RefObject } from "react";
import type { ErrorLines } from "@/shared/forms";
import { joinPartialDate } from "./partial-date";

/**
 * The props of a group of fields of a library form. The group holds no state and runs no check, so the same group can
 * stand in more than one form.
 *
 * @typeParam Values - What the fields hold, as the user typed it.
 * @typeParam Field - The fields, by the names of the members of the request body.
 * @typeParam Inputs - The elements that take focus after a failed submit; a text input for each field when absent.
 */
export interface FieldGroupProps<
  Values,
  Field extends string,
  Inputs = Readonly<Record<Field, RefObject<HTMLInputElement | null>>>,
> {
  /** What the fields hold. */
  readonly values: Values;

  /** The element of each field. */
  readonly inputs: Inputs;

  /** Gives the error line of a field as the props of its shared field. */
  readonly lineOf: ErrorLines<Field>["lineOf"];

  /** Called with the changed values, and with the fields whose error lines no longer hold. */
  readonly onChange: (change: Partial<Values>, changedFields: readonly Field[]) => void;
}

/**
 * Puts a text on one line as the server does before it stores a text: each stretch of white space becomes one space,
 * and there is none at both ends.
 *
 * @param text - The text, as it was typed.
 * @returns The text on one line; an empty text for blanks only.
 */
export const toSingleLine = (text: string): string => text.replace(/\p{White_Space}+/gu, " ").replace(/^ | $/g, "");

/**
 * Builds a member of a request that is left out while its field is empty.
 */
const optionalMember = <Name extends string>(name: Name, text: string): Partial<Record<Name, string>> => {
  const value = toSingleLine(text);
  return value === "" ? {} : ({ [name]: value } as Record<Name, string>);
};

/**
 * The fields of a role in the order of the form. The error of a date belongs to its year field.
 */
export const roleFields = ["title", "location", "start", "end"] as const;

/**
 * A field of a role, by the name of its member in the request body.
 */
export type RoleField = (typeof roleFields)[number];

/**
 * What the fields of a role hold, as the user typed it. A month is two digits, or an empty text for none.
 */
export interface RoleFormValues {
  /** The title. */
  readonly title: string;

  /** The place of work. */
  readonly location: string;

  /** The chosen month of the start. */
  readonly startMonth: string;

  /** The year of the start. */
  readonly startYear: string;

  /** Whether "I work here now" is ticked. The two end fields keep what they hold, and it does not count. */
  readonly worksHere: boolean;

  /** The chosen month of the end. */
  readonly endMonth: string;

  /** The year of the end. */
  readonly endYear: string;
}

/**
 * The members of a request that carry a role.
 */
export interface RoleRequest {
  /** The title. */
  readonly title: string;

  /** The written form of the start. */
  readonly start: string;

  /** The written form of the end; left out for a role the person still holds. */
  readonly end?: string;

  /** The place of work; left out when there is none. */
  readonly location?: string;
}

/**
 * A role as an answer of the server carries it. A member without a value is left out or null.
 */
export interface StoredRole {
  /** The title. */
  readonly title: string;

  /** The written form of the start. */
  readonly start: string;

  /** The written form of the end; none for a role the person still holds. */
  readonly end?: string | null | undefined;

  /** The place of work. */
  readonly location?: string | null | undefined;
}

/**
 * Gives what the fields of a role hold at first.
 *
 * @param role - The stored role an edit starts from; a new role when absent.
 * @returns The values of the stored role, or empty fields with the box not ticked.
 */
export const roleFormValues = (role?: StoredRole): RoleFormValues => {
  const [startYear = "", startMonth = ""] = (role?.start ?? "").split("-");
  const [endYear = "", endMonth = ""] = (role?.end ?? "").split("-");
  return {
    title: role?.title ?? "",
    location: role?.location ?? "",
    startMonth,
    startYear,
    worksHere: role !== undefined && endYear === "",
    endMonth,
    endYear,
  };
};

/**
 * Turns checked values of a role into the members of a request, each in the form the server stores.
 *
 * @param values - What the fields hold; they passed the checks.
 * @returns The members of the request, with no end while "I work here now" is ticked.
 */
export const toRoleRequest = (values: RoleFormValues): RoleRequest => ({
  title: toSingleLine(values.title),
  start: joinPartialDate(toSingleLine(values.startYear), values.startMonth),
  ...(values.worksHere ? {} : { end: joinPartialDate(toSingleLine(values.endYear), values.endMonth) }),
  ...optionalMember("location", values.location),
});
