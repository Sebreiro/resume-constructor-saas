import { Link } from "@tanstack/react-router";
import { useEffect, useRef, useState } from "react";
import type { ChangeEvent } from "react";
import { useResetPassword } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { focusPageTitle, FormMessage, PageTitle, PasswordField, PrimaryButton, textLinkClassName } from "@/shared/ui";
import styles from "./account-pages.module.css";
import { checkNewPassword, passwordMinLength } from "./field-checks";
import { useLinkFragment } from "./link-fragment";
import type { LinkFragment } from "./link-fragment";
import { useErrorLines } from "./use-error-lines";
import { useFormRequest } from "./use-form-request";

/**
 * A view of the reset page: the form, the view after a reset that went well, or the view of a link that does not
 * work.
 */
type ResetView = "form" | "done" | "link";

/**
 * The one field of the form, by the name of its member in the request body.
 */
const formFields = ["newPassword"] as const;

/**
 * The props of {@link MessageView}.
 */
interface MessageViewProps {
  /** The title of the view. */
  readonly title: string;

  /** The one sentence of the view. */
  readonly text: string;

  /** Whether the sentence is an alert. */
  readonly isAlert: boolean;

  /** The page the link of the view opens. */
  readonly linkTo: "/sign-in" | "/forgot-password";

  /** The text of the link. */
  readonly linkText: string;
}

/**
 * The props of {@link ResetForm}.
 */
interface ResetFormProps {
  /** The account id and the token of the link that opened the page. */
  readonly link: LinkFragment;

  /** Called when the reset went well and the session was asked again. */
  readonly onDone: () => void;

  /** Called when the server answered that the link is used, expired or broken. */
  readonly onLinkInvalid: () => void;
}

/**
 * The props of {@link ResetViews}.
 */
interface ResetViewsProps {
  /** The account id and the token of the link in the address; nothing for an address with no link. */
  readonly link: LinkFragment | undefined;
}

/**
 * Keeps which view the page shows. After one view took the place of another, keyboard focus is on the title of the
 * view now shown; the first view of a page moves no focus.
 *
 * @param first - The view the page opens with.
 * @returns The view, and `show` to put another in its place.
 */
const useResetView = (first: ResetView) => {
  const [shown, setShown] = useState({ view: first, changes: 0 });

  useEffect(() => {
    if (shown.changes > 0) {
      focusPageTitle();
    }
  }, [shown.changes]);

  const show = (view: ResetView): void => {
    setShown(({ changes }) => ({ view, changes: changes + 1 }));
  };

  return { view: shown.view, show };
};

/**
 * The state of the reset form: the password as typed, the request, and the error line of the field, which follows
 * the shared rule of the error lines of the account forms.
 *
 * A submit checks the password in the browser. A failed check sends nothing, removes the old message and shows the
 * error line. A passed check sends the account id and the token of the link with the password as typed. The call
 * reports success only after the session was asked again; then `onDone` runs. The server's link code runs
 * `onLinkInvalid`, a field error of the server shows on the field, and every other failure is the problem of the
 * form message. A submit while the request runs does nothing, and a change of the field removes its error line.
 *
 * @param props - The link, and what the page does after a reset that went well and after a refused link.
 * @returns What the form renders: the field's value, ref and error line, the handlers, whether the request runs,
 * and the props of the form message.
 */
const useResetForm = ({ link: { accountId, token }, onDone, onLinkInvalid }: ResetFormProps) => {
  const { mutateAsync } = useResetPassword();
  const request = useFormRequest("reset");
  const [password, setPassword] = useState("");
  const fieldRef = useRef<HTMLInputElement>(null);
  const { show, showRefused, hide, lineOf } = useErrorLines(formFields, { newPassword: fieldRef });

  const reset = async (): Promise<void> => {
    const outcome = await request.send(() => mutateAsync({ data: { accountId, token, newPassword: password } }));
    showRefused(outcome);
    if (outcome?.kind === "ok") {
      onDone();
    }
    if (outcome?.kind === "problem" && outcome.code === "LinkInvalid") {
      onLinkInvalid();
    }
  };

  const submit = (formEvent: { readonly preventDefault: () => void }): void => {
    formEvent.preventDefault();
    request.submit(
      () => show({ newPassword: checkNewPassword(password) }),
      () => {
        void reset();
      },
    );
  };

  const change = (inputEvent: ChangeEvent<HTMLInputElement>): void => {
    setPassword(inputEvent.target.value);
    hide("newPassword");
  };

  const { isSending, message } = request;

  return { password, fieldRef, line: lineOf("newPassword"), isSending, message, submit, change };
};

