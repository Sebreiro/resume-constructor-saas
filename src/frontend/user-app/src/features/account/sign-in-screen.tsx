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
 * submit or a change of the e-mail field. A submit while a request runs does nothing. The hook never navigates:
 * the sign-in call ends after the session was asked again, and the guards follow the session.
 *
 * @param inputs - The inputs of the two fields.
 * @returns The values, `lineOf` for the error line of a field, the remembered address, the request's state and
 * message, `send` for another call of the page, and the handlers of the form.
 */
const useSignInForm = (inputs: FieldInputs<SignInField>) => {
  const request = useFormRequest("signIn");
  const signIn = useSignIn();
  const { show, showRefused, hide, lineOf } = useErrorLines(signInFields, inputs);
  const [values, setValues] = useState(noValues);
  const [unverified, setUnverified] = useState<string>();

  const send: FormRequest["send"] = async (run, successText) => {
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
 * The sign-in page at `/sign-in`: the title, the form with the e-mail address and the password, and under it the
 * link to the forgot-password page and the line with the link to the sign-up page.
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
 * the button "Send the e-mail again" is shown under the form message and above the links. The fields keep what was
 * typed after every failure, and the password is in no message.
 *
 * @returns The section with the title, the form, the send-again part and the links.
 */
export const SignInScreen = () => {
  const { t } = useTranslation("account");
  const emailRef = useRef<HTMLInputElement>(null);
  const passwordRef = useRef<HTMLInputElement>(null);
  const form = useSignInForm({ email: emailRef, password: passwordRef });

  return (
    <section>
      <PageTitle>{t("signIn.title")}</PageTitle>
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
        <PrimaryButton type="submit" className={styles["submit"]} aria-disabled={form.isSending}>
          {t("signIn.submit")}
        </PrimaryButton>
        <FormMessage {...form.message} />
      </form>
      <div className={styles["links"]}>
        <SignInResend address={form.unverified} send={form.send} isSending={form.isSending} />
        <SignInLinks />
      </div>
    </section>
  );
};
