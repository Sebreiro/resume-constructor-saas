import { useErrorLines as usePageErrorLines } from "@/shared/forms";
import type { ErrorLines, FieldInputs } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import { fieldErrorText } from "./form-texts";
import type { AccountField } from "./form-texts";

export type { ErrorLineProps, ErrorLines, FieldErrorsOf, FieldInputs } from "@/shared/forms";

/**
 * Keeps the error lines of the fields of an account form: the shared hook of the error lines with the texts of the
 * account fields.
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

  return usePageErrorLines(order, inputs, (field, error) => {
    const { key, values } = fieldErrorText(field, error);
    return t(key, values);
  });
};
