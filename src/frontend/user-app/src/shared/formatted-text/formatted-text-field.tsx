import { lazy, Suspense, useId, useState } from "react";
import type { ReactElement } from "react";
import { useTranslation } from "@/shared/i18n";
import { FieldErrorLine } from "@/shared/ui";
import type { FormattedTextEditing, FormattedTextEditorProps } from "./formatted-text-editor";
import styles from "./formatted-text-field.module.css";

/**
 * The props of {@link FormattedTextField}.
 */
export interface FormattedTextFieldProps extends FormattedTextEditing {
  /** The text of the label above the field. */
  readonly label: string;

  /** The greatest length of the text, which the hint line names. The field takes a longer text and cuts nothing. */
  readonly maxLength: number;

  /** The text of the error line; the field has no error when absent. */
  readonly error?: string | undefined;

  /**
   * A number the form raises on each failed submit. When set, the error line is an `alert` that is a new element for
   * each number, so it is announced every time; when absent, the error line is no live region.
   */
  readonly errorAlertKey?: number | undefined;
}

/**
 * Shows the editor once its file is loaded. A field that is put on the page after that shows it in the same step, which
 * a lazy component does not do at its first render.
 */
let showLoadedEditor: ((props: FormattedTextEditorProps) => ReactElement) | undefined;

const importEditor = async () => {
  const { FormattedTextEditor } = await import("./formatted-text-editor");
  showLoadedEditor = (props) => <FormattedTextEditor {...props} />;
  return { default: FormattedTextEditor };
};

const LazyEditor = lazy(importEditor);

/**
 * Loads the code of the editor, which is a file of its own. A page calls it before it shows a part that can open a
 * {@link FormattedTextField}, so that the field is there at once. Without that call the field loads the code itself
 * and keeps the place of the editor empty until it is there.
 *
 * @returns A promise that ends when the code is there, and fails when it cannot be loaded.
 */
export const loadFormattedTextEditor = async (): Promise<void> => {
  await importEditor();
};

/**
 * The field in which a formatted text is written: the label, the buttons "Bold" and "Link", the area, the link part
 * while it is open, the error line and the hint line. The user sees bold words bold and links as links, and no sign
 * of markup. The area grows with its text. It is required, and a press on the label puts the cursor into it, as in
 * every other field: the area is no form control, so the browser does neither by itself.
 *
 * @param props - The texts of the field and what the form gives the editor.
 * @returns The field.
 */
export const FormattedTextField = ({ label, maxLength, error, errorAlertKey, ...editing }: FormattedTextFieldProps) => {
  const { t, language } = useTranslation("library");
  const [showEditor] = useState(() => showLoadedEditor);
  const id = useId();
  const [labelId, errorId, hintId] = [`${id}-label`, `${id}-error`, `${id}-hint`];
  const editor: FormattedTextEditorProps = {
    ...editing,
    labelId,
    hintId,
    lineIds: error === undefined ? hintId : `${errorId} ${hintId}`,
    isInvalid: error !== undefined,
  };

  return (
    <div className={styles["field"]}>
      <p id={labelId} className={styles["label"]} onClick={() => editing.areaRef.current?.focus()}>
        {label}
      </p>
      {showEditor === undefined ? (
        <Suspense fallback={<div className={styles["waiting"]} />}>
          <LazyEditor {...editor} />
        </Suspense>
      ) : (
        showEditor(editor)
      )}
      <FieldErrorLine id={errorId} text={error} alertKey={errorAlertKey} />
      <p id={hintId} className={styles["hint"]}>
        {t("format.hint", { max: new Intl.NumberFormat(language).format(maxLength) })}
      </p>
    </div>
  );
};
