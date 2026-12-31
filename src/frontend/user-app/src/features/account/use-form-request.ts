import type { ProblemCode } from "@/api";
import type { FormMessageProps } from "@/shared/ui";
import type { AccountPage, PageFieldErrors } from "./form-texts";

/**
 * How a request of a form ended.
 *
 * @typeParam Data - What the call answers.
 */
export type FormRequestOutcome<Data> =
  | { readonly kind: "ok"; readonly data: Data }
  | { readonly kind: "fieldErrors" }
  | { readonly kind: "problem"; readonly code: ProblemCode }
  | { readonly kind: "failed" };

/** What {@link useFormRequest} returns. */
export interface FormRequest {
  /** Starts a call. */
  readonly send: <Data>(
    run: () => Promise<Data>,
    successText?: string,
  ) => Promise<FormRequestOutcome<Data> | undefined>;

  /** Whether a call runs. */
  readonly isSending: boolean;

  /** The props of the form message. */
  readonly message: FormMessageProps;

  /** The field errors of the server. */
  readonly fieldErrors: PageFieldErrors["errors"];

  /** Removes the message and the field errors. */
  readonly clear: () => void;
}

/**
 * Not written yet.
 *
 * @param page - The page.
 * @returns A request that does nothing.
 */
export const useFormRequest = (page: AccountPage): FormRequest => ({
  send: () => Promise.resolve(undefined),
  isSending: page.length === 0,
  message: {},
  fieldErrors: {},
  clear: () => undefined,
});
