import { useState } from "react";
import type { ChangeEvent } from "react";
import { CheckboxField } from "./checkbox-field";
import styles from "./password-field.module.css";
import { TextField } from "./text-field";
import type { TextFieldProps } from "./text-field";

/**
 * The props of {@link PasswordField}: those of the text field without `type`, which the variant sets, plus the text
 * of its "Show password" checkbox.
 */
export type PasswordFieldProps = Omit<TextFieldProps, "type"> & {
  /** The text of the label of the checkbox that makes the password readable. */
  readonly showLabel: string;
};

/**
 * What the input carries while the password is shown as text. A text input is open to the keyboard of a phone, which
 * would capitalize the first letter, correct a word it thinks misspelled and remember what was typed; an input of
 * type `password` is not, so a hidden password carries none of the three.
 */
const shownGuards = { autoCapitalize: "none", autoCorrect: "off", spellCheck: false } as const;

/**
 * The shared password field: a variant of {@link TextField} with a checkbox under the field's last line. The
 * password is hidden at first; while the box is ticked the input is of type `text` and the password is readable.
 * A shown password has auto-capitalization, auto-correction and the spelling check switched off, whatever the
 * screen passed for them, so the keyboard neither changes nor learns it. Every other prop, the `ref` included, goes
 * to the text field unchanged. The part sets no `maxLength` and does not block paste, so a pasted password is never
 * cut.
 *
 * @param props - The props of the text field and the label of the checkbox.
 * @returns The text field and the checkbox under it.
 */
export const PasswordField = ({ showLabel, ...field }: PasswordFieldProps) => {
  const [isShown, setIsShown] = useState(false);

  const switchShown = (event: ChangeEvent<HTMLInputElement>) => {
    setIsShown(event.target.checked);
  };

  return (
    <div className={styles["field"]}>
      <TextField {...field} type={isShown ? "text" : "password"} {...(isShown ? shownGuards : undefined)} />
      <CheckboxField checked={isShown} onChange={switchShown}>
        {showLabel}
      </CheckboxField>
    </div>
  );
};
