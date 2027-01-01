import { Link } from "@tanstack/react-router";
import { useRef, useState } from "react";
import type { RefObject, SubmitEventHandler } from "react";
import { useSignUp } from "@/api";
import { RichText, useTranslation } from "@/shared/i18n";
import { documentVersions } from "@/shared/legal";
import { CheckboxField, FormMessage, PasswordField, PrimaryButton, TextLink, textLinkClassName } from "@/shared/ui";
import styles from "./account-pages.module.css";
import { EmailField } from "./email-field";
import { checkConsent, checkEmail, checkNewPassword, passwordMinLength } from "./field-checks";
import { GoogleBlock } from "./google-block";
import ownStyles from "./sign-up-screen.module.css";
import { useErrorLines } from "./use-error-lines";
import type { ErrorLines, FieldErrorsOf } from "./use-error-lines";
import { useFormRequest } from "./use-form-request";
import type { FormRequestOutcome } from "./use-form-request";

/**
 * The props of {@link SignUpForm}.
 */
export interface SignUpFormProps {
  /** The address the e-mail field holds at first. */
  readonly initialAddress: string;

  /** Whether the consent box is ticked at first. */
  readonly initialConsent: boolean;

  /** Called after a request that went well, with the address that was sent, which has no blanks around it. */
  readonly onSent: (email: string) => void;
}

/**
 * What a visitor enters into the form, by the names of the members of the request body.
 */
interface SignUpValues {
  /** The address as it was typed. */
  readonly email: string;

  /** The password as it was typed. */
  readonly password: string;

  /** Whether the consent box is ticked. */
  readonly acceptsDocuments: boolean;
}

type SignUpField = keyof SignUpValues;

/**
 * The ref of an input of the form, for the focus move after a failed submit.
 */
type InputRef = RefObject<HTMLInputElement | null>;

/**
 * The fields in the order of the form, which is the order focus looks for the first error in.
 */
const fieldOrder: readonly SignUpField[] = ["email", "password", "acceptsDocuments"];

/**
 * Runs the browser's checks of the three fields.
 *
 * @param values - What the form holds.
 * @returns The broken rule of each field that fails its check.
 */
const checkValues = ({ email, password, acceptsDocuments }: SignUpValues): FieldErrorsOf<SignUpField> => ({
  email: checkEmail(email),
  password: checkNewPassword(password),
  acceptsDocuments: checkConsent(acceptsDocuments),
});

/**
 * Keeps the error lines of the three fields, by the shared rule of the error lines of the account forms, and the
 * refs the three inputs take. A field's line leaves when the field changes, and the others stay.
 *
 * @returns What the shared hook of the error lines gives, and the refs the three inputs take.
 */
const useSignUpLines = () => {
  const emailRef = useRef<HTMLInputElement>(null);
  const passwordRef = useRef<HTMLInputElement>(null);
  const consentRef = useRef<HTMLInputElement>(null);
  const lines = useErrorLines(fieldOrder, { email: emailRef, password: passwordRef, acceptsDocuments: consentRef });

  return { ...lines, inputRefs: { emailRef, passwordRef, consentRef } };
};

/**
 * A sign-up request the form sent.
 */
interface SentValues {
  /** How the request ended; `undefined` when a request ran already, so nothing was sent. */
  readonly outcome: FormRequestOutcome<unknown> | undefined;

  /** The address the request carried, which has no blanks around it. */
  readonly email: string;
}

/**
 * Sends the sign-up request of the form through the one request hook of the account forms, which shows how it runs
 * and ends. The request carries the address without the blanks around it, the password as it was typed, the
 * acceptance, the two version names of the app's documents and the interface language.
 *
 * @returns `sendValues`, whether the request runs, the props of the form message, and `submit` of the request hook.
 */
