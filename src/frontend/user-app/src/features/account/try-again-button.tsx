import { useTranslation } from "@/shared/i18n";
import { PrimaryButton } from "@/shared/ui";

/**
 * The props of {@link TryAgainButton}.
 */
export interface TryAgainButtonProps {
  /** Whether the request the button asks again runs, so a press starts nothing. */
  readonly isWaiting: boolean;

  /** Called for a press. The page starts nothing while its request runs. */
  readonly onPress: () => void;

  /** A class of the page for the place of the button; the button has only its own look when absent. */
  readonly className?: string | undefined;
}

/**
 * The button "Try again" of an account page whose own request failed: the primary button with the shared text. The
 * account page, its section "Ways to sign in", the verification page and the consent page of a Google sign-up use it.
 * While the request runs it is marked with `aria-disabled` and not disabled, so keyboard focus stays on it.
 *
 * @param props - Whether the request runs, the action of a press, and the class of the page when it has one.
 * @returns The primary button.
 */
export const TryAgainButton = ({ isWaiting, onPress, className }: TryAgainButtonProps) => {
  const { t } = useTranslation();

  return (
    <PrimaryButton className={className} aria-disabled={isWaiting} onClick={onPress}>
      {t("request.tryAgain")}
    </PrimaryButton>
  );
};
