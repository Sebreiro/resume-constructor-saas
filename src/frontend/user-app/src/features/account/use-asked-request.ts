import { useAskedMessage as usePageAskedMessage } from "@/shared/forms";
import type { AskedRequest } from "@/shared/forms";
import { useTranslation } from "@/shared/i18n";
import type { FormMessageProps } from "@/shared/ui";
import type { AccountPage } from "./form-texts";
import { usePageProblems } from "./use-form-request";

/**
 * The key of the text a status block shows while its request runs, in the `account` translation files.
 */
export type CheckingKey = "account.checking" | "waysIn.checking" | "googleSignUp.checking";

/**
 * Builds the two props of the form message of a status block of an account page: as the shared form parts do, with
 * the texts of the page.
 *
 * @param asked - What the block knows of the request.
 * @param page - The page of the texts.
 * @param checkingKey - The key of the checking text.
 * @returns The props of the form message.
 */
export const useAskedMessage = (asked: AskedRequest, page: AccountPage, checkingKey: CheckingKey): FormMessageProps => {
  const { t } = useTranslation("account");

  return usePageAskedMessage(asked, usePageProblems(page), t(checkingKey));
};
