import { useState } from "react";
import type { RefObject } from "react";
import { useTranslation } from "@/shared/i18n";
import type { FieldError } from "./field-checks";
import { fieldErrorText } from "./form-texts";
import type { AccountField } from "./form-texts";
import type { FormRequestOutcome } from "./use-form-request";

/**
 * The errors of the fields of a form, as codes: of the browser's checks or of the server. A field with no error is
 * left out or `undefined`.
 *
 * @typeParam Field - The fields of the form.
 */
export type FieldErrorsOf<Field extends AccountField> = Partial<Readonly<Record<Field, FieldError | undefined>>>;

/**
 * The inputs of the fields of a form, which take focus after a failed submit.
 *
 * @typeParam Field - The fields of the form.
 */
export type FieldInputs<Field extends AccountField> = Readonly<Record<Field, RefObject<HTMLInputElement | null>>>;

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
export interface ErrorLines<Field extends AccountField> {
  /**
   * Sets the line of every field anew from the errors of a submit, moves focus to the first field with an error, and
   * tells whether a field has one. With no error it removes every line and moves no focus.
   */
  readonly show: (errors: FieldErrorsOf<Field>) => boolean;

  /**
   * Shows the server's field errors of a request the server refused for a value of a field, as `show` does. Any
   * other outcome of the form request changes nothing.
   */
  readonly showRefused: (outcome: FormRequestOutcome<unknown> | undefined) => void;

  /** Removes the line of one field; the others stay. */
  readonly hide: (field: Field) => void;

  /** Gives the line of a field as the props of its shared field. */
  readonly lineOf: (field: Field) => ErrorLineProps;
}

/**
 * The lines the hook keeps between renders, as codes.
 */
interface ShownLines<Field extends AccountField> {
  /** The shown error of each field. */
  readonly errors: FieldErrorsOf<Field>;

  /** The field whose line is an alert, which it is when focus was already on the first field with an error. */
  readonly alertField: Field | undefined;

  /** How many times lines were set: the alert key of the line that is an alert. */
  readonly count: number;
}

/**
 * Keeps the error lines of the fields of an account form: the one place of the rule every form follows. Showing
 * errors moves keyboard focus to the first field that has one, in the order of the form, so a screen reader reads
 * its line as the field's description. When focus is already on that field no focus move would read the line, so
 * the line is then an alert, and a new element each time it is shown. A check of the browser and a field error of
 * the server are shown the same way. The hook keeps codes and reads every text at render, so a line follows a
 * language change.
 *
 * @typeParam Field - The fields of the form.
 * @param order - The fields in the order of the form.
 * @param inputs - The input of each field.
 * @returns `show` for the errors of a submit, `showRefused` for the outcome of a request, `hide` for the line of one
 * field, and `lineOf` for the props of a field.
 */
export const useErrorLines = <Field extends AccountField>(
  order: readonly Field[],
  inputs: FieldInputs<Field>,
): ErrorLines<Field> => {
  const { t } = useTranslation("account");
  const [shown, setShown] = useState<ShownLines<Field>>({ errors: {}, alertField: undefined, count: 0 });

  const show = (errors: FieldErrorsOf<Field>): boolean => {
    const first = order.find((field) => errors[field] !== undefined);
    const input = first === undefined ? null : inputs[first].current;
    const alertField = input !== null && document.activeElement === input ? first : undefined;
    setShown(({ count }) => ({ errors, alertField, count: count + 1 }));
    input?.focus();
    return first !== undefined;
  };

  const showRefused: ErrorLines<Field>["showRefused"] = (outcome) => {
    if (outcome?.kind === "fieldErrors") {
      show(outcome.errors);
    }
  };

  const hide = (field: Field): void => {
    setShown((last) => ({ ...last, errors: { ...last.errors, [field]: undefined } }));
  };

  const lineOf = (field: Field): ErrorLineProps => {
    const error = shown.errors[field];
    if (error === undefined) {
      return {};
    }
    const { key, values } = fieldErrorText(field, error);
    return { error: t(key, values), errorAlertKey: shown.alertField === field ? shown.count : undefined };
  };

  return { show, showRefused, hide, lineOf };
};
