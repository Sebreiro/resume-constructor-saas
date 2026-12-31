import { Link } from "@tanstack/react-router";
import { useEffect, useEffectEvent, useRef, useState } from "react";
import { useVerifyEmail } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { focusPageTitle, FormMessage, PageTitle, PrimaryButton, textLinkClassName } from "@/shared/ui";
import type { FormMessageProps } from "@/shared/ui";
import styles from "./account-pages.module.css";
import { useLinkFragment } from "./link-fragment";
import { useFormRequest } from "./use-form-request";
import type { FormRequestOutcome } from "./use-form-request";
import { VerifyEmailResend } from "./verify-email-resend";

/**
 * What the page knows about the verification: `checking` until the first answer, `verified`, `link-invalid` for an
 * address with no link and for a link the server refuses, and `failed` for a request that got no answer the app can
 * use.
 */
type VerifyState = "checking" | "verified" | "link-invalid" | "failed";

/**
 * The verification as the page shows it.
 */
interface Verification {
  /** What the page knows about the verification. */
  readonly state: VerifyState;

  /** Whether the page waits for an answer: before the first one, and while "Try again" runs. */
  readonly isRunning: boolean;

  /** The problem of the last request, as the form message shows it; absent when the last request had none. */
  readonly problem: FormMessageProps["problem"];

  /** Sends the same request again. */
  readonly tryAgain: () => Promise<void>;
}

const stateOf = (outcome: FormRequestOutcome<unknown>): VerifyState => {
  if (outcome.kind === "ok") {
    return "verified";
  }
  return outcome.kind === "problem" && outcome.code === "LinkInvalid" ? "link-invalid" : "failed";
};

/**
 * Takes the link of the address and verifies the address of the link's account. The account id and the token come
 * from the fragment of the address, which leaves the address at once. With a link the request is sent by the page
 * itself when it opens:
 * once per open, also when the development build mounts the page twice, because a ref marks that it was started.
 * With no link nothing is sent. `tryAgain` sends the same request again; when the button that started it leaves the
 * page with the answer, keyboard focus goes to the title. The first request moves no focus.
 *
 * @returns The state, whether the page waits, the problem of the last request, and `tryAgain`.
 */
const useVerification = (): Verification => {
  const link = useLinkFragment();
  const { mutateAsync } = useVerifyEmail();
  const { send, isSending, message } = useFormRequest("verify");
  const [state, setState] = useState<VerifyState>(link === undefined ? "link-invalid" : "checking");
  const hasStartedRef = useRef(false);

  const verify = async (): Promise<VerifyState | undefined> => {
    if (link === undefined) {
      return undefined;
    }
    const { accountId, token } = link;
    const outcome = await send(() => mutateAsync({ data: { accountId, token } }));
    const next = outcome === undefined ? undefined : stateOf(outcome);
    if (next !== undefined) {
      setState(next);
    }
    return next;
  };

  const startOnce = useEffectEvent(() => {
    if (!hasStartedRef.current) {
      hasStartedRef.current = true;
      void verify();
    }
  });

  useEffect(() => {
    startOnce();
  }, []);

  const tryAgain = async (): Promise<void> => {
    const next = await verify();
    if (next === "verified" || next === "link-invalid") {
      focusPageTitle();
    }
  };

  return { state, isRunning: isSending || state === "checking", problem: message.problem, tryAgain };
};

/**
 * Builds the two props of the status block, in the active language: the progress text while the page waits, the
 * success text for a verified address, the text of a link that does not work as a problem, and otherwise the
 * problem of the last request, which is the shared text of its kind with the trace id line when the server sent a
 * trace id. A failed request with no problem of its own shows the failed text.
 *
 * @param verification - The verification as the page shows it.
 * @returns The props of the form message.
 */
const useStatusMessage = ({ state, isRunning, problem }: Verification): FormMessageProps => {
  const { t } = useTranslation("account");
  const { t: commonText } = useTranslation();
  const alertKey = problem?.alertKey ?? 0;

  if (isRunning) {
    return { status: { tone: "progress", text: t("verify.checking") } };
  }
  if (state === "verified") {
    return { status: { tone: "success", text: t("verify.verified") } };
  }
  if (state === "link-invalid") {
    return { problem: { text: t("problem.verifyLinkInvalid"), alertKey } };
  }
  return { problem: problem ?? { text: commonText("request.failed"), alertKey } };
};

/**
 * The e-mail verification page at `/verify-email`, which a link of an e-mail opens: the title and a status block.
 *
 * The page takes the account id and the token from the fragment of the address, which leaves the address at once,
 * and keeps them in its state only. With a link it sends the verification request by itself, once per open, and
 * shows the progress text meanwhile. A verified address shows the success text and the link to the sign-in page. A
 * link the server refuses, and an address with no link, show the text of a link that does not work as an alert,
 * then the small form that asks for a new e-mail, then the link to the sign-in page. A failed request shows the
 * shared text of its kind, the trace id line when the server sent one, and "Try again", which sends the same request
 * again. While a request runs the status block is marked with `aria-busy` and the button with `aria-disabled`, so
 * keyboard focus stays on it. Verifying an address signs nobody in and changes nothing of a session.
 *
 * The status block is the text column with a column of rows in it, which gives the spacing of the start screen: the
 * status line 24 px under the title and "Try again" 16 px under the message, in a row of its own so that it keeps
 * its width.
 *
 * @returns The section with the title, the status block and what the state adds under it.
 */
export const VerifyEmailScreen = () => {
  const { t } = useTranslation("account");
  const { t: commonText } = useTranslation();
  const verification = useVerification();
  const message = useStatusMessage(verification);
  const { state, isRunning, tryAgain } = verification;

  return (
    <section>
      <PageTitle>{t("verify.title")}</PageTitle>
      <div className={styles["text"]} aria-busy={isRunning}>
        <div className={styles["fields"]}>
          <FormMessage {...message} />
          {state === "failed" ? (
            <div>
              <PrimaryButton
                aria-disabled={isRunning}
                onClick={() => {
                  void tryAgain();
                }}
              >
                {commonText("request.tryAgain")}
              </PrimaryButton>
            </div>
          ) : null}
        </div>
      </div>
      {state === "link-invalid" ? <VerifyEmailResend /> : null}
      {state === "verified" || state === "link-invalid" ? (
        <div className={styles["links"]}>
          <Link to="/sign-in" className={textLinkClassName()}>
            {t("link.goToSignIn")}
          </Link>
        </div>
      ) : null}
    </section>
  );
};
