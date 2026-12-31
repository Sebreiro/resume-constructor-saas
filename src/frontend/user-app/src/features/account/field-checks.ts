import type { FieldErrorCode } from "@/api";

/**
 * One broken rule of a field, as codes. Not written yet.
 */
export interface FieldError {
  /** The rule the value broke. */
  readonly code: FieldErrorCode;

  /** The least or the greatest length the rule allows. */
  readonly limit?: number;
}

/** Not written yet. */
export const passwordMinLength = 0;

/** Not written yet. */
export const passwordMaxLength = 0;

/**
 * Not written yet.
 *
 * @param value - The typed text.
 * @returns Nothing.
 */
export const checkEmail = (value: string): FieldError | undefined => (value === "" ? undefined : undefined);

/**
 * Not written yet.
 *
 * @param value - The typed text.
 * @returns Nothing.
 */
export const checkNewPassword = (value: string): FieldError | undefined => (value === "" ? undefined : undefined);

/**
 * Not written yet.
 *
 * @param value - The typed text.
 * @returns Nothing.
 */
export const checkSignInPassword = (value: string): FieldError | undefined => (value === "" ? undefined : undefined);

/**
 * Not written yet.
 *
 * @param ticked - Whether the box is ticked.
 * @returns Nothing.
 */
export const checkConsent = (ticked: boolean): FieldError | undefined => (ticked ? undefined : undefined);
