import { useFormRequest as usePageRequest, useProblemProps as usePageProblemProps } from "@/shared/forms";
import type {
  FormRequest as PageRequest,
  FormRequestOutcome as PageRequestOutcome,
  PageProblems,
} from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import { pageFields, problemTextKey } from "./form-texts";
import type { AccountField, AccountPage, FormProblem } from "./form-texts";

/**
 * How a request of an account form ended, as the shared request hook tells it, with the errors of the account
 * fields.
 *
 * @typeParam Data - What the call answers.
 */
export type FormRequestOutcome<Data> = PageRequestOutcome<Data, AccountField>;

/**
 * The key of a text a form shows while its request runs, in the `account` translation files: the sending text of
 * every form, or a text of the form's own. A form that needs another progress text adds its key here.
 */
export type ProgressKey = "form.sending" | "google.opening";

/**
 * The key of a text a form shows after a request that went well, in the `account` translation files. A form that
 * needs another result text adds its key here.
 */
export type SuccessKey =
  | "inbox.verifySent"
  | "inbox.resetSent"
  | "waysIn.passwordAdded"
  | "waysIn.passwordRemoved"
  | "waysIn.googleDisconnected";

/**
 * What {@link useFormRequest} gives an account form: the shared request of a form, with the account fields and the
 * keys of the account texts.
 */
export type FormRequest = PageRequest<AccountField, SuccessKey>;

/**
 * Gives the shared form parts what they need of an account page: its fields, and its texts of the problem codes in
 * the active language.
 *
 * @param page - The page of the texts.
 * @returns The fields of the page, and the function from a problem code to its text.
 */
export const usePageProblems = (page: AccountPage): PageProblems<AccountField> => {
  const { t } = useTranslation("account");

  return {
    fields: pageFields[page],
    problemText: (code) => {
      const key = problemTextKey(code, page);
      return key === undefined ? undefined : t(key);
    },
  };
};

/**
 * Gives the one way a problem of an account page becomes the `problem` prop of the form message, in the active
 * language: as the shared form parts do, with the text of a key of the `account` translation files.
 *
 * @returns A function from the keys of a problem and its alert key to the `problem` prop of the form message.
 */
export const useProblemProps = (): ((
  problem: FormProblem,
  alertKey: number,
) => NonNullable<FormMessageProps["problem"]>) => {
  const { t } = useTranslation("account");
  const problemProps = usePageProblemProps();

  return ({ text, ...traceIdLine }, alertKey) =>
    problemProps({ ...traceIdLine, text: text.namespace === "account" ? t(text.key) : text }, alertKey);
};

/**
 * The one way an account form runs a request and shows it: the shared request hook of a form with the fields and
 * the texts of an account page. The progress text is the sending text unless the form names one of its own.
 *
 * @param page - The page of the form, which picks the texts and names the fields a field error may belong to.
 * @param progressKey - The key of the text shown while a call runs; the sending text when absent.
 * @returns `send`, whether a call runs, the props of the form message, the last problem, what the message says,
 * `clear` and `submit`.
 */
export const useFormRequest = (page: AccountPage, progressKey: ProgressKey = "form.sending"): FormRequest => {
  const { t } = useTranslation("account");
  const problems = usePageProblems(page);

  return usePageRequest({
    ...problems,
    progressText: t(progressKey),
    successText: (key: SuccessKey) => t(key),
  });
};
