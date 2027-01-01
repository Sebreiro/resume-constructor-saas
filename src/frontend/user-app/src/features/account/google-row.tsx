import type { SignInMethodsResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { WayInRow } from "./password-row";
import type { GoogleWayIn } from "./use-ways-in";

/**
 * The props of {@link GoogleRow}.
 */
export interface GoogleRowProps {
  /** The ways in the account has. */
  readonly ways: SignInMethodsResponseDto;

  /** Whether a request of the section runs, so the button of the row starts no other. */
  readonly isBusy: boolean;

  /** The message of the row and its two actions. */
  readonly row: GoogleWayIn;
}

/**
 * A stand-in for the Google row of the section: the name of the row and "Connected" or "Not connected". It has no
 * control and no message yet.
 *
 * @param props - The ways in.
 * @returns The group of the row.
 */
export const GoogleRow = ({ ways }: GoogleRowProps) => {
  const { t } = useTranslation("account");

  return (
    <WayInRow
      name={t("waysIn.google")}
      state={t(ways.hasGoogle ? "waysIn.googleConnected" : "waysIn.googleNotConnected")}
    />
  );
};
