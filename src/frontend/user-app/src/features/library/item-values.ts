import type { RefObject } from "react";
import { ContactType } from "@/api";
import type { TextRunRequestDto, TextRunResponseDto } from "@/api";
import { toCanonicalRuns, withScheme } from "@/shared/formatted-text";
import type { TextRun } from "@/shared/formatted-text";
import type { ErrorLines } from "@/shared/forms";
import { joinPartialDate } from "@/shared/library-view";
import { toRunRequests, toTextRuns } from "./library-runs";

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
 *
 * @typeParam Name - The name of the member.
 * @param name - The name of the member.
 * @param text - The text, as it was typed.
 * @returns The member with its text on one line; no member for blanks only.
 */
export const optionalMember = <Name extends string>(name: Name, text: string): Partial<Record<Name, string>> => {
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
 * Tells whether the fields of a role hold the same in two forms. The end counts only while "I work here now" is not
 * ticked, as in a request.
 *
 * @param one - What the fields hold.
 * @param other - What the other fields hold.
 * @returns Whether nothing that counts is different.
 */
export const areSameRoleValues = (one: RoleFormValues, other: RoleFormValues): boolean => {
  const counted = ({ endMonth, endYear, ...values }: RoleFormValues): RoleFormValues =>
    values.worksHere ? { ...values, endMonth: "", endYear: "" } : { ...values, endMonth, endYear };
  const [first, second] = [counted(one), counted(other)];
  return (Object.keys(first) as (keyof RoleFormValues)[]).every((name) => first[name] === second[name]);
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

/**
 * The fields of the profile in the order of the form.
 */
export const profileFields = ["fullName", "location"] as const;

/**
 * A field of the profile, by the name of its member in the request body.
 */
export type ProfileField = (typeof profileFields)[number];

/**
 * What the fields of the profile hold, as the user typed it.
 */
export type ProfileFormValues = Readonly<Record<ProfileField, string>>;

/**
 * The members of a request that carry the profile.
 */
export interface ProfileRequest {
  /** The full name. */
  readonly fullName: string;

  /** The place where the person lives; left out when there is none. */
  readonly location?: string;
}

/**
 * Gives what the fields of the profile hold at first.
 *
 * @param profile - The stored profile; empty fields when absent. A location without a value is left out or null.
 * @returns The values of the form.
 */
export const profileFormValues = (profile?: {
  readonly fullName: string;
  readonly location?: string | null | undefined;
}): ProfileFormValues => ({ fullName: profile?.fullName ?? "", location: profile?.location ?? "" });

/**
 * Turns checked values of the profile into the members of a request, each in the form the server stores.
 *
 * @param values - What the fields hold; they passed the checks.
 * @returns The members of the request.
 */
export const toProfileRequest = ({ fullName, location }: ProfileFormValues): ProfileRequest => ({
  fullName: toSingleLine(fullName),
  ...optionalMember("location", location),
});

/**
 * The kind of a contact, by its name in the contract.
 */
export type ContactKind = ContactType;

/**
 * The kinds of a contact in the order of the select. They are the values of the contract in its order, so a new one is
 * in the select and fails the type check where it has no text and no rule.
 */
export const contactKinds: readonly ContactKind[] = ContactType.options;

/**
 * What the value of a contact has to be.
 */
export type ContactValueKind = "email" | "phone" | "link";

/**
 * What the value of each kind of contact has to be: an e-mail address, a phone number or a link address.
 */
export const contactValueKinds: Readonly<Record<ContactKind, ContactValueKind>> = {
  Email: "email",
  Phone: "phone",
  LinkedIn: "link",
  GitHub: "link",
  Website: "link",
  Other: "link",
};

/**
 * The fields of a contact in the order of the form.
 */
export const contactFields = ["type", "label", "value"] as const;

/**
 * A field of a contact, by the name of its member in the request body.
 */
export type ContactField = (typeof contactFields)[number];

/**
 * What the fields of a contact hold, as the user typed it.
 */
export interface ContactFormValues {
  /** The chosen kind. */
  readonly type: ContactKind;

  /** The label. The form has it for the kind "Other" only, and for every other kind it does not count. */
  readonly label: string;

  /** The address or the number. */
  readonly value: string;
}

/**
 * The members of a request that carry a contact.
 */
export interface ContactRequest {
  /** The kind. */
  readonly type: ContactKind;

  /** The address or the number. */
  readonly value: string;

  /** The label; left out for every kind but "Other". */
  readonly label?: string;
}

/**
 * Gives what the fields of a contact hold at first.
 *
 * @param contact - The stored contact; an empty e-mail address when absent. Its label is left out or null for most
 * kinds.
 * @returns The values of the form.
 */
export const contactFormValues = (contact?: {
  readonly type: ContactKind;
  readonly value: string;
  readonly label?: string | null | undefined;
}): ContactFormValues => ({
  type: contact?.type ?? "Email",
  label: contact?.label ?? "",
  value: contact?.value ?? "",
});

/**
 * Turns checked values of a contact into the members of a request, each in the form the server stores. A link address
 * that was typed without a scheme gets `https://`.
 *
 * @param values - What the fields hold; they passed the checks.
 * @returns The members of the request.
 */
export const toContactRequest = ({ type, label, value }: ContactFormValues): ContactRequest => {
  const line = toSingleLine(value);
  return {
    type,
    value: contactValueKinds[type] === "link" ? withScheme(line) : line,
    ...(type === "Other" ? optionalMember("label", label) : {}),
  };
};

/**
 * The fields of a job in the order of the form.
 */
export const jobFields = ["company", "description"] as const;

/**
 * A field of a job, by the name of its member in the request body.
 */
export type JobField = (typeof jobFields)[number];

/**
 * What the fields of a job hold, as the user typed it.
 */
export type JobFormValues = Readonly<Record<JobField, string>>;

/**
 * The members of a request that carry a job.
 */
export interface JobRequest {
  /** The company. */
  readonly company: string;

  /** The description in one line; left out when there is none. */
  readonly description?: string;
}

/**
 * Gives what the fields of a job hold at first.
 *
 * @param job - The stored job; empty fields when absent. A description without a value is left out or null.
 * @returns The values of the form.
 */
export const jobFormValues = (job?: {
  readonly company: string;
  readonly description?: string | null | undefined;
}): JobFormValues => ({ company: job?.company ?? "", description: job?.description ?? "" });

/**
 * Turns checked values of a job into the members of a request, each in the form the server stores.
 *
 * @param values - What the fields hold; they passed the checks.
 * @returns The members of the request.
 */
export const toJobRequest = ({ company, description }: JobFormValues): JobRequest => ({
  company: toSingleLine(company),
  ...optionalMember("description", description),
});

/**
 * The fields of a new job in the order of the form: those of the job, then those of its first role, which the server
 * names with `role.` in front.
 */
export const newJobFields = [...jobFields, "role.title", "role.location", "role.start", "role.end"] as const;

/**
 * A field of a new job, by the path of its member in the request body.
 */
export type NewJobField = (typeof newJobFields)[number];

/**
 * What the fields of a new job hold, as the user typed it.
 */
export interface NewJobFormValues extends JobFormValues {
  /** What the fields of the first role hold. */
  readonly role: RoleFormValues;
}

/**
 * The members of a request that carry a new job.
 */
export interface NewJobRequest extends JobRequest {
  /** The first role. */
  readonly role: RoleRequest;
}

/**
 * Gives what the fields of a new job hold at first.
 *
 * @returns Empty fields, with the box not ticked.
 */
export const newJobFormValues = (): NewJobFormValues => ({ ...jobFormValues(), role: roleFormValues() });

/**
 * Turns checked values of a new job into the members of a request, each in the form the server stores.
 *
 * @param values - What the fields hold; they passed the checks.
 * @returns The members of the request.
 */
export const toNewJobRequest = (values: NewJobFormValues): NewJobRequest => ({
  ...toJobRequest(values),
  role: toRoleRequest(values.role),
});

/**
 * The fields of a bullet. Both stand for the one field of the form: `runs.link` names an address in the text.
 */
export const bulletFields = ["runs", "runs.link"] as const;

/**
 * A field of a bullet, by the path of its member in the request body.
 */
export type BulletField = (typeof bulletFields)[number];

/**
 * What the field of a bullet holds.
 */
export interface BulletFormValues {
  /** The runs of the text, as they were typed. */
  readonly runs: readonly TextRun[];

  /** Whether an address is typed that is not set on its words yet. It is a change, and it is in no request. */
  readonly isLinkTyped: boolean;
}

/**
 * Gives what the field of a bullet holds at first.
 *
 * @param bullet - The stored bullet an edit starts from; a new bullet when absent.
 * @returns The text of the stored bullet, or no text, with no typed address.
 */
export const bulletFormValues = (bullet?: { readonly runs: readonly TextRunResponseDto[] }): BulletFormValues => ({
  runs: toTextRuns(bullet?.runs ?? []),
  isLinkTyped: false,
});

/**
 * Turns the checked text of a bullet into the members of a request, in the form the server stores.
 *
 * @param values - What the field holds; it passed the checks.
 * @returns The runs of the canonical text.
 */
export const toBulletRequest = ({ runs }: BulletFormValues): { readonly runs: TextRunRequestDto[] } => ({
  runs: toRunRequests(toCanonicalRuns(runs)),
});
