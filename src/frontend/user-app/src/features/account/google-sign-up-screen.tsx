import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { useRef, useState } from "react";
import type { SubmitEventHandler } from "react";
import { googlePendingSignUpQueryOptions, toRequestDisplayState, useGoogleSignUp } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { documentVersions } from "@/shared/legal";
import { CheckboxField, focusPageTitle, FormMessage, PageTitle, PrimaryButton, textLinkClassName } from "@/shared/ui";
import type { FormMessageProps } from "@/shared/ui";
import pageStyles from "./account-pages.module.css";
import { ConsentLabel } from "./consent-label";
import { checkConsent } from "./field-checks";
import { toFormProblem } from "./form-texts";
import type { FormProblem } from "./form-texts";
import styles from "./google-sign-up-screen.module.css";
import { TryAgainButton } from "./try-again-button";
import { useErrorLines } from "./use-error-lines";
import { useFormRequest, useProblemProps } from "./use-form-request";

/**
 * What the page shows under its title: `checking` until the first answer about the pending sign-up, `form` for a
 * sign-up that waits for the acceptance, `ended` when none waits, and `failed` for a request that got no answer
 * the app can use.
 */
type PageView = "checking" | "form" | "ended" | "failed";

/**
 * The pending Google sign-up as the page shows it.
 */
interface PendingSignUp {
  /** What the page shows under its title. */
  readonly view: PageView;

  /** The address that came from Google; absent while no sign-up is pending. */
  readonly email: string | null | undefined;

  /** Whether a request for the pending sign-up runs. */
  readonly isAsking: boolean;

  /** The error the last request ended with; `null` while a request runs and after an answer. */
  readonly error: Error | null;

  /** How many requests have failed so far: the alert key of the problem. */
  readonly failedTimes: number;

  /** Asks for the pending sign-up again. */
  readonly askAgain: () => void;

  /** Shows the ended view in place of the form, for a sign-up the server no longer holds. */
  readonly end: () => void;
}

/**
 * The props of {@link ConsentForm}.
 */
interface ConsentFormProps {
  /** The address that came from Google, which the page shows and never sends. */
  readonly email: PendingSignUp["email"];

  /** Called when the server answers that the pending sign-up is gone. */
  readonly onExpired: () => void;
}

/**
 * The one field of the form, in the order focus looks for the first error in.
 */
const consentOrder = ["acceptsDocuments"] as const;

/**
 * Picks what the page shows under its title.
 *
 * @param state - The state of the answer about the pending sign-up; nothing while there is no answer.
 * @param hasEnded - Whether the server answered a sign-up of the page that the pending sign-up is gone.
 * @param hasFailed - Whether a request for the pending sign-up has failed.
 * @returns The view.
 */
const viewOf = (state: "Pending" | "None" | undefined, hasEnded: boolean, hasFailed: boolean): PageView => {
  if (hasEnded || state === "None") {
    return "ended";
  }
  if (state === "Pending") {
    return "form";
  }
  return hasFailed ? "failed" : "checking";
};

/**
 * Reads the pending Google sign-up of this browser through the query of the api module, which asks once, also when
 * the development build mounts the page twice. A request that failed leaves the page in its failed view while the
 * page asks again, so the button that has keyboard focus stays. When an answer takes the place of that view,
 * keyboard focus goes to the title, and so it does when the ended view takes the place of the form.
 *
 * @returns The view, the address, the state of the request, and the two actions.
 */
const usePendingSignUp = (): PendingSignUp => {
  const { data, error, errorUpdateCount, isFetching, refetch } = useQuery(googlePendingSignUpQueryOptions());
  const [hasEnded, setHasEnded] = useState(false);

  const askAgain = (): void => {
    if (!isFetching) {
      void refetch().then(({ isSuccess }) => isSuccess && focusPageTitle());
    }
  };

  const end = (): void => {
    setHasEnded(true);
    focusPageTitle();
  };

  return {
    view: viewOf(data?.state, hasEnded, errorUpdateCount > 0),
    email: data?.email,
    isAsking: isFetching,
    error,
    failedTimes: errorUpdateCount,
    askAgain,
    end,
  };
};

