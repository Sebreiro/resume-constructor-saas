import type { FieldErrorCode } from "@/api";

/**
 * The rule a field's value breaks, as codes: a field code of the contract, with the length the rule allows when the
 * rule is a length. A check of the browser and a field error of the server meet in this one type, so a form shows
 * both through the same text. It holds no text.
 */
export interface FieldError {
  /** The rule the value broke, one value of the contract enum `FieldErrorCode`. */
  readonly code: FieldErrorCode;

  /** The least or the greatest length the rule allows; left out when the rule has none. */
  readonly limit?: number;
}

/**
 * The least length of a new password, in UTF-16 characters. It equals the server's default; when the server's
 * setting differs, the server's field error carries its own number and the form shows that one.
 */
export const passwordMinLength = 12;

/**
 * The greatest length of a new password, in UTF-16 characters. It equals the server's default, as
 * {@link passwordMinLength} does.
 */
export const passwordMaxLength = 128;

const maxEmailLength = 254;

/**
 * White space as the server counts it: what a regular expression calls white space, and the next-line character.
 */
const whiteSpace = /[\s\u0085]/u;

const required: FieldError = { code: "Required" };

const isAddress = (email: string): boolean => {
  const [name, host, ...rest] = email.split("@");
  if (email.length > maxEmailLength || whiteSpace.test(email)) {
    return false;
  }
  if (name === undefined || name === "" || host === undefined || rest.length > 0) {
    return false;
  }
  return host.includes(".") && !host.startsWith(".") && !host.endsWith(".");
};

/**
 * Checks an e-mail address by the server's rule, so the browser refuses what the server would refuse. The address is
 * judged without the blanks around it: it is not empty, has at most 254 characters and no white space, has exactly
 * one `@` with text on both sides, and has a dot in the part after the `@` that is neither its first nor its last
 * character. Nothing else is judged. The check is a convenience: the server checks the address again.
 *
 * @param value - The address as it was typed.
 * @returns `Required` for an empty address, `InvalidEmail` for any other text that is not an address, and nothing
 * for an address.
 */
export const checkEmail = (value: string): FieldError | undefined => {
  const email = value.trim();
  if (email === "") {
    return required;
  }
  return isAddress(email) ? undefined : { code: "InvalidEmail" };
};

/**
 * Checks a password a user chooses, on the sign-up page and on the reset page. It is not empty, and its length lies
 * between {@link passwordMinLength} and {@link passwordMaxLength}, both included. The password is judged as it was
 * typed: blanks count as characters, and nothing is judged about its content.
 *
 * @param value - The password as it was typed.
 * @returns `Required` for an empty password, `TooShort` or `TooLong` with the length the rule allows, and nothing
 * for a password of an allowed length.
 */
export const checkNewPassword = (value: string): FieldError | undefined => {
  if (value === "") {
    return required;
  }
  if (value.length < passwordMinLength) {
    return { code: "TooShort", limit: passwordMinLength };
  }
  return value.length > passwordMaxLength ? { code: "TooLong", limit: passwordMaxLength } : undefined;
};

/**
 * Checks the password of the sign-in page: it is only not empty. Its length is not judged, because the password was
 * chosen under the rule of its own time.
 *
 * @param value - The password as it was typed.
 * @returns `Required` for an empty password, and nothing otherwise.
 */
export const checkSignInPassword = (value: string): FieldError | undefined => (value === "" ? required : undefined);

/**
 * Checks the consent of the sign-up page: the box must be ticked.
 *
 * @param ticked - Whether the box is ticked.
 * @returns `Required` for a box that is not ticked, and nothing otherwise.
 */
export const checkConsent = (ticked: boolean): FieldError | undefined => (ticked ? undefined : required);
