import { Link } from "@tanstack/react-router";
import { useRef, useState } from "react";
import type { ChangeEvent, RefObject, SubmitEventHandler } from "react";
import { toRequestDisplayState, useSignIn } from "@/api";
import type { SignInRequestDto } from "@/api";
import { RichText, useTranslation } from "@/shared/i18n";
import { FormMessage, PageTitle, PasswordField, PrimaryButton, textLinkClassName } from "@/shared/ui";
import styles from "./account-pages.module.css";
import { EmailField } from "./email-field";
import { checkEmail, checkSignInPassword } from "./field-checks";
import type { FieldError } from "./field-checks";
import { fieldErrorText, fieldErrorsOfPage } from "./form-texts";
import { SignInResend } from "./sign-in-resend";
import { useFormRequest } from "./use-form-request";
import type { FormRequest } from "./use-form-request";

/**
 * A field of the sign-in form, by the name of its member in the request body.
 */
type SignInField = "email" | "password";

/**
 * The error of each field of the form, as codes; `undefined` for a field that shows no error line.
 */
type SignInErrors = Readonly<Record<SignInField, FieldError | undefined>>;

/**
 * The inputs of the two fields, which take focus after a failed submit.
 */
type SignInInputs = Readonly<Record<SignInField, RefObject<HTMLInputElement | null>>>;

/**
 * The error lines the form shows under its fields.
 */
interface FieldLines {
  /** The error of each field. */
  readonly errors: SignInErrors;

  /** How many times error lines were set: the alert key of a line that is an alert. */
  readonly count: number;

  /** The field whose line is an alert, which it is when focus was already in the first field with an error. */
  readonly alertField: SignInField | undefined;
}

/**
 * The fields in the order of the form: focus goes to the first of them that has an error.
 */
const signInFields = ["email", "password"] as const;

const noErrors: SignInErrors = { email: undefined, password: undefined };

const noLines: FieldLines = { errors: noErrors, count: 0, alertField: undefined };

const noValues: Readonly<Record<SignInField, string>> = { email: "", password: "" };

/**
 * Reads the field errors of a refused request for the two fields of the form.
 *
 * @param refusal - What the call rejected with, or `undefined` for a call that did not reject.
 * @returns The server's error of each field; none for a rejection that names no field of the form.
 */
const refusedErrors = (refusal: unknown): SignInErrors => {
  const { errors } = fieldErrorsOfPage(toRequestDisplayState(refusal), "signIn");
  return { email: errors.email, password: errors.password };
};

/**
 * Runs a call through the `send` of the form request and keeps what the call rejected with. The outcome of `send`
 * says that the server refused a field and not which one; the rejection does.
 *
 * @param send - The `send` of the form request.
 * @param run - Starts the call.
 * @param successText - The text of a call that went well, when the caller has one.
 * @returns The outcome of `send`, and the rejection of the call or `undefined`.
 */
const sendKeepingRefusal = async <Data,>(
  send: FormRequest["send"],
  run: () => Promise<Data>,
  successText: string | undefined,
) => {
  const kept: { refusal?: unknown } = {};
  const outcome = await send(() => {
    const call = run();
    void call.catch((error: unknown) => {
      kept.refusal = error;
    });
    return call;
  }, successText);
  return { outcome, refusal: kept.refusal };
};

/**
 * Keeps the error lines of the two fields. Setting lines moves focus to the first field with an error, so a screen
 * reader reads its line as the field's description. When focus is already in that field no focus move would read
 * the line, so that line is then an alert that is a new element each time.
 *
 * @param inputs - The inputs of the two fields.
 * @returns The lines, `show`, which sets every line anew and tells whether a field has an error, and `hide` for the
 * line of one field.
 */
const useFieldLines = (inputs: SignInInputs) => {
  const [lines, setLines] = useState(noLines);

  const show = (errors: SignInErrors): boolean => {
    const first = signInFields.find((field) => errors[field] !== undefined);
    const input = first === undefined ? null : inputs[first].current;
    const alertField = input !== null && document.activeElement === input ? first : undefined;
    setLines(({ count }) => ({ errors, count: count + 1, alertField }));
    input?.focus();
    return first !== undefined;
  };

  const hide = (field: SignInField): void => {
    setLines((shown) => ({ ...shown, errors: { ...shown.errors, [field]: undefined } }));
  };

  return { lines, show, hide };
};

/**
 * The state and the actions of the sign-in form: what the two fields hold, their error lines, the request, and the
 * address the server answered "address not verified" for.
 *
 * A submit checks both fields in the browser: the address by the server's rule, the password only for being there.
 * A failed check sends nothing, removes the old message and sets the error lines. A passed check sends the address
 * without the blanks around it and the password as typed. A field error of the server is shown on its field, as a
 * failed check is. After the answer "address not verified" the hook remembers the address it sent, until the next
 * submit or a change of the e-mail field. A submit while a request runs does nothing. The hook never navigates:
 * the sign-in call ends after the session was asked again, and the guards follow the session.
 *
 * @param inputs - The inputs of the two fields.
 * @returns The values, the lines, the remembered address, the request's state and message, `send` for another call
 * of the page, and the handlers of the form.
 */
const useSignInForm = (inputs: SignInInputs) => {
  const request = useFormRequest("signIn");
  const signIn = useSignIn();
  const { lines, show, hide } = useFieldLines(inputs);
  const [values, setValues] = useState(noValues);
  const [unverified, setUnverified] = useState<string>();

  const send: FormRequest["send"] = async (run, successText) => {
    const { outcome, refusal } = await sendKeepingRefusal(request.send, run, successText);
    if (outcome?.kind === "fieldErrors") {
      show(refusedErrors(refusal));
    }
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
    if (request.isSending) {
      return;
    }
    setUnverified(undefined);
    if (show({ email: checkEmail(values.email), password: checkSignInPassword(values.password) })) {
      request.clear();
      return;
    }
    void signInWith({ email: values.email.trim(), password: values.password });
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

  return { values, lines, unverified, isSending: request.isSending, message: request.message, send, submit, change };
};

/**
 * Gives the error line of a field as the props of a shared field: the text in the active language, and the alert
 * key when the line is an alert.
 *
 * @param lines - The error lines of the form.
 * @returns A function from a field to the two props; no prop for a field with no error.
 */
const useLineProps = (lines: FieldLines) => {
  const { t } = useTranslation("account");

  return (field: SignInField): { readonly error?: string; readonly errorAlertKey?: number | undefined } => {
    const error = lines.errors[field];
    if (error === undefined) {
      return {};
    }
    const { key, values } = fieldErrorText(field, error);
    return { error: t(key, values), errorAlertKey: lines.alertField === field ? lines.count : undefined };
  };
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
  const lineProps = useLineProps(form.lines);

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
            {...lineProps("email")}
          />
          <PasswordField
            ref={passwordRef}
            label={t("field.password")}
            showLabel={t("field.showPassword")}
            autoComplete="current-password"
            required
            value={form.values.password}
            onChange={form.change("password")}
            {...lineProps("password")}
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
