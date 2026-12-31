import { Link } from "@tanstack/react-router";
import { useRef, useState } from "react";
import type { RefObject } from "react";
import { toRequestDisplayState, useSignUp } from "@/api";
import { RichText, useTranslation } from "@/shared/i18n";
import { documentVersions } from "@/shared/legal";
import { CheckboxField, FormMessage, PasswordField, PrimaryButton, TextLink, textLinkClassName } from "@/shared/ui";
import styles from "./account-pages.module.css";
import { EmailField } from "./email-field";
import { checkConsent, checkEmail, checkNewPassword, passwordMinLength } from "./field-checks";
import type { FieldError } from "./field-checks";
import { fieldErrorText, fieldErrorsOfPage } from "./form-texts";
import ownStyles from "./sign-up-screen.module.css";
import { useFormRequest } from "./use-form-request";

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
 * The error of each field, or nothing for a field without one.
 */
type FieldErrors = Readonly<Record<SignUpField, FieldError | undefined>>;

/**
 * The ref of an input of the form, for the focus move after a failed submit.
 */
type InputRef = RefObject<HTMLInputElement | null>;

/**
 * The error lines the form shows.
 */
interface ShownErrors {
  /** The shown error of each field: of the browser's checks, or of the server. */
  readonly errors: FieldErrors;

  /** The field whose line is an alert, which it is when focus was already on the first field with an error. */
  readonly alertField: SignUpField | undefined;

  /** How many times errors were shown: the alert key of the line. */
  readonly count: number;
}

/**
 * The fields in the order of the form, which is the order focus looks for the first error in.
 */
const fieldOrder: readonly SignUpField[] = ["email", "password", "acceptsDocuments"];

const noErrors: FieldErrors = { email: undefined, password: undefined, acceptsDocuments: undefined };

const nothingShown: ShownErrors = { errors: noErrors, alertField: undefined, count: 0 };

const hasError = (errors: FieldErrors): boolean => fieldOrder.some((field) => errors[field] !== undefined);

/**
 * Runs the browser's checks of the three fields.
 *
 * @param values - What the form holds.
 * @returns The broken rule of each field that fails its check.
 */
const checkValues = ({ email, password, acceptsDocuments }: SignUpValues): FieldErrors => ({
  email: checkEmail(email),
  password: checkNewPassword(password),
  acceptsDocuments: checkConsent(acceptsDocuments),
});

/**
 * Reads the field errors of a rejected sign-up call.
 *
 * @param error - What the call rejected with.
 * @returns The server's first error of each field of the form; none for a rejection that is no refusal of a value.
 */
const serverErrorsOf = (error: unknown): FieldErrors => ({
  ...noErrors,
  ...fieldErrorsOfPage(toRequestDisplayState(error, "failed"), "signUp").errors,
});

/**
 * Keeps the error lines of the form. Showing errors moves focus to the first field that has one, in the order of
 * the form, so a screen reader reads its line as the field's description. When focus is already on that field no
 * focus move would read the line, so the line is then an alert that is a new element each time. A field's line
 * leaves when the field changes, and the others stay.
 *
 * @returns The shown lines, `show` for the errors of a submit, `hide` for the line of one field, and the refs the
 * three inputs take.
 */
const useShownErrors = () => {
  const [shown, setShown] = useState(nothingShown);
  const emailRef = useRef<HTMLInputElement>(null);
  const passwordRef = useRef<HTMLInputElement>(null);
  const consentRef = useRef<HTMLInputElement>(null);

  const show = (errors: FieldErrors): void => {
    const inputs = { email: emailRef.current, password: passwordRef.current, acceptsDocuments: consentRef.current };
    const first = fieldOrder.find((field) => errors[field] !== undefined);
    const input = first === undefined ? null : inputs[first];
    const alertField = input !== null && document.activeElement === input ? first : undefined;
    setShown(({ count }) => ({ errors, alertField, count: count + 1 }));
    input?.focus();
  };

  const hide = (field: SignUpField): void => {
    setShown((last) => ({ ...last, errors: { ...last.errors, [field]: undefined } }));
  };

  return { shown, show, hide, inputRefs: { emailRef, passwordRef, consentRef } };
};

