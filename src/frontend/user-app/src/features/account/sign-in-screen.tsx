import { Link } from "@tanstack/react-router";
import { useRef, useState } from "react";
import type { ChangeEvent, SubmitEventHandler } from "react";
import { useSignIn } from "@/api";
import type { SignInRequestDto } from "@/api";
import { RichText, useTranslation } from "@/shared/i18n";
import { FormMessage, PageTitle, PasswordField, PrimaryButton, textLinkClassName } from "@/shared/ui";
import styles from "./account-pages.module.css";
import { EmailField } from "./email-field";
import { checkEmail, checkSignInPassword } from "./field-checks";
import { GoogleBlock } from "./google-block";
import { GoogleNotice } from "./google-notice";
import { SignInResend } from "./sign-in-resend";
import { useErrorLines } from "./use-error-lines";
import type { FieldInputs } from "./use-error-lines";
import { useFormRequest } from "./use-form-request";
import type { FormRequest } from "./use-form-request";

/**
 * A field of the sign-in form, by the name of its member in the request body.
 */
type SignInField = "email" | "password";

/**
 * The fields in the order of the form: focus goes to the first of them that has an error.
 */
const signInFields = ["email", "password"] as const;

const noValues: Readonly<Record<SignInField, string>> = { email: "", password: "" };

/**
 * The state and the actions of the sign-in form: what the two fields hold, their error lines, which follow the
 * shared rule of the error lines of the account forms, the request, and the address the server answered "address
 * not verified" for.
 *
 * A submit checks both fields in the browser: the address by the server's rule, the password only for being there.
 * A failed check sends nothing, removes the old message and sets the error lines. A passed check sends the address
 * without the blanks around it and the password as typed. A field error of the server is shown on its field, as a
 * failed check is. After the answer "address not verified" the hook remembers the address it sent, until the next
 * submit or a change of the e-mail field. A submit while a request runs does nothing, and neither does a submit or
 * a `send` while the other request of the page runs, which is the start of a trip to Google. The hook never
 * navigates: the sign-in call ends after the session was asked again, and the guards follow the session.
 *
 * @param inputs - The inputs of the two fields.
 * @param isOtherSending - Whether the other request of the page runs.
 * @returns The values, `lineOf` for the error line of a field, the remembered address, the request's state and
 * message, `send` for another call of the page, and the handlers of the form.
 */
const useSignInForm = (inputs: FieldInputs<SignInField>, isOtherSending: boolean) => {
  const request = useFormRequest("signIn");
  const signIn = useSignIn();
  const { show, showRefused, hide, lineOf } = useErrorLines(signInFields, inputs);
  const [values, setValues] = useState(noValues);
  const [unverified, setUnverified] = useState<string>();

  const send: FormRequest["send"] = async (run, successText) => {
    if (isOtherSending) {
      return undefined;
    }
    const outcome = await request.send(run, successText);
    showRefused(outcome);
    return outcome;
  };

  const signInWith = async (data: SignInRequestDto): Promise<void> => {
    const outcome = await send(() => signIn.mutateAsync({ data }));
    if (outcome?.kind === "problem" && outcome.code === "EmailNotVerified") {
      setUnverified(data.email);
    }
  };

  const submit: SubmitEventHandler<HTMLFormElement> = (event) => {
    event.preventDefault();
    if (isOtherSending) {
      return;
    }
    request.submit(
      () => {
        setUnverified(undefined);
        return show({ email: checkEmail(values.email), password: checkSignInPassword(values.password) });
      },
      () => {
        void signInWith({ email: values.email.trim(), password: values.password });
      },
    );
  };

  const change =
    (field: SignInField) =>
    (event: ChangeEvent<HTMLInputElement>): void => {
      const { value } = event.target;
      setValues((typed) => ({ ...typed, [field]: value }));
      hide(field);
      if (field === "email") {
        setUnverified(undefined);
      }
    };

  return { values, lineOf, unverified, isSending: request.isSending, message: request.message, send, submit, change };
};

/**
 * The two links under the sign-in form: to the forgot-password page, and the line with the link to the sign-up
 * page. Both are router links, so they stay in the tab.
 *
 * @returns The link and the line.
 */
const SignInLinks = () => {
  const { t } = useTranslation("account");

  return (
    <>
      <Link to="/forgot-password" className={textLinkClassName()}>
        {t("signIn.forgot")}
      </Link>
      <span>
        <RichText
          ns="account"
          i18nKey="signIn.noAccount"
          marks={{ link: <Link to="/sign-up" className={textLinkClassName()} /> }}
        />
      </span>
    </>
  );
};

/**
 * The props of {@link SignInScreen}.
 */
export interface SignInScreenProps {
  /**
   * The return address of the page, as its address holds it. The screen only passes it on to the start of a trip to
   * Google, and never follows it: the guard of the page decides where a signed-in user goes.
   */
  readonly returnTo?: string | undefined;

  /**
   * The `google` value of the address of the page, as it is: the result of a trip to Google, which the callback of
   * the server wrote. The page notice compares it with the codes of the page and never shows it.
   */
  readonly google?: string | undefined;

