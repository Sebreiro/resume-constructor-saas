import type { SignInMethodsResponseDto } from "@/api";
import type { PasswordWayIn } from "./use-ways-in";

/**
 * The props of {@link PasswordRow}.
 */
export interface PasswordRowProps {
  /** The ways in the account has. */
  readonly ways: SignInMethodsResponseDto;

  /** The e-mail address of the account, for the password manager of the browser. */
  readonly email: string;

  /** Whether a request of the section runs, so no button of the row starts another. */
  readonly isBusy: boolean;

  /** The message of the row and its two changes. */
  readonly row: PasswordWayIn;
}

/**
 * A stand-in that shows nothing yet.
 *
 * @param props - The ways in, the address, whether the section is busy, and the row's part of the section.
 * @returns Nothing.
 */
export const PasswordRow = ({ ways }: PasswordRowProps) => (ways.hasPassword ? null : null);
