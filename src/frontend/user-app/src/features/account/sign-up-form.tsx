import type { ReactElement } from "react";

/**
 * The props of {@link SignUpForm}.
 */
export interface SignUpFormProps {
  /** The address the e-mail field holds at first. */
  readonly initialAddress: string;

  /** Whether the consent box is ticked at first. */
  readonly initialConsent: boolean;

  /** Called after a request that went well, with the address that was sent, which has no blanks around it. */
  readonly onSent: (email: string) => void;
}

/**
 * The form of the sign-up page. Not built yet: it is an empty form.
 *
 * @returns The empty form.
 */
export const SignUpForm: (props: SignUpFormProps) => ReactElement = () => <form />;
