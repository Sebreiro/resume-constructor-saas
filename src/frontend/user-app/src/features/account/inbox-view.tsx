import { Link } from "@tanstack/react-router";
import { useEffect, useState } from "react";
import { useTranslation } from "@/shared/i18n";
import { Button, FormMessage, PageTitle, focusPageTitle, textLinkClassName } from "@/shared/ui";
import styles from "./account-pages.module.css";
import type { AccountPage } from "./form-texts";
import { useFormRequest } from "./use-form-request";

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
 * The page whose texts a problem code gets in a kind of the view.
 */
interface PageOfKind {
  /** The page, one of the two whose one field is the address. */
  readonly page: Extract<AccountPage, "forgot" | "verify">;
}

/**
 * What differs between the two kinds of the view: the page whose texts a problem code gets, the key of the text
 * with the address, and the key of the text of an e-mail that was asked for again. The reset kind reads the problem
 * texts of the forgot-password page, whose request it repeats.
 */
const kindParts = {
  verify: { page: "verify", text: "inbox.verifyText", sent: "inbox.verifySent" },
  reset: { page: "forgot", text: "inbox.resetText", sent: "inbox.resetSent" },
} as const satisfies Readonly<Record<InboxViewProps["kind"], Readonly<Record<"text" | "sent", string>> & PageOfKind>>;

/**
 * What {@link useInboxSwitch} gives a page that shows its form or the inbox view.
 */
export interface InboxSwitch {
  /** The address the inbox view shows; the page shows its form when absent. */
  readonly inboxAddress: string | undefined;

  /** The address of the last request that went well, for the form that comes back; none before the first. */
  readonly lastAddress: string | undefined;

  /** Shows the inbox view for the address a request went well for. */
  readonly showInbox: (address: string) => void;

  /** Brings the form back; the address is kept as the last one. */
  readonly showForm: () => void;
}

/**
 * What the switch keeps: the address, which view shows, and how many times one view took the place of the other.
 */
interface SwitchState {
  /** The address of the last request that went well. */
  readonly address: string | undefined;

  /** Whether the inbox view shows. */
  readonly isInbox: boolean;

  /** How many times a view took the place of the other. */
  readonly moves: number;
}

const formAtFirst: SwitchState = { address: undefined, isInbox: false, moves: 0 };

/**
 * Keeps which of its two views a page shows: its form, or the inbox view after a request that went well. The form
 * shows at first. After every change of view, and never on the first load, keyboard focus goes to the title of the
 * view now shown. The switch keeps the address only: a page gets no password back from it.
 *
 * @returns The address of the inbox view when it shows, the last address, and the two functions that change the view.
 */
export const useInboxSwitch = (): InboxSwitch => {
  const [state, setState] = useState(formAtFirst);
  const { address, isInbox, moves } = state;

  useEffect(() => {
    if (moves > 0) {
      focusPageTitle();
    }
  }, [moves]);

  return {
    inboxAddress: isInbox ? address : undefined,
    lastAddress: address,
    showInbox: (sentTo) => {
      setState((last) => ({ address: sentTo, isInbox: true, moves: last.moves + 1 }));
    },
    showForm: () => {
      setState((last) => ({ ...last, isInbox: false, moves: last.moves + 1 }));
    },
  };
};

/**
 * The inbox view of the sign-up page and of the forgot-password page: it takes the place of the form after a
 * request that went well, and tells the user to open the e-mail. It shows the title, the text of its kind with the
 * address, the help text, two tonal buttons, the form message and the link to the sign-in page.
 *
 * "Send the e-mail again" starts the call the page passes. While it runs the block with the buttons is marked with
 * `aria-busy` and the button with `aria-disabled`, so focus stays on it, and a second press starts nothing. Its
 * result is written into the form message: the sent text of the kind, or the problem. "Use another address" calls
 * the page's handler. The texts are the same for every address, so the view never tells whether an address has an
 * account. The address is a value of a translated text and is rendered as text, never as markup.
 *
 * @param props - The address, the kind, the call that asks for the e-mail again and the handler of the other button.
 * @returns The section with the view.
 */
export const InboxView = ({ address, kind, sendAgain, onOtherAddress }: InboxViewProps) => {
  const { t } = useTranslation("account");
  const { page, text, sent } = kindParts[kind];
  const { send, isSending, message } = useFormRequest(page);

  const askAgain = (): void => {
    void send(sendAgain, t(sent));
  };

  return (
    <section>
      <PageTitle>{t("inbox.title")}</PageTitle>
      <p className={styles["text"]}>{t(text, { email: address })}</p>
      <p className={styles["help"]}>{t("inbox.help")}</p>
      <div className={styles["actions"]}>
        <div className={styles["buttons"]} aria-busy={isSending}>
          <Button variant="tonal" aria-disabled={isSending} onClick={askAgain}>
            {t("inbox.sendAgain")}
          </Button>
          <Button variant="tonal" onClick={onOtherAddress}>
            {t("inbox.otherAddress")}
          </Button>
        </div>
        <FormMessage {...message} />
        <div className={styles["links"]}>
          <Link to="/sign-in" className={textLinkClassName()}>
            {t("link.goToSignIn")}
          </Link>
        </div>
      </div>
    </section>
  );
};