const useSignUpRequest = () => {
  const { language } = useTranslation("account");
  const signUp = useSignUp();
  const { send, isSending, message, submit } = useFormRequest("signUp");

  const sendValues = async ({ email, password, acceptsDocuments }: SignUpValues): Promise<SentValues> => {
    const data = {
      email: email.trim(),
      password,
      acceptsDocuments,
      termsVersion: documentVersions.terms,
      privacyVersion: documentVersions.privacy,
      language,
    };
    return { outcome: await send(() => signUp.mutateAsync({ data })), email: data.email };
  };

  return { sendValues, isSending, message, submit };
};

/**
 * The label of the consent box: the sentence with a link to each document. Each link opens a new tab, so the form
 * keeps what was typed, and a click on a link follows it without ticking the box.
 *
 * @returns The sentence with its two links.
 */
const ConsentLabel = () => (
  <RichText
    ns="account"
    i18nKey="signUp.consent"
    marks={{ terms: <TextLink href="/terms" newTab />, privacy: <TextLink href="/privacy" newTab /> }}
  />
);

/**
 * The line under the Google block, for a visitor who has an account: a sentence with a link to the sign-in page,
 * which stays in the tab.
 *
 * @returns The line.
 */
const SignInLine = () => (
  <p className={ownStyles["line"]}>
    <RichText
      ns="account"
      i18nKey="signUp.haveAccount"
      marks={{ link: <Link to="/sign-in" className={textLinkClassName()} /> }}
    />
  </p>
);

/**
 * The props of {@link SignUpFields}.
 */
interface SignUpFieldsProps {
  /** What the form holds. */
  readonly values: SignUpValues;

  /** Gives the error line of a field as the props of its shared field. */
  readonly lineOf: ErrorLines<SignUpField>["lineOf"];

  /** The ref the e-mail input takes. */
  readonly emailRef: InputRef;

  /** The ref the password input takes. */
  readonly passwordRef: InputRef;

  /** The ref the consent box takes. */
  readonly consentRef: InputRef;

  /** Called with the field and its new value when the visitor changes a field. */
  readonly onChange: <Field extends SignUpField>(field: Field, value: SignUpValues[Field]) => void;
}

/**
 * The three fields of the sign-up form: the e-mail address, the password with its hint and "Show password", and the
 * consent box 24 px under them. Each field shows its error line with the text of its code, the same for a check of
 * the browser and for a field error of the server. The password input has no greatest length, so a pasted password
 * is never cut.
 *
 * @param props - The values, the error lines, the refs of the three inputs and the change handler.
 * @returns The fields.
 */
const SignUpFields = ({ values, lineOf, emailRef, passwordRef, consentRef, onChange }: SignUpFieldsProps) => {
  const { t } = useTranslation("account");

  return (
    <>
      <div className={styles["fields"]}>
        <EmailField
          ref={emailRef}
          label={t("field.email")}
          autoComplete="username"
          value={values.email}
          {...lineOf("email")}
          onChange={(event) => {
            onChange("email", event.target.value);
          }}
        />
        <PasswordField
          ref={passwordRef}
          label={t("field.password")}
          showLabel={t("field.showPassword")}
          hint={t("field.passwordHint", { min: passwordMinLength })}
          autoComplete="new-password"
          required
          value={values.password}
          {...lineOf("password")}
          onChange={(event) => {
            onChange("password", event.target.value);
          }}
        />
      </div>
      <div className={ownStyles["consent"]}>
        <CheckboxField
          ref={consentRef}
          required
          checked={values.acceptsDocuments}
          {...lineOf("acceptsDocuments")}
          onChange={(event) => {
            onChange("acceptsDocuments", event.target.checked);
          }}
        >
          <ConsentLabel />
        </CheckboxField>
      </div>
    </>
  );
};

