import { useLeaveForProvider } from "@/api";
import type { SignInMethodsResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { FormMessage } from "@/shared/ui";
import { WayInButton, WayInRow } from "./password-row";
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
 * The Google row of the section "Ways to sign in": the name of the row, "Connected" or "Not connected", one tonal
 * button, and the row's message.
 *
 * Without a Google account the button is "Connect Google". A press starts the trip to Google: the row hands the
 * section the function that leaves for the provider, which it reads from `useLeaveForProvider`, and the section
 * moves the browser with it to the address the server answered, and to no other. With a Google account the button
 * is "Disconnect Google": one press disconnects, with no confirmation. Google that is the only way in cannot be
 * disconnected: the button is unavailable, and the sentence under it says to add a password first.
 *
 * The message is a part of the row and not of the button: it stays on the page when the button changes, so the
 * result of a change, and the result of a trip to Google, is written into the status element that was there before.
 *
 * @param props - The ways in, whether the section is busy, and the row's part of the section.
 * @returns The group of the row.
 */
export const GoogleRow = ({ ways, isBusy, row }: GoogleRowProps) => {
  const { t } = useTranslation("account");
  const leaveForProvider = useLeaveForProvider();

  const connect = (): void => {
    row.connect(leaveForProvider);
  };

  return (
    <WayInRow
      name={t("waysIn.google")}
      state={t(ways.hasGoogle ? "waysIn.googleConnected" : "waysIn.googleNotConnected")}
    >
      <WayInButton
        label={t(ways.hasGoogle ? "waysIn.disconnectGoogle" : "waysIn.connectGoogle")}
        onlyWayInReason={ways.hasGoogle && !ways.hasPassword ? t("waysIn.googleOnly") : undefined}
        isBusy={isBusy}
        onPress={ways.hasGoogle ? row.disconnect : connect}
      />
      <FormMessage {...row.message} />
    </WayInRow>
  );
};