/**
 * The form view under its title: the new-password field with its hint and "Show password", the submit button and
 * the form message. While the request runs the form is marked with `aria-busy` and the button with `aria-disabled`,
 * so keyboard focus stays on it. The password stays in the field after every failure and is shown in no message.
 *
 * @param props - The link, and what the page does after a reset that went well and after a refused link.
 * @returns The form.
 */
const ResetForm = (props: ResetFormProps) => {
  const { t } = useTranslation("account");
  const { password, fieldRef, line, isSending, message, submit, change } = useResetForm(props);

  return (
    <form className={styles["form"]} noValidate aria-busy={isSending} onSubmit={submit}>
      <div className={styles["fields"]}>
        <PasswordField
          ref={fieldRef}
          label={t("field.newPassword")}
          hint={t("field.passwordHint", { min: passwordMinLength })}
          showLabel={t("field.showPassword")}
          autoComplete="new-password"
          required
          value={password}
          {...line}
          onChange={change}
        />
      </div>
      <PrimaryButton type="submit" className={styles["submit"]} aria-disabled={isSending}>
        {t("reset.submit")}
      </PrimaryButton>
      <FormMessage {...message} />
    </form>
  );
};

/**
 * A view with no form: its title, one sentence, and one link to another page of the app, with the link look.
 *
 * @param props - The title, the sentence and whether it is an alert, and the link.
 * @returns The title, the sentence and the link.
 */
const MessageView = ({ title, text, isAlert, linkTo, linkText }: MessageViewProps) => (
  <>
    <PageTitle>{title}</PageTitle>
    <p className={styles["text"]} role={isAlert ? "alert" : undefined}>
      {text}
    </p>
    <div className={styles["links"]}>
      <Link to={linkTo} className={textLinkClassName()}>
        {linkText}
      </Link>
    </div>
  </>
);

/**
 * The view after a reset that went well: the password is saved, and the link leads to the sign-in page.
 *
 * @returns The view.
 */
const DoneView = () => {
  const { t } = useTranslation("account");

  return (
    <MessageView
      title={t("reset.doneTitle")}
      text={t("reset.doneText")}
      isAlert={false}
      linkTo="/sign-in"
      linkText={t("link.goToSignIn")}
    />
  );
};

/**
 * The view of a link that does not work: the address had no link, or the server answered that the link is used,
 * expired or broken. Its sentence is an alert, and its link leads to the page that asks for a new link.
 *
 * @returns The view.
 */
const LinkView = () => {
  const { t } = useTranslation("account");

  return (
    <MessageView
      title={t("reset.linkTitle")}
      text={t("problem.resetLinkInvalid")}
      isAlert
      linkTo="/forgot-password"
      linkText={t("reset.askNewLink")}
    />
  );
};

/**
 * The three views of the reset page for one link, each with its title as the one `h1`.
 *
 * With a link the form view shows; with none the link view shows and nothing is sent. The reset request is sent
 * only by a submit of the form. After a reset that went well the done view shows; the call has asked the session
 * again by then, and the server's answer ended the session of this browser, so the link to the sign-in page is not
 * sent on. The server's code for a used, expired or broken link shows the link view. After one view took the place
 * of another, keyboard focus is on the title.
 *
 * @param props - The link of the address.
 * @returns The view.
 */
const ResetViews = ({ link }: ResetViewsProps) => {
  const { t } = useTranslation("account");
  const { view, show } = useResetView(link === undefined ? "link" : "form");
  const formLink = view === "form" ? link : undefined;

  return (
    <>
      {view === "done" ? <DoneView /> : null}
      {view === "link" ? <LinkView /> : null}
      {formLink === undefined ? null : (
        <>
          <PageTitle>{t("reset.title")}</PageTitle>
          <ResetForm
            link={formLink}
            onDone={() => {
              show("done");
            }}
            onLinkInvalid={() => {
              show("link");
            }}
          />
        </>
      )}
    </>
  );
};

/**
 * The reset-password page at `/reset-password`, which a link of an e-mail opens. It has three views: the form, the
 * view after a reset that went well, and the view of a link that does not work.
 *
 * The page takes the account id and the token from the fragment of the address, which leaves the address at once,
 * and keeps them in its state only. A link that arrives while the page is open, as when a user pastes it into the
 * tab, starts the views anew: the page shows the empty form for the new link, whatever it showed before, as a new
 * open of the page does, and moves no focus.
 *
 * @returns The section with the view.
 */
export const ResetPasswordScreen = () => {
  const { link, laterLinks } = useLinkFragment();

  return (
    <section>
      <ResetViews key={laterLinks} link={link} />
    </section>
  );
};
