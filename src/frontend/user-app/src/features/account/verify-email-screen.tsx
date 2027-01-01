import { Link } from "@tanstack/react-router";
import { useEffect, useEffectEvent, useRef, useState } from "react";
import { useVerifyEmail } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { focusPageTitle, FormMessage, PageTitle, textLinkClassName } from "@/shared/ui";
import type { FormMessageProps } from "@/shared/ui";
import styles from "./account-pages.module.css";
import type { FormProblem } from "./form-texts";
import { useLinkFragment } from "./link-fragment";
import { TryAgainButton } from "./try-again-button";
import { useFormRequest, useProblemProps } from "./use-form-request";
import type { FormRequestOutcome } from "./use-form-request";
import { useIsOnPage } from "./use-is-on-page";
import { VerifyEmailResend } from "./verify-email-resend";

/**
 * The link of the address as the link hook gives it: the account id and the token, or nothing for an address with
 * no link.
 */
type AddressLink = ReturnType<typeof useLinkFragment>["link"];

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

  /** The problem of the last request that ended, as the form message shows it; absent when that request had none. */
  readonly problem: FormMessageProps["problem"];

  /** The trace id of a request the server refused for a value of the link; absent otherwise. */
  readonly refusedTraceId: string | undefined;

  /** Sends the same request again. */
  readonly tryAgain: () => Promise<void>;
}

/**
 * The props of {@link VerificationView}.
 */
interface VerificationViewProps {
  /** The link in the address. */
  readonly link: AddressLink;
}

const linkInvalidProblem: FormProblem = { text: { namespace: "account", key: "problem.verifyLinkInvalid" } };

const failedProblem: FormProblem = { text: { namespace: "common", key: "request.failed" } };

const stateOf = (outcome: FormRequestOutcome<unknown>): VerifyState => {
  if (outcome.kind === "ok") {
    return "verified";
  }
  return outcome.kind === "problem" && outcome.code === "LinkInvalid" ? "link-invalid" : "failed";
};

/**
 * Verifies the address of the account of a link. With a link the request is sent by the page itself when the part
 * is mounted: once per link, also when the development build mounts the page twice, because a ref marks that it was
 * started. With no link nothing is sent. `tryAgain` sends the same request again; when the button that started it
 * leaves the page with the answer, keyboard focus goes to the title, unless the user has left the page by then. The
 * first request moves no focus.
 *
 * @param link - The account id and the token of the link; nothing for an address with no link.
 * @returns The state, whether the page waits, the problem of the last request, and `tryAgain`.
 */
const useVerification = (link: AddressLink): Verification => {
  const { mutateAsync } = useVerifyEmail();
  const { send, isSending, lastProblem } = useFormRequest("verify");
  const [state, setState] = useState<VerifyState>(link === undefined ? "link-invalid" : "checking");
  const [refusedTraceId, setRefusedTraceId] = useState<string>();
  const hasStartedRef = useRef(false);
  const isOnPage = useIsOnPage();

  const verify = async (): Promise<VerifyState | undefined> => {
    if (link === undefined) {
      return undefined;
    }
    const { accountId, token } = link;
    const outcome = await send(() => mutateAsync({ data: { accountId, token } }));
    const next = outcome === undefined ? undefined : stateOf(outcome);
    setRefusedTraceId(outcome?.kind === "fieldErrors" ? outcome.traceId : undefined);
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
    if ((next === "verified" || next === "link-invalid") && isOnPage()) {
      focusPageTitle();
    }
  };

  return { state, isRunning: isSending || state === "checking", problem: lastProblem, refusedTraceId, tryAgain };
};

/**
 * Builds the two props of the status block, in the active language: the progress text while the page waits, the
 * success text for a verified address, the text of a link that does not work as a problem, and otherwise the
 * problem of the last request, which is the shared text of its kind with the trace id line when the server sent a
 * trace id. A failed request with no problem of its own shows the failed text, with the trace id line when the
 * server refused a value of the link and sent a trace id. While "Try again" runs, the trace id line of the failure
 * stays under the progress text, so the button under the message keeps its place.
 *
 * @param verification - The verification as the page shows it.
 * @returns The props of the form message.
 */
const useStatusMessage = ({ state, isRunning, problem, refusedTraceId }: Verification): FormMessageProps => {
  const { t } = useTranslation("account");
  const problemProps = useProblemProps();
  const alertKey = problem?.alertKey ?? 0;
  const failed =
    refusedTraceId === undefined ? failedProblem : { ...failedProblem, traceIdLine: { traceId: refusedTraceId } };
  const failure = problem ?? problemProps(failed, alertKey);

  if (isRunning) {
    const traceIdLine = state === "failed" ? failure.traceIdLine : undefined;
    return { status: { tone: "progress", text: t("verify.checking"), traceIdLine } };
  }
  if (state === "verified") {
    return { status: { tone: "success", text: t("verify.verified") } };
  }
  if (state === "link-invalid") {
    return { problem: problemProps(linkInvalidProblem, alertKey) };
  }
  return { problem: failure };
};

/**
 * What the verification page shows under its title for one link: the status block and what the state adds under it.
 *
 * With a link it sends the verification request by itself, once, and shows the progress text meanwhile. A verified
 * address shows the success text and the link to the sign-in page. A link the server refuses, and an address with
 * no link, show the text of a link that does not work as an alert, then the small form that asks for a new e-mail,
 * then the link to the sign-in page. A failed request shows the shared text of its kind, the trace id line when the
 * server sent one, and "Try again", which sends the same request again. While a request runs the status block is
 * marked with `aria-busy` and the button with `aria-disabled`, so keyboard focus stays on it.
 *
 * The status block is the text column with a column of rows in it, which gives the spacing of the start screen: the
 * status line 24 px under the title and "Try again" 16 px under the message, in a row of its own so that it keeps
 * its width.
 *
 * @param props - The link of the address.
 * @returns The status block and what the state adds under it.
 */
const VerificationView = ({ link }: VerificationViewProps) => {
  const { t } = useTranslation("account");
  const verification = useVerification(link);
  const message = useStatusMessage(verification);
  const { state, isRunning, tryAgain } = verification;

  return (
    <>
      <div className={styles["text"]} aria-busy={isRunning}>
        <div className={styles["fields"]}>
          <FormMessage {...message} />
          {state === "failed" ? (
            <div>
              <TryAgainButton
                isWaiting={isRunning}
                onPress={() => {
                  void tryAgain();
                }}
              />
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
    </>
  );
};

/**
 * The e-mail verification page at `/verify-email`, which a link of an e-mail opens: the title and, under it, the
 * view of the verification.
 *
 * The page takes the account id and the token from the fragment of the address, which leaves the address at once,
 * and keeps them in its state only. With a link it sends the verification request by itself, once per link. A link
 * that arrives while the page is open, as when a user pastes it into the tab, starts the view anew: the page forgets
 * the answer of the link before it and verifies the new one, as a new open of the page does. Verifying an address
 * signs nobody in and changes nothing of a session.
 *
 * @returns The section with the title and the view of the verification.
 */
export const VerifyEmailScreen = () => {
  const { t } = useTranslation("account");
  const { link, laterLinks } = useLinkFragment();

  return (
    <section>
      <PageTitle>{t("verify.title")}</PageTitle>
      <VerificationView key={laterLinks} link={link} />
    </section>
  );
};
