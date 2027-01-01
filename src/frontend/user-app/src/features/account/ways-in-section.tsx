/**
 * The props of {@link WaysInSection}.
 */
export interface WaysInSectionProps {
  /** The e-mail address of the account, as the session answer holds it. */
  readonly email: string;
}

/**
 * A stand-in that shows nothing yet.
 *
 * @param props - The address of the account.
 * @returns Nothing.
 */
export const WaysInSection = ({ email }: WaysInSectionProps) => (email === "" ? null : null);
