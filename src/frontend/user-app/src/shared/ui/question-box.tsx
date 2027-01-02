import { useId } from "react";
import type { Ref } from "react";
import { Button } from "./button";
import { FormMessage } from "./form-message";
import type { FormMessageProps } from "./form-message";
import styles from "./question-box.module.css";

/**
 * The props of {@link QuestionBox}. Every text is finished and in the active language.
 */
export interface QuestionBoxProps {
  /** The question, with everything the press does. It names the group, so it is read when focus comes to it. */
  readonly question: string;

  /** The text of the red button. */
  readonly confirm: string;

  /** The text of the button that leaves everything as it is. */
  readonly keep: string;

  /** Answers the red button. It is not called while the box waits or is blocked. */
  readonly onConfirm: () => void;

  /** Answers the button that leaves everything as it is. It is not called while the box waits. */
  readonly onKeep: () => void;

  /** What the request of the red button is doing, and how it ended. */
  readonly message: FormMessageProps;

  /** Takes the element around the message, so the page can bring an answer into the window. */
  readonly messageRef: Ref<HTMLDivElement>;

  /** Whether the request runs: both buttons are unavailable and keep keyboard focus. */
  readonly isWaiting: boolean;

  /** Whether the message says why the answer cannot be yes: the red button is unavailable then. */
  readonly isBlocked?: boolean;

  /** The id of the group, for a page that moves focus to it. */
  readonly id?: string;

  /** Takes the element of the group. */
  readonly ref?: Ref<HTMLDivElement>;
}

/**
 * The question before something that cannot be undone: its text, the red button, the button that leaves everything as
 * it is, and under them the message of the request. It is at most 560 pixels wide and stands 16 pixels under what is
 * above it.
 *
 * It knows no request and no page. Who shows it gives it focus, so the question is read and a second Enter does
 * nothing; Tab then reaches the red button first.
 *
 * @param props - The texts, the two answers, and what the request is doing.
 * @returns The question, a group named by its text.
 */
export const QuestionBox = ({
  question,
  confirm,
  keep,
  onConfirm,
  onKeep,
  message,
  messageRef,
  isWaiting,
  isBlocked = false,
  id,
  ref,
}: QuestionBoxProps) => {
  const ownId = useId();
  const [textId, messageId] = [`${ownId}-text`, `${ownId}-message`];
  const isUnavailable = isWaiting || isBlocked;

  return (
    <div
      ref={ref}
      id={id}
      className={styles["question"]}
      role="group"
      aria-labelledby={textId}
      aria-busy={isWaiting}
      tabIndex={-1}
    >
      <p id={textId} className={styles["text"]}>
        {question}
      </p>
      <div className={styles["buttons"]}>
        <Button
          variant="danger"
          aria-disabled={isUnavailable}
          aria-describedby={isBlocked ? messageId : undefined}
          onClick={isUnavailable ? undefined : onConfirm}
        >
          {confirm}
        </Button>
        <Button variant="tonal" aria-disabled={isWaiting} onClick={isWaiting ? undefined : onKeep}>
          {keep}
        </Button>
      </div>
      <div ref={messageRef} id={messageId}>
        <FormMessage {...message} />
      </div>
    </div>
  );
};