/**
 * The state and the actions of the sign-up form: what the three fields hold, their error lines, the request, and the
 * handlers of the form.
 *
 * A submit runs the browser's checks. A failed check sends nothing, removes the old message, marks each failed field
 * with its error line and moves focus to the first of them. When every check passes, the request is sent; after it,
 * `onSent` is called when it went well, and a field error of the server shows on its field. A submit while the
 * other request of the page runs, which is the start of a trip to Google, does nothing.
 *
 * @param props - The address and the consent the form holds at first, and the callback of a request that went well.
 * @param isOtherSending - Whether the other request of the page runs.
 * @returns The values, `lineOf` for the error line of a field, the refs of the inputs, the request's state and
 * message, and the handlers of the form.
 */
const useSignUpForm = ({ initialAddress, initialConsent, onSent }: SignUpFormProps, isOtherSending: boolean) => {
  const { sendValues, isSending, message, submit } = useSignUpRequest();
  const [values, setValues] = useState<SignUpValues>({
    email: initialAddress,
    password: "",
    acceptsDocuments: initialConsent,
  });
  const { show, showRefused, hide, lineOf, inputRefs } = useSignUpLines();

  const sendForm = async (): Promise<void> => {
    const { outcome, email } = await sendValues(values);
    showRefused(outcome);
    if (outcome?.kind === "ok") {
      onSent(email);
    }
  };

  const submitForm: SubmitEventHandler<HTMLFormElement> = (event) => {
    event.preventDefault();
    if (isOtherSending) {
      return;
    }
    submit(
      () => show(checkValues(values)),
      () => {
        void sendForm();
      },
    );
  };

  const change: SignUpFieldsProps["onChange"] = (field, value) => {
    setValues((last) => ({ ...last, [field]: value }));
    hide(field);
  };

  return { values, lineOf, inputRefs, isSending, message, submitForm, change };
};

/**
 * The form view of the sign-up page: the form with the e-mail address, the password, the consent box, the submit
 * button and the form message, and under the form the Google block and the line with the link to the sign-in page.
 *
 * A submit, by Enter in a field or by the button, runs the browser's checks. A failed check sends nothing, removes
 * the old message, marks each failed field with its error line and moves focus to the first of them. So no request
 * is sent while the consent box is not ticked. When every check passes, the form sends the address without the
 * blanks around it, the password as it was typed, the acceptance, the two version names of the app's documents and
 * the interface language. While the request runs the form is marked with `aria-busy` and the button with
 * `aria-disabled`, so focus stays on it, a second submit sends nothing, and the fields stay editable. After it,
 * `onSent` is called when it went well; a field error of the server shows on its field, with focus on the first;
 * every other problem shows in the form message. The fields keep what was typed after every failure, and no
 * message holds the password.
 *
 * The page sends one request at a time. While the start of a trip to Google runs, the submit button is marked with
 * `aria-disabled` and a submit sends nothing, and while the request of the form runs the Google button waits. Enter
 * in a field submits the form and never presses the Google button. The consent box belongs to the form only: the
 * Google button works whether it is ticked or not, because a sign-up with Google asks for the acceptance on a page
 * of its own. Each message belongs to its own button.
 *
 * @param props - The address and the consent the form holds at first, and the callback of a request that went well.
 * @returns The form, the Google block and the line.
 */
export const SignUpForm = (props: SignUpFormProps) => {
  const { t } = useTranslation("account");
  const [isGoogleSending, setIsGoogleSending] = useState(false);
  const { values, lineOf, inputRefs, isSending, message, submitForm, change } = useSignUpForm(props, isGoogleSending);

  return (
    <>
      <form className={styles["form"]} noValidate aria-busy={isSending} onSubmit={submitForm}>
        <SignUpFields values={values} lineOf={lineOf} {...inputRefs} onChange={change} />
        <PrimaryButton type="submit" className={styles["submit"]} aria-disabled={isSending || isGoogleSending}>
          {t("signUp.submit")}
        </PrimaryButton>
        <FormMessage {...message} />
      </form>
      <div className={styles["links"]}>
        <GoogleBlock page="signUp" isOtherSending={isSending} onSendingChange={setIsGoogleSending} />
      </div>
      <SignInLine />
    </>
  );
};