/**
 * Builds the two props of the form message of the status block, in the active language: the checking text while
 * the page waits for an answer, the ended text as a problem when no sign-up is pending, and else the problem of the
 * failed request, which is the shared text of its kind with the trace id line when the server sent a trace id. An
 * aborted request is shown as a failed one, so the page never waits without a way on.
 *
 * @param pending - The pending sign-up as the page shows it.
 * @returns The props of the form message.
 */
const useStatusMessage = ({ view, isAsking, error, failedTimes }: PendingSignUp): FormMessageProps => {
  const { t } = useTranslation("account");
  const problemProps = useProblemProps();

  if (isAsking || view === "checking") {
    return { status: { tone: "progress", text: t("googleSignUp.checking") } };
  }
  if (view === "ended") {
    return { problem: { text: t("googleSignUp.ended"), alertKey: failedTimes } };
  }
  const ownProblem = toFormProblem(toRequestDisplayState(error, "failed"), "googleSignUp");
  const problem: FormProblem = ownProblem ?? { text: { namespace: "common", key: "request.failed" } };
  return { problem: problemProps(problem, failedTimes) };
};

/**
 * The status block of the page, shown in every view but the form. While the page waits for the answer about the
 * pending sign-up it holds one status line with the checking text. When no sign-up is pending it holds the ended
 * text as an alert, which is added after the answer and so is never part of the first paint. After a failed request
 * it holds the problem as an alert, the trace id line when there is one, and "Try again" 16 px under them; while
 * the page asks again the block is marked with `aria-busy`, the status line holds the checking text and the button
 * waits. A problem that comes back is a new alert element, so it is announced again. The block is at most 560 px
 * wide and its texts wrap.
 *
 * @param props - The pending sign-up as the page shows it.
 * @returns The block with the form message and, after a failure, the button.
 */
const PendingStatus = (props: PendingSignUp) => {
  const message = useStatusMessage(props);
  const { view, isAsking, askAgain } = props;

  return (
    <div className={styles["status"]} aria-busy={isAsking}>
      <FormMessage {...message} />
      {view === "failed" ? (
        <TryAgainButton className={styles["retry"]} isWaiting={isAsking} onPress={askAgain} />
      ) : null}
    </div>
  );
};

/**
 * The state and the actions of the consent form: whether the box is ticked, its error line, the request and the
 * submit handler.
 *
 * The box is not ticked at first, on every mount of the form. A submit checks it: without the tick nothing is sent,
 * the old message leaves, the error line shows under the box and keyboard focus goes to the box. With the tick the
 * form sends the acceptance, the two version names of the app's documents and the interface language, and nothing
 * of the address: the server reads the address and the Google account from its own cookie. The call of the api
 * module asks the session again after the server accepted the sign-up, and never sends an accepted sign-up a second
 * time: when the session request failed, the next submit asks only for the session again. When the server answers
 * that the pending sign-up is gone, `onExpired` is called.
 *
 * @param onExpired - Called when the server answers that the pending sign-up is gone.
 * @returns Whether the box is ticked, its ref and its error line, the request's state and message, `checkAndSend`
 * for a submit and `tick` for a change of the box.
 */
const useConsentForm = (onExpired: () => void) => {
  const { language } = useTranslation("account");
  const { mutateAsync } = useGoogleSignUp();
  const { send, isSending, message, submit } = useFormRequest("googleSignUp");
  const [isTicked, setIsTicked] = useState(false);
  const boxRef = useRef<HTMLInputElement>(null);
  const { show, showRefused, hide, lineOf } = useErrorLines(consentOrder, { acceptsDocuments: boxRef });

  const sendAcceptance = async (): Promise<void> => {
    const { terms: termsVersion, privacy: privacyVersion } = documentVersions;
    const data = { acceptsDocuments: isTicked, termsVersion, privacyVersion, language };
    const outcome = await send(() => mutateAsync({ data }));
    showRefused(outcome);
    if (outcome?.kind === "problem" && outcome.code === "GoogleSignUpExpired") {
      onExpired();
    }
  };

  const checkAndSend = (): void => {
    const showBoxError = (): boolean => show({ acceptsDocuments: checkConsent(isTicked) });
    submit(showBoxError, () => void sendAcceptance());
  };

  const tick = (isNowTicked: boolean): void => {
    setIsTicked(isNowTicked);
    hide("acceptsDocuments");
  };

  return { isTicked, boxRef, boxLine: lineOf("acceptsDocuments"), isSending, message, checkAndSend, tick };
};

