import type { FieldErrorsOf } from "@/shared/forms";
import { checkDatedText, datedTextFields, datedTextValuesOf, isSameDatedText, toDatedTextRequest } from "./dated-text";
import type { DatedTextRequest, DatedTextValues } from "./dated-text";
import { checkOptionalLine, checkRequiredLine, errorsOf } from "./field-rules";
import { toSingleLine } from "./item-values";
import { libraryLimits } from "./library-limits";
import type { OwnItemLines } from "./own-item-view";

/**
 * The fields of an item of an own section in the order of the form.
 */
export const ownItemFields = ["title", "subtitle", ...datedTextFields] as const;

/**
 * A field of an item, by the path of its member in the request body.
 */
export type OwnItemField = (typeof ownItemFields)[number];

/**
 * What the fields of an item hold, as the user typed it.
 */
export interface OwnItemValues extends DatedTextValues {
  /** The title. */
  readonly title: string;

  /** The organization or the place. */
  readonly subtitle: string;
}

/**
 * The members of a request that carry an item, each but the title only when it is given.
 */
export interface OwnItemRequest extends DatedTextRequest {
  /** The title. */
  readonly title: string;

  /** The organization or the place. */
  readonly subtitle?: string;
}

/**
 * An item as an answer of the server carries it.
 */
export interface StoredOwnItem extends OwnItemLines {
  /** The title. */
  readonly title: string;
}

/**
 * Gives what the fields of an item hold at first.
 *
 * @param item - The stored item; empty fields when absent.
 * @returns The values of the form.
 */
export const ownItemValuesOf = (item?: StoredOwnItem): OwnItemValues => ({
  title: item?.title ?? "",
  subtitle: item?.subtitle ?? "",
  ...datedTextValuesOf(item),
});

/**
 * Tells whether the fields still hold a stored item, or nothing for a new one.
 *
 * @param typed - What the fields hold.
 * @param item - The stored item; none for a new one.
 * @returns Whether nothing that counts is different.
 */
export const isSameOwnItem = (typed: OwnItemValues, item?: StoredOwnItem): boolean => {
  const stored = ownItemValuesOf(item);
  return typed.title === stored.title && typed.subtitle === stored.subtitle && isSameDatedText(typed, stored);
};

/**
 * Turns checked values of an item into the members of a request, each in the form the server stores.
 *
 * @param values - What the fields hold; they passed the checks.
 * @returns The members that are given.
 */
export const toOwnItemRequest = (values: OwnItemValues): OwnItemRequest => {
  const subtitle = toSingleLine(values.subtitle);
  return {
    title: toSingleLine(values.title),
    ...(subtitle === "" ? {} : { subtitle }),
    ...toDatedTextRequest(values),
  };
};

/**
 * Checks what the fields of an item hold by the server's rules. Only the title has to be there.
 *
 * @param values - What the fields hold, as the user typed it.
 * @returns The first broken rule of each field that breaks one.
 */
export const checkOwnItem = (values: OwnItemValues): FieldErrorsOf<OwnItemField> =>
  errorsOf<OwnItemField>({
    title: checkRequiredLine(values.title, libraryLimits.name),
    subtitle: checkOptionalLine(values.subtitle, libraryLimits.name),
    ...checkDatedText(values),
  });
