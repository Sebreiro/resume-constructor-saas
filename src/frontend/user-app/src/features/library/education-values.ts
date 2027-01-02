import type { EducationResponseDto } from "@/api";
import type { FieldErrorsOf } from "@/shared/forms";
import { checkDatedText, datedTextFields, datedTextValuesOf, isSameDatedText, toDatedTextRequest } from "./dated-text";
import type { DatedTextField, DatedTextRequest, DatedTextValues } from "./dated-text";
import { checkOptionalLine, checkRequiredLine, errorsOf } from "./field-rules";
import { toSingleLine } from "./item-values";
import { libraryLimits } from "./library-limits";

/**
 * The fields of an education entry that hold a text on one line, in the order of the form.
 */
const lineFields = ["qualification", "institution", "location"] as const;

/**
 * A field of an education entry that holds a text on one line.
 */
export type EducationLine = (typeof lineFields)[number];

/**
 * The fields of an education entry in the order of the form.
 */
export const educationFields = [...lineFields, ...datedTextFields] as const;

/**
 * A field of an education entry, by the path of its member in the request body.
 */
export type EducationField = EducationLine | DatedTextField;

/**
 * What the fields of an education entry hold, as the user typed it.
 */
export interface EducationFormValues extends Readonly<Record<EducationLine, string>>, DatedTextValues {}

/**
 * The members of a request that carry an education entry, each that may be missing only when it is given.
 */
export interface EducationRequest extends DatedTextRequest {
  /** The qualification. */
  readonly qualification: string;

  /** The institution. */
  readonly institution: string;

  /** The place of the institution. */
  readonly location?: string;
}

/**
 * Gives what the fields of an education entry hold at first.
 *
 * @param education - The stored entry; empty fields when absent.
 * @returns The values of the form.
 */
export const educationFormValues = (education?: EducationResponseDto): EducationFormValues => ({
  qualification: education?.qualification ?? "",
  institution: education?.institution ?? "",
  location: education?.location ?? "",
  ...datedTextValuesOf(education),
});

/**
 * Tells whether the fields still hold a stored education entry.
 *
 * @param values - What the fields hold.
 * @param education - The stored entry; a new one when absent.
 * @returns Whether nothing that counts is different.
 */
export const isSameEducation = (values: EducationFormValues, education?: EducationResponseDto): boolean => {
  const stored = educationFormValues(education);
  return lineFields.every((field) => values[field] === stored[field]) && isSameDatedText(values, stored);
};

/**
 * Turns checked values of an education entry into the members of a request, each in the form the server stores.
 *
 * @param values - What the fields hold; they passed the checks.
 * @returns The members of the request.
 */
export const toEducationRequest = (values: EducationFormValues): EducationRequest => {
  const location = toSingleLine(values.location);
  return {
    qualification: toSingleLine(values.qualification),
    institution: toSingleLine(values.institution),
    ...(location === "" ? {} : { location }),
    ...toDatedTextRequest(values),
  };
};

/**
 * Checks an education entry by the server's rules: the qualification and the institution have to be there.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkEducation = (values: EducationFormValues): FieldErrorsOf<EducationField> =>
  errorsOf({
    qualification: checkRequiredLine(values.qualification, libraryLimits.name),
    institution: checkRequiredLine(values.institution, libraryLimits.name),
    location: checkOptionalLine(values.location, libraryLimits.name),
    ...checkDatedText(values),
  });