/**
 * The form view of the page: the sentence, the address that came from Google as a description list with one term
 * and one value, and the form with the consent box, the button "Create account" and the form message.
 *
 * The address is rendered as text and cannot be edited; it may break anywhere, so a long one stays inside the text
 * column. The consent box has the label of the sign-up form and is never ticked at first. A submit, by Enter or by
 * the button, checks the box and sends the request only when it is ticked. While the request runs the form is
 * marked with `aria-busy` and the button with `aria-disabled`, so keyboard focus stays on it and a second submit
 * sends nothing. After a sign-up that went well the form shows no text: the session answer is new, and the guard of
 * the route moves the user to the account page. A field error of the server for the acceptance shows on the box,
 * and every other problem in the form message. The page says nothing about a password.
 *
 * @param props - The address, and the callback of a sign-up the server no longer holds.
 * @returns The sentence, the address and the form.
 */
const ConsentForm = ({ email, onExpired }: ConsentFormProps) => {
  const { t } = useTranslation("account");
  const { isTicked, boxRef, boxLine, isSending, message, checkAndSend, tick } = useConsentForm(onExpired);

  const submitForm: SubmitEventHandler<HTMLFormElement> = (event) => {
    event.preventDefault();
    checkAndSend();
  };

  return (
    <>
      <p className={pageStyles["text"]}>{t("googleSignUp.sentence")}</p>
      <dl className={styles["pair"]}>
        <dt className={styles["term"]}>{t("field.email")}</dt>
        <dd className={styles["value"]}>{email}</dd>
      </dl>
      <form className={pageStyles["form"]} noValidate aria-busy={isSending} onSubmit={submitForm}>
        <CheckboxField
          ref={boxRef}
          required
          checked={isTicked}
          {...boxLine}
          onChange={(event) => {
            tick(event.target.checked);
          }}
        >
          <ConsentLabel />
        </CheckboxField>
        <PrimaryButton type="submit" className={pageStyles["submit"]} aria-disabled={isSending}>
          {t("signUp.submit")}
        </PrimaryButton>
        <FormMessage {...message} />
      </form>
    </>
  );
};

/**
 * The consent page of a Google sign-up at `/sign-up/google`, which the server opens after a trip to Google for an
 * address that has no account yet. Its title is the one `h1` of the page, the same in every state.
 *
 * The page asks the server once whose sign-up waits in this browser and shows a checking line meanwhile. With a
 * pending sign-up it shows the form view: the address that came from Google, the consent box and "Create account".
 * With none, and when the server answers a submit that the sign-up is gone, it shows the ended text as an alert.
 * When the request failed it shows the shared text of the request kind, the trace id line when the server sent a
 * trace id, and "Try again". The link "Back to sign up" is on the page in the form view and in the ended view, 16 px
 * under what is above it, and stays in the tab. The page is reached by a full load, so it moves no focus when it
 * opens; after "Try again" brought an answer, and after the ended view took the place of the form, keyboard focus
 * is on the title.
 *
 * @returns The section with the title, the view and the link.
 */
export const GoogleSignUpScreen = () => {
  const { t } = useTranslation("account");
  const pending = usePendingSignUp();
  const { view, email, end } = pending;

  return (
    <section>
      <PageTitle>{t("googleSignUp.title")}</PageTitle>
      {view === "form" ? <ConsentForm email={email} onExpired={end} /> : <PendingStatus {...pending} />}
      {view === "form" || view === "ended" ? (
        <div className={pageStyles["links"]}>
          <Link to="/sign-up" className={textLinkClassName()}>
            {t("googleSignUp.back")}
          </Link>
        </div>
      ) : null}
    </section>
  );
};
