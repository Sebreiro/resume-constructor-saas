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
 * The error of a field that must have a value and has none.
 */
export const requiredError: FieldError = { code: "Required" };

/**
 * Checks that a field has a value. The value is judged as it is given: blanks count as a value, so a form that does
 * not count them passes the value without the blanks around it.
 *
 * @param value - The value of the field.
 * @returns `Required` for an empty value, and nothing otherwise.
 */
export const checkRequired = (value: string): FieldError | undefined => (value === "" ? requiredError : undefined);

const maxEmailLength = 254;

/**
 * White space as the server counts it: what a regular expression calls white space, and the next-line character.
 */
const whiteSpace = /[\s\u0085]/u;

/**
 * Tells whether a text is an e-mail address by the server's rule: at most 254 characters and no white space, exactly
 * one `@` with text on both sides, and a dot in the part after the `@` that is neither its first nor its last
 * character. Nothing else is judged.
 *
 * @param email - The text, without blanks around it.
 * @returns Whether the text is an e-mail address.
 */
export const isEmailAddress = (email: string): boolean => {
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
    return requiredError;
  }
  return isEmailAddress(email) ? undefined : { code: "InvalidEmail" };
};
