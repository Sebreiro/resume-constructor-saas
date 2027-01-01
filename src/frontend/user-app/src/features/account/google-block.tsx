import { useLeaveForProvider } from "@/api";
import type { GoogleStartRequestDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { Button, FormMessage } from "@/shared/ui";
import styles from "./google-block.module.css";
import { useFormRequest } from "./use-form-request";
import { useGoogleTrip } from "./use-google-trip";

/**
 * The props of {@link GoogleBlock}.
 */
export interface GoogleBlockProps {
  /** The page the block is on, which picks the texts of a problem. */
  readonly page: "signIn" | "signUp";

  /** The return address the page holds, sent as it is; the request carries none when absent. */
  readonly returnTo?: string | undefined;

  /** Whether the other request of the page runs: the button waits, and a press starts nothing. */
  readonly isOtherSending: boolean;

  /** Called with `true` when the start request begins, and with `false` when the block is at rest again. */
  readonly onSendingChange: (isSending: boolean) => void;
}

/**
 * Builds the body of the start request: the purpose "sign in", and the return address only when the page holds one.
 *
 * @param returnTo - The return address of the page, as it is.
 * @returns The body.
 */
const startDataOf = (returnTo: string | undefined): GoogleStartRequestDto =>
  returnTo === undefined ? { purpose: "SignIn" } : { purpose: "SignIn", returnTo };

/**
 * The Google block of the sign-in page and of the sign-up page: the word "or", the tonal button "Continue with
 * Google" with text only, and the message of the block under it. It sits under the password form and is the second
 * way in; it shows no logo and loads nothing of the provider.
 *
 * A press sends the start request with the purpose "sign in" and the return address of the page when it holds one.
 * While the request runs the block is marked with `aria-busy`, its message holds "Opening Google…", and the button
 * is marked with `aria-disabled` and not disabled, so it keeps keyboard focus; a second press starts nothing. When
 * the server answers an address, the block hands it to the function that leaves for the provider, and to nothing
 * else, and keeps its waiting look until the page is gone: nothing flashes back to rest. When the browser shows the
 * page again from its history, and when the page is still there fifteen seconds later because the move was given up,
 * the block is at rest again. A request that fails shows its problem in the message of the block, with the trace id
 * line when the server sent one; the button works again and is the retry.
 *
 * The page sends one request at a time. The block tells the page when its request begins and ends, so the controls
 * of the password form wait, and while the other request of the page runs the button of the block waits and a
 * press starts nothing. The consent box of the sign-up form is not needed for a press.
 *
 * @param props - The page, its return address, whether the other request runs, and the callback of the block's own.
 * @returns The block.
 */
export const GoogleBlock = ({ page, returnTo, isOtherSending, onSendingChange }: GoogleBlockProps) => {
  const { t } = useTranslation("account");
  const leaveForProvider = useLeaveForProvider();
  const trip = useGoogleTrip();
  const { send, isSending, message } = useFormRequest(page, "google.opening");

  const press = async (): Promise<void> => {
    if (isOtherSending) {
      return;
    }
    onSendingChange(true);
    const outcome = await send(() => trip(startDataOf(returnTo), leaveForProvider));
    if (outcome !== undefined) {
      onSendingChange(false);
    }
  };

  return (
    <div className={styles["block"]} aria-busy={isSending}>
      <p className={styles["word"]}>{t("google.or")}</p>
      <Button
        variant="tonal"
        className={styles["button"]}
        aria-disabled={isSending || isOtherSending}
        onClick={() => {
          void press();
        }}
      >
        {t("google.continue")}
      </Button>
      <FormMessage {...message} />
    </div>
  );
};
