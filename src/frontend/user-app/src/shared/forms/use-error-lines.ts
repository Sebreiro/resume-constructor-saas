import type { RefObject } from "react";
import type { FieldError } from "./field-error";
import type { FormRequestOutcome } from "./use-form-request";

/**
 * The errors of the fields of a form, as codes: of the browser's checks or of the server. A field with no error is
 * left out or `undefined`.
 *
 * @typeParam Field - The fields of the form.
 */
export type FieldErrorsOf<Field extends string> = Partial<Readonly<Record<Field, FieldError | undefined>>>;

/**
 * The elements of the fields of a form, which take focus after a failed submit: an input, a select, an editing area
 * or any other element that can have keyboard focus.
 *
 * @typeParam Field - The fields of the form.
 */
export type FieldInputs<Field extends string> = Readonly<Record<Field, RefObject<HTMLElement | null>>>;

/**
 * The error line of a field as the two props of a shared field. A field with no error gets neither.
 */
export interface ErrorLineProps {
  /** The text of the error line, in the active language. */
  readonly error?: string;

  /** The alert key of the line, when the line is an alert. */
  readonly errorAlertKey?: number | undefined;
}

/**
 * What {@link useErrorLines} gives a form.
 *
 * @typeParam Field - The fields of the form.
 */
export interface ErrorLines<Field extends string> {
  /**
   * Sets the line of every field anew from the errors of a submit, moves focus to the first field with an error, and
   * tells whether a field has one. With no error it removes every line and moves no focus.
   */
  readonly show: (errors: FieldErrorsOf<Field>) => boolean;

  /**
   * Shows the server's field errors of a request the server refused for a value of a field, as `show` does. Any
   * other outcome of the form request changes nothing.
   */
  readonly showRefused: (outcome: FormRequestOutcome<unknown, Field> | undefined) => void;

  /** Removes the line of one field; the others stay. */
  readonly hide: (field: Field) => void;

  /** Gives the line of a field as the props of its shared field. */
  readonly lineOf: (field: Field) => ErrorLineProps;
}

/**
 * Keeps the error lines of the fields of a form. It shows no line yet.
 *
 * @typeParam Field - The fields of the form.
 * @param _order - The fields in the order of the form.
 * @param _inputs - The element of each field.
 * @param _errorText - Gives the text of an error on a field.
 * @returns The four actions, which do nothing.
 */
export const useErrorLines = <Field extends string>(
  _order: readonly Field[],
  _inputs: FieldInputs<Field>,
  _errorText: (field: Field, error: FieldError) => string,
): ErrorLines<Field> => ({
  show: () => false,
  showRefused: () => undefined,
  hide: () => undefined,
  lineOf: () => ({}),
});
