import { useId, useRef, useState } from "react";
import type { ChangeEvent, ReactNode } from "react";
import type { SignInMethodsResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { Button, FormMessage, PasswordField, PrimaryButton } from "@/shared/ui";
import { checkNewPassword, passwordMinLength } from "./field-checks";
import { useErrorLines } from "./use-error-lines";
import type { PasswordWayIn } from "./use-ways-in";
import styles from "./ways-in-section.module.css";

/**
 * The props of {@link WayInRow}.
 */
export interface WayInRowProps {
  /** The name of the row, which names its group. */
  readonly name: string;

  /** The state value of the row: whether the account has the way in. */
  readonly state: string;

  /** The control of the row and its message, under the state value. */
  readonly children?: ReactNode;
}

/**
 * The props of {@link PasswordRow}.
 */
export interface PasswordRowProps {
  /** The ways in the account has. */
  readonly ways: SignInMethodsResponseDto;

  /** The e-mail address of the account, for the password manager of the browser. */
  readonly email: string;

  /** Whether a request of the section runs, so no button of the row starts another. */
  readonly isBusy: boolean;

  /** The message of the row and its two changes. */
  readonly row: PasswordWayIn;
}

/**
 * The props of {@link WayInButton}.
 */
export interface WayInButtonProps {
  /** The label of the button. */
  readonly label: string;

  /**
   * The sentence that says why the way in cannot be removed and what to do first, when the way in is the only one
   * of the account; nothing for a button that is available.
   */
  readonly onlyWayInReason?: string | undefined;

  /** Whether a request of the section runs. */
  readonly isBusy: boolean;

  /** Runs the action of the button. */
  readonly onPress: () => void;
}

/**
 * The props of {@link AddPasswordForm}: those of the row without the ways in.
 */
type AddPasswordFormProps = Omit<PasswordRowProps, "ways">;

/**
 * The one field of the add-password form, by the name of its member in the request body.
 */
const formFields = ["newPassword"] as const;

/**
 * One row of the section "Ways to sign in": a group named by the name of the row, with the name in the label
 * style, the state value 4 px under it, and then what the row passes: its control and its message. Every part
 * starts at the left edge and keeps its own width, so a button is on a line of its own.
 *
 * @param props - The name, the state value, and the control and the message.
 * @returns The group.
 */
export const WayInRow = ({ name, state, children }: WayInRowProps) => {
  const nameId = useId();

  return (
    <div role="group" aria-labelledby={nameId} className={styles["row"]}>
      <p id={nameId} className={styles["name"]}>
        {name}
      </p>
      <p className={styles["state"]}>{state}</p>
      {children}
    </div>
  );
};

/**
 * The one button of a row of the section "Ways to sign in": a tonal button 8 px under the state value, as "Remove
 * password" of the Password row and "Connect Google" and "Disconnect Google" of the Google row are. One press runs
 * the action; there is no confirmation.
 *
 * A way in that is the only one of the account cannot be removed. The button then has the unavailable look through
 * `aria-disabled`, and 8 px under it one sentence says why and what to do first; the button is described by that
 * sentence. It is never disabled, so it stays a tab stop and the sentence is read when focus reaches it. A press
 * on an unavailable button, and a press while a request of the section runs, does nothing.
 *
 * @param props - The label, the sentence of the only way in, whether the section is busy, and the action.
 * @returns The button and, for the only way in, the sentence.
 */
export const WayInButton = ({ label, onlyWayInReason, isBusy, onPress }: WayInButtonProps) => {
  const reasonId = useId();
  const isOnlyWayIn = onlyWayInReason !== undefined;
  const isUnavailable = isOnlyWayIn || isBusy;

  const press = (): void => {
    if (!isUnavailable) {
      onPress();
    }
  };

  return (
    <>
      <Button
        variant="tonal"
        className={styles["remove"]}
        aria-disabled={isUnavailable}
        aria-describedby={isOnlyWayIn ? reasonId : undefined}
        onClick={press}
      >
        {label}
      </Button>
      {isOnlyWayIn ? (
        <p id={reasonId} className={styles["reason"]}>
          {onlyWayInReason}
        </p>
      ) : null}
    </>
  );
};

/**
 * The control of a Password row whose account has no password: the add-password form, 16 px under the state value
 * and at most 400 px wide. It holds one password field with its hint and "Show password", and the primary button
 * "Add a password" 24 px under the field's last line. Enter in the field and a press on the button both submit.
 *
 * A submit checks the password in the browser: not empty, and inside the two lengths. A failed check sends
 * nothing, removes the row's message, shows the error line and puts focus in the field. A passed check gives the
 * password as typed to the section, and a field error of the server is then shown on the field the same way. A
 * submit while a request of the section runs does nothing, and the field stays editable. A change of the field
 * removes its error line.
 *
 * The form also names the account for a password manager, in a plain input with `autoComplete="username"` that
 * holds the address. Nobody sees or reaches that input: it is hidden by CSS and from assistive technology, it is
 * no tab stop, it cannot be changed, and the app never sends it.
 *
 * The password lives in the state of this form only, so it is gone when the form leaves the page.
 *
 * @param props - The address of the account, whether the section is busy, and the row's part of the section.
 * @returns The form.
 */
const AddPasswordForm = ({ email, isBusy, row }: AddPasswordFormProps) => {
  const { t } = useTranslation("account");
  const [password, setPassword] = useState("");
  const fieldRef = useRef<HTMLInputElement>(null);
  const { show, showRefused, hide, lineOf } = useErrorLines(formFields, { newPassword: fieldRef });

  const submit = (formEvent: { readonly preventDefault: () => void }): void => {
    formEvent.preventDefault();
    if (isBusy) {
      return;
    }
    if (show({ newPassword: checkNewPassword(password) })) {
      row.clearMessage();
      return;
    }
    void row.add(password).then(showRefused);
  };

  const type = (inputEvent: ChangeEvent<HTMLInputElement>): void => {
    hide("newPassword");
    setPassword(inputEvent.target.value);
  };

  return (
    <form className={styles["form"]} noValidate onSubmit={submit}>
      <input
        className={styles["account"]}
        type="text"
        name="username"
        autoComplete="username"
        value={email}
        readOnly
        tabIndex={-1}
        aria-hidden="true"
      />
      <PasswordField
        ref={fieldRef}
        autoComplete="new-password"
        required
        label={t("field.newPassword")}
        showLabel={t("field.showPassword")}
        hint={t("field.passwordHint", { min: passwordMinLength })}
        value={password}
        onChange={type}
        {...lineOf("newPassword")}
      />
      <PrimaryButton type="submit" className={styles["submit"]} aria-disabled={isBusy}>
        {t("waysIn.addPassword")}
      </PrimaryButton>
    </form>
  );
};

/**
 * The Password row of the section "Ways to sign in": the name of the row, "Set" or "Not set", the control, and the
 * row's message. With a password the control is "Remove password", which is unavailable with its sentence while the
 * password is the only way in; without one it is the add-password form.
 *
 * The message is a part of the row and not of the control: it stays on the page when the control changes, so the
 * result of a change is written into the status element that was there before. It sits 16 px under the control, or
 * under the sentence of an unavailable button.
 *
 * @param props - The ways in, the address, whether the section is busy, and the row's part of the section.
 * @returns The group of the row.
 */
export const PasswordRow = ({ ways, email, isBusy, row }: PasswordRowProps) => {
  const { t } = useTranslation("account");

  return (
    <WayInRow name={t("field.password")} state={t(ways.hasPassword ? "waysIn.passwordSet" : "waysIn.passwordNotSet")}>
      {ways.hasPassword ? (
        <WayInButton
          label={t("waysIn.removePassword")}
          onlyWayInReason={ways.hasGoogle ? undefined : t("waysIn.passwordOnly")}
          isBusy={isBusy}
          onPress={row.remove}
        />
      ) : (
        <AddPasswordForm email={email} isBusy={isBusy} row={row} />
      )}
      <FormMessage {...row.message} />
    </WayInRow>
  );
};
