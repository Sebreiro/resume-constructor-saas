import { useState } from "react";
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
   * Sets the line of every field anew from the errors of a submit, moves focus to the first field with an error, shows
   * that field with its label, and tells whether a field has one. With no error it removes every line and moves no
   * focus.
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
 * The lines the hook keeps between renders, as codes.
 */
interface ShownLines<Field extends string> {
  /** The shown error of each field. */
  readonly errors: FieldErrorsOf<Field>;

  /** The field whose line is an alert, which it is when focus was already on the first field with an error. */
  readonly alertField: Field | undefined;

  /** How many times lines were set: the alert key of the line that is an alert. */
  readonly count: number;
}

/**
 * Finds the label a field is named by: that of an input or a select, or the element an editing area names as its label.
 */
const labelOf = (input: HTMLElement): Element | null => {
  const isControl = input instanceof HTMLInputElement || input instanceof HTMLSelectElement;
  const [label = null] = isControl ? (input.labels ?? []) : [];
  return label ?? document.getElementById(input.getAttribute("aria-labelledby") ?? "");
};

/**
 * Scrolls a field that has focus to the middle of the window, together with its label, when one of the two is cut or
 * outside. So there is room for the error line under it too. The browsers differ here: Chromium does so by itself for a
 * field outside the window, and WebKit scrolls only until the text cursor is in it, which cuts the field and hides its
 * label. It scrolls after the running step, and not at all when the field is in the window by then. A field that is in
 * the window with its label moves nothing; less than a pixel is no cut, because a browser scrolls by whole pixels. One
 * that is higher than the window with its label is left where the browser shows its cursor.
 */
const showWithLabel = (input: HTMLElement): void => {
  const field = input.getBoundingClientRect();
  const label = labelOf(input)?.getBoundingClientRect() ?? field;
  const [top, bottom] = [Math.min(label.top, field.top), Math.max(label.bottom, field.bottom)];
  const isWhole = top > -1 && bottom < window.innerHeight + 1;

  if (!isWhole && bottom - top <= window.innerHeight) {
    window.scrollBy({ top: (top + bottom - window.innerHeight) / 2, behavior: "instant" });
  }
};

/**
 * Keeps the error lines of the fields of a form: the one place of the rule every form follows. Showing errors moves
 * keyboard focus to the first field that has one, in the order of the form, so a screen reader reads its line as the
 * field's description, and brings that field into the window with its label. When focus is already on that field no
 * focus move would read the line, so the line is then an alert, and a new element each time it is shown. A check of the
 * browser and a field error of the server are shown the same way. The hook keeps codes and asks the form for every text
 * at render, so a line follows a language change.
 *
 * @typeParam Field - The fields of the form.
 * @param order - The fields in the order of the form.
 * @param inputs - The element of each field.
 * @param errorText - Gives the finished text of an error on a field, in the active language.
 * @returns `show` for the errors of a submit, `showRefused` for the outcome of a request, `hide` for the line of one
 * field, and `lineOf` for the props of a field.
 */
export const useErrorLines = <Field extends string>(
  order: readonly Field[],
  inputs: FieldInputs<Field>,
  errorText: (field: Field, error: FieldError) => string,
): ErrorLines<Field> => {
  const [shown, setShown] = useState<ShownLines<Field>>({ errors: {}, alertField: undefined, count: 0 });

  const show = (errors: FieldErrorsOf<Field>): boolean => {
    const first = order.find((field) => errors[field] !== undefined);
    const input = first === undefined ? null : inputs[first].current;
    const alertField = input !== null && document.activeElement === input ? first : undefined;
    setShown(({ count }) => ({ errors, alertField, count: count + 1 }));
    if (input !== null) {
      input.focus();
      showWithLabel(input);
    }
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
    return error === undefined
      ? {}
      : { error: errorText(field, error), errorAlertKey: shown.alertField === field ? shown.count : undefined };
  };

  return { show, showRefused, hide, lineOf };
};