/**
 * How a sign-up request ended, as the form acts on it.
 */
interface SentValues {
  /** The address that was sent, when the request went well. */
  readonly sentTo: string | undefined;

  /** The server's field errors, when it refused a value of a field of the form. */
  readonly fieldErrors: FieldErrors | undefined;
}

/**
 * Sends the sign-up request of the form through the one request hook of the account forms, which shows how it runs
 * and ends. The request carries the address without the blanks around it, the password as it was typed, the
 * acceptance, the two version names of the app's documents and the interface language.
 *
 * @returns `sendValues`, whether the request runs, the props of the form message, and `clear` for the message.
 */
const useSignUpRequest = () => {
  const { language } = useTranslation("account");
  const signUp = useSignUp();
  const { send, isSending, message, clear } = useFormRequest("signUp");

  const sendValues = async ({ email, password, acceptsDocuments }: SignUpValues): Promise<SentValues> => {
    const data = {
      email: email.trim(),
      password,
      acceptsDocuments,
      termsVersion: documentVersions.terms,
      privacyVersion: documentVersions.privacy,
      language,
    };
    const refused: FieldErrors[] = [];
    const outcome = await send(() =>
      signUp.mutateAsync({ data }).catch((error: unknown) => {
        refused.push(serverErrorsOf(error));
        throw error;
      }),
    );
    return {
      sentTo: outcome?.kind === "ok" ? data.email : undefined,
      fieldErrors: outcome?.kind === "fieldErrors" ? refused[0] : undefined,
    };
  };

  return { sendValues, isSending, message, clear };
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
 * The line under the form message, for a visitor who has an account: a sentence with a link to the sign-in page,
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

  /** The error lines to show. */
  readonly shown: ShownErrors;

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
const SignUpFields = ({ values, shown, emailRef, passwordRef, consentRef, onChange }: SignUpFieldsProps) => {
  const { t } = useTranslation("account");

  const lineOf = (field: SignUpField) => {
    const error = shown.errors[field];
    if (error === undefined) {
      return {};
    }
    const { key, values: textValues } = fieldErrorText(field, error);
    return { error: t(key, textValues), errorAlertKey: shown.alertField === field ? shown.count : undefined };
  };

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
          error={lineOf("acceptsDocuments").error}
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
 * The form of the sign-up page: the e-mail address, the password, the consent box, the submit button, the form
 * message, and the line with the link to the sign-in page.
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
 * @param props - The address and the consent the form holds at first, and the callback of a request that went well.
 * @returns The form.
 */
export const SignUpForm = ({ initialAddress, initialConsent, onSent }: SignUpFormProps) => {
  const { t } = useTranslation("account");
  const { sendValues, isSending, message, clear } = useSignUpRequest();
  const [values, setValues] = useState<SignUpValues>({
    email: initialAddress,
    password: "",
    acceptsDocuments: initialConsent,
  });
  const { shown, show, hide, inputRefs } = useShownErrors();

  const sendForm = async (): Promise<void> => {
    const { sentTo, fieldErrors } = await sendValues(values);
    if (sentTo !== undefined) {
      onSent(sentTo);
    }
    if (fieldErrors !== undefined) {
      show(fieldErrors);
    }
  };

  const submit = (): void => {
    if (isSending) {
      return;
    }
    const errors = checkValues(values);
    show(errors);
    if (hasError(errors)) {
      clear();
      return;
    }
    void sendForm();
  };

  const change: SignUpFieldsProps["onChange"] = (field, value) => {
    setValues((last) => ({ ...last, [field]: value }));
    hide(field);
  };

  return (
    <form
      className={styles["form"]}
      noValidate
      aria-busy={isSending}
      onSubmit={(event) => {
        event.preventDefault();
        submit();
      }}
    >
      <SignUpFields values={values} shown={shown} {...inputRefs} onChange={change} />
      <PrimaryButton type="submit" className={styles["submit"]} aria-disabled={isSending}>
        {t("signUp.submit")}
      </PrimaryButton>
      <FormMessage {...message} />
      <SignInLine />
    </form>
  );
};
