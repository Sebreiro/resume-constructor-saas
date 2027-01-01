import { checkRequired, requiredError } from "@/shared/forms";
import type { FieldError } from "@/shared/forms";

export { checkEmail } from "@/shared/forms";
export type { FieldError } from "@/shared/forms";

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
    return requiredError;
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
export const checkSignInPassword = (value: string): FieldError | undefined => checkRequired(value);

/**
 * Checks the consent of the sign-up page: the box must be ticked.
 *
 * @param ticked - Whether the box is ticked.
 * @returns `Required` for a box that is not ticked, and nothing otherwise.
 */
export const checkConsent = (ticked: boolean): FieldError | undefined => (ticked ? undefined : requiredError);
