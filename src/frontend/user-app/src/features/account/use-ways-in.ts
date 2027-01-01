import type { FormMessageProps } from "@/shared/ui";
import type { FormRequestOutcome } from "./use-form-request";

/**
 * What the section "Ways to sign in" gives its Password row: the message of the row and its two changes.
 */
export interface PasswordWayIn {
  /** The two props of the row's form message, with every text in the active language. */
  readonly message: FormMessageProps;

  /**
   * Gives the account a password and asks for the ways in again. It starts nothing while a request of the section
   * runs, and answers `undefined` then.
   */
  readonly add: (newPassword: string) => Promise<FormRequestOutcome<unknown> | undefined>;

  /** Takes the password from the account and asks for the ways in again; nothing while a request runs. */
  readonly remove: () => void;

  /** Removes the row's message, after a check of the browser failed. */
  readonly clearMessage: () => void;
}
