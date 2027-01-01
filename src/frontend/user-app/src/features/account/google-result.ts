/**
 * The result codes of a trip to Google, as the callback of the server writes them into the address of the page it
 * sends the browser to, in the search value `google`. The route of the callback is outside the published contract,
 * so no generated type holds these names: the list is kept by hand, and it holds the same six names, in the same
 * order, as `GoogleResultCodes` of the contract project of the backend. A name is only ever added, never renamed.
 */
export const googleResultCodes = [
  "cancelled",
  "failed",
  "email-not-verified",
  "account-exists",
  "google-in-use",
  "connected",
] as const;

/**
 * A result code of a trip to Google.
 */
export type GoogleResultCode = (typeof googleResultCodes)[number];

/**
 * A page that shows the result of a trip to Google: the sign-in page after a sign-in, the account page after a
 * connect.
 */
export type GoogleResultPage = "signIn" | "account";

/**
 * The key of the text of a result code, in the `account` translation files.
 */
export type GoogleResultKey =
  | "googleResult.cancelled"
  | "googleResult.failed"
  | "googleResult.connectFailed"
  | "googleResult.emailNotVerified"
  | "googleResult.accountExists"
  | "googleResult.googleInUse"
  | "googleResult.connected";

/**
 * The text and the look of a result code, as keys. It holds no text.
 */
export interface GoogleResultLook {
  /** The key of the text, in the `account` translation files. */
  readonly key: GoogleResultKey;

  /**
   * How the text is shown: a `notice` is neither good nor bad and sits in the status element with the muted dot, a
   * `problem` is an alert with the red dot, and a `success` sits in the status element with the green dot.
   */
  readonly kind: "notice" | "problem" | "success";
}

/**
 * The codes each page shows. A cancel and a failure end a sign-in and a connect alike. The two refusals of the
 * linking rule end a sign-in only, and the two ends that need a signed-in user end a connect only. Every code in
 * the lists is a code of the whole list, or the type check fails here.
 */
const pageCodes = {
  signIn: ["cancelled", "failed", "email-not-verified", "account-exists"],
  account: ["cancelled", "failed", "google-in-use", "connected"],
} as const satisfies Readonly<Record<GoogleResultPage, readonly GoogleResultCode[]>>;

/**
 * The text and the look of each code. Every code has an entry, so a new code fails the type check here until it has
 * a text and a look. A failed trip reads otherwise on the account page, see {@link connectFailedLook}.
 */
const looks = {
  cancelled: { key: "googleResult.cancelled", kind: "notice" },
  failed: { key: "googleResult.failed", kind: "problem" },
  "email-not-verified": { key: "googleResult.emailNotVerified", kind: "problem" },
  "account-exists": { key: "googleResult.accountExists", kind: "problem" },
  "google-in-use": { key: "googleResult.googleInUse", kind: "problem" },
  connected: { key: "googleResult.connected", kind: "success" },
} as const satisfies Readonly<Record<GoogleResultCode, GoogleResultLook>>;

/**
 * The text and the look of a failed trip on the account page: the user was signed in and asked to connect Google, so
 * the text does not speak of a sign-in.
 */
const connectFailedLook: GoogleResultLook = { key: "googleResult.connectFailed", kind: "problem" };

/**
 * Reads the `google` value of the address of a page as a result code of that page. The value is only compared with
 * the fixed names: it is never shown, and nothing is read out of it. A value in another letter case, a value with
 * anything around the name, a value that is no text and a code of the other page are no code of the page.
 *
 * @param value - The value of the address, of any type.
 * @param page - The page that shows the result.
 * @returns The code when the value is exactly one of the codes of the page, else nothing.
 */
export const readGoogleResult = (value: unknown, page: GoogleResultPage): GoogleResultCode | undefined => {
  const codes: readonly GoogleResultCode[] = pageCodes[page];
  return codes.find((code) => code === value);
};

/**
 * Gives the text and the look of a result code on a page. Only a failed trip has a text for each page.
 *
 * @param code - The result code.
 * @param page - The page that shows the result.
 * @returns The key of the text and how it is shown.
 */
export const googleResultLook = (code: GoogleResultCode, page: GoogleResultPage): GoogleResultLook =>
  code === "failed" && page === "account" ? connectFailedLook : looks[code];
