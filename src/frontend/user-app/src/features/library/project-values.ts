import type { ProjectResponseDto } from "@/api";
import type { FieldErrorsOf } from "@/shared/forms";
import { checkDatedText, datedTextFields, datedTextValuesOf, isSameDatedText, toDatedTextRequest } from "./dated-text";
import type { DatedTextField, DatedTextRequest, DatedTextValues } from "./dated-text";
import { checkOptionalWebLink, checkRequiredLine, errorsOf, writtenLinkOf } from "./field-rules";
import { toSingleLine } from "./item-values";
import { libraryLimits } from "./library-limits";

/**
 * The fields of a project in the order of the form.
 */
export const projectFields = ["name", "link", ...datedTextFields] as const;

/**
 * A field of a project, by the path of its member in the request body.
 */
export type ProjectField = "name" | "link" | DatedTextField;

/**
 * What the fields of a project hold, as the user typed it.
 */
export interface ProjectFormValues extends DatedTextValues {
  /** The name. */
  readonly name: string;

  /** The address of its web page. */
  readonly link: string;
}

/**
 * The members of a request that carry a project, each that may be missing only when it is given.
 */
export interface ProjectRequest extends DatedTextRequest {
  /** The name. */
  readonly name: string;

  /** The address of its web page, with its scheme. */
  readonly link?: string;
}

/**
 * Gives what the fields of a project hold at first.
 *
 * @param project - The stored project; empty fields when absent.
 * @returns The values of the form.
 */
export const projectFormValues = (project?: ProjectResponseDto): ProjectFormValues => ({
  name: project?.name ?? "",
  link: project?.link ?? "",
  ...datedTextValuesOf(project),
});

/**
 * Tells whether the fields still hold a stored project.
 *
 * @param values - What the fields hold.
 * @param project - The stored project; a new one when absent.
 * @returns Whether nothing that counts is different.
 */
export const isSameProject = (values: ProjectFormValues, project?: ProjectResponseDto): boolean => {
  const stored = projectFormValues(project);
  return values.name === stored.name && values.link === stored.link && isSameDatedText(values, stored);
};

/**
 * Turns checked values of a project into the members of a request, each in the form the server stores. A link that was
 * typed without a scheme gets `https://`.
 *
 * @param values - What the fields hold; they passed the checks.
 * @returns The members of the request.
 */
export const toProjectRequest = (values: ProjectFormValues): ProjectRequest => {
  const link = writtenLinkOf(values.link);
  return { name: toSingleLine(values.name), ...(link === undefined ? {} : { link }), ...toDatedTextRequest(values) };
};

/**
 * Checks a project by the server's rules: only the name has to be there.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkProject = (values: ProjectFormValues): FieldErrorsOf<ProjectField> =>
  errorsOf({
    name: checkRequiredLine(values.name, libraryLimits.name),
    link: checkOptionalWebLink(values.link),
    ...checkDatedText(values),
  });
