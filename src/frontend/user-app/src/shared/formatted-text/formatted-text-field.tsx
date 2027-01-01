import { useId } from "react";
import type { Ref, RefObject } from "react";
import type { FormattedTextHandle } from "./formatted-text-editor";
import type { TextRun } from "./text-run";

/**
 * The props of {@link FormattedTextField}.
 */
export interface FormattedTextFieldProps {
  readonly label: string;
  readonly initialRuns: readonly TextRun[];
  readonly maxLength: number;
  readonly onChange: (runs: TextRun[]) => void;
  readonly onEnter: () => void;
  readonly onLinkTyped: (isTyped: boolean) => void;
  readonly areaRef: RefObject<HTMLElement | null>;
  readonly ref: Ref<FormattedTextHandle>;
  readonly error?: string | undefined;
  readonly errorAlertKey?: number | undefined;
}

/**
 * Does nothing yet.
 */
export const loadFormattedTextEditor = (): Promise<void> => Promise.resolve();

/**
 * The field without any behaviour yet.
 *
 * @param props - The label and the start runs.
 * @returns Plain elements.
 */
export const FormattedTextField = ({ label, initialRuns }: FormattedTextFieldProps) => {
  const id = useId();
  return (
    <div>
      <span id={id}>{label}</span>
      <button type="button">Bold</button>
      <button type="button">Link</button>
      <div role="textbox" aria-labelledby={id} tabIndex={0} style={{ minHeight: 20 }}>
        {initialRuns.map(({ text }) => text).join("")}
      </div>
    </div>
  );
};
