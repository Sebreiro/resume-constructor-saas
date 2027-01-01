/**
 * The result codes of a trip to Google. Not built yet: the list is empty.
 */
export const googleResultCodes: readonly string[] = [];

/**
 * A result code of a trip to Google.
 */
export type GoogleResultCode =
  "cancelled" | "failed" | "email-not-verified" | "account-exists" | "google-in-use" | "connected";

/**
 * A page that shows the result of a trip to Google.
 */
export type GoogleResultPage = "signIn" | "account";

/**
 * The text and the look of a result code.
 */
export interface GoogleResultLook {
  /** The key of the text, in the `account` translation files. */
  readonly key: "googleResult.failed";

  /** How the text is shown. */
  readonly kind: "notice" | "problem" | "success";
}

/**
 * Reads a result code of a page. Not built yet: it answers nothing.
 *
 * @param _value - The value of the address.
 * @param _page - The page that shows the result.
 * @returns Nothing.
 */
export const readGoogleResult = (_value: unknown, _page: GoogleResultPage): GoogleResultCode | undefined => undefined;

/**
 * Gives the text and the look of a result code. Not built yet: every code has the same.
 *
 * @param _code - The result code.
 * @returns The key of the text and how it is shown.
 */
export const googleResultLook = (_code: GoogleResultCode): GoogleResultLook => ({
  key: "googleResult.failed",
  kind: "problem",
});