  /** Called when the page notice has read the value, so the route takes it out of the address. */
  readonly onGoogleRead?: (() => void) | undefined;
}

const nothingToRemove = (): void => undefined;

/**
 * The place of the page notice on the sign-in page, between the title and the form. A page whose address never
 * held a `google` value has no notice at all, so it holds no status element beside those of the form and of the
 * Google block. From the first value on, the notice is on the page and stays, also after the value has left the
 * address: it is mounted in the render that first holds a value, with its status element empty, and writes its text
 * later.
 *
 * @param props - The value of the address and the callback.
 * @returns The page notice, or nothing for a page that never held a value.
 */
const SignInNotice = ({
  google,
  onGoogleRead = nothingToRemove,
}: Pick<SignInScreenProps, "google" | "onGoogleRead">) => {
  const [isOnPage, setIsOnPage] = useState(google !== undefined);

  if (google !== undefined && !isOnPage) {
    setIsOnPage(true);
  }

  return isOnPage ? <GoogleNotice value={google} onRead={onGoogleRead} /> : null;
};

/**
 * The sign-in page at `/sign-in`: the title, the form with the e-mail address and the password, and under it the
 * Google block, the link to the forgot-password page and the line with the link to the sign-up page.
 *
 * After a trip to Google that did not sign anybody in, the address of the page holds a result code, and the page
 * notice shows its text between the title and the form: 16 px under the title and 24 px above the first field,
 * where the visitor reads first, because the texts say what to do with the password form. The notice is written
 * after the page is on the screen, moves no focus, and stays until the page is left: typing, a submit and a
 * refusal of the form leave it as it is, and the form keeps its own message inside the form.
 *
 * The form opens empty and moves no focus. A submit, by Enter in a field or by the button, checks both fields in
 * the browser and sends nothing while one fails; the password has no length rule here, because it was chosen under
 * the rule of its own time. While the request runs the form is marked with `aria-busy` and the button with
 * `aria-disabled`, and a second submit sends nothing. A sign-in that went well shows no text: the call ends after
 * the session was asked again, so the header and the guards follow at once, and the page itself moves nowhere. When
 * the server accepted the sign-in and the session request after it fails, the form message shows the shared text of
 * that failure, with the trace id line when the server sent one, and the button "Sign in" is the way to try again. A
 * refused sign-in shows the text of its problem code in the form message: one text for a wrong address and a wrong
 * password alike, one for too many attempts, and one for an address that is not verified. After that last answer
 * the button "Send the e-mail again" is shown under the form message and above the Google block. The fields keep
 * what was typed after every failure, and the password is in no message.
 *
 * The page sends one request at a time. While the start of a trip to Google runs, the button "Sign in" and the
 * button "Send the e-mail again" are marked with `aria-disabled` and start nothing, and while a request of the
 * password form runs the Google button waits. Enter in a field submits the password form and never presses the
 * Google button. Each message belongs to its own button: the form message to the password form, and the message of
 * the Google block to its button.
 *
 * @param props - The return address of the page, the result of a trip to Google and the callback for it.
 * @returns The section with the title, the page notice, the form, the send-again part, the Google block and the
 * links.
 */
export const SignInScreen = ({ returnTo, google, onGoogleRead }: SignInScreenProps) => {
  const { t } = useTranslation("account");
  const emailRef = useRef<HTMLInputElement>(null);
  const passwordRef = useRef<HTMLInputElement>(null);
  const [isGoogleSending, setIsGoogleSending] = useState(false);
  const form = useSignInForm({ email: emailRef, password: passwordRef }, isGoogleSending);
  const isWaiting = form.isSending || isGoogleSending;

  return (
    <section>
      <PageTitle>{t("signIn.title")}</PageTitle>
      <SignInNotice google={google} onGoogleRead={onGoogleRead} />
      <form className={styles["form"]} noValidate aria-busy={form.isSending} onSubmit={form.submit}>
        <div className={styles["fields"]}>
          <EmailField
            ref={emailRef}
            label={t("field.email")}
            autoComplete="username"
            value={form.values.email}
            onChange={form.change("email")}
            {...form.lineOf("email")}
          />
          <PasswordField
            ref={passwordRef}
            label={t("field.password")}
            showLabel={t("field.showPassword")}
            autoComplete="current-password"
            required
            value={form.values.password}
            onChange={form.change("password")}
            {...form.lineOf("password")}
          />
        </div>
        <PrimaryButton type="submit" className={styles["submit"]} aria-disabled={isWaiting}>
          {t("signIn.submit")}
        </PrimaryButton>
        <FormMessage {...form.message} />
      </form>
      <div className={styles["links"]}>
        <SignInResend address={form.unverified} send={form.send} isSending={isWaiting} />
        <GoogleBlock
          page="signIn"
          returnTo={returnTo}
          isOtherSending={form.isSending}
          onSendingChange={setIsGoogleSending}
        />
        <SignInLinks />
      </div>
    </section>
  );
};
