import type { ReactElement } from "react";
import { useTranslation } from "@/shared/i18n";
import { PageTitle } from "@/shared/ui";

/**
 * The props of {@link InboxView}.
 */
export interface InboxViewProps {
  /** The address the e-mail went to, without blanks around it. */
  readonly address: string;

  /** Which e-mail the view tells about: the verification e-mail of a sign-up, or the reset e-mail. */
  readonly kind: "verify" | "reset";

  /** Starts the call that asks for the e-mail again. The view shows how the call runs and ends. */
  readonly sendAgain: () => Promise<unknown>;

  /** Called when the user wants to enter another address. */
  readonly onOtherAddress: () => void;
}

/**
 * The inbox view. Not built yet: it shows its title only.
 *
 * @returns The section with the title.
 */
export const InboxView: (props: InboxViewProps) => ReactElement = () => {
  const { t } = useTranslation("account");

  return (
    <section>
      <PageTitle>{t("inbox.title")}</PageTitle>
    </section>
  );
};
