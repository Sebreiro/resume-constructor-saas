import type { ReactNode } from "react";
import { Button } from "@/shared/ui";
import styles from "./choice-row.module.css";

/**
 * The ways a choice or a section can move: none at all when it is not shown or the only shown one of its list, else
 * both, or the one that is left at an end of the list.
 */
export type ChoiceMoves = "none" | "up" | "down" | "both";

/**
 * The direction of a move.
 */
export type MoveDirection = "up" | "down";

/**
 * The words of the place for actions, which are the same for every choice.
 */
export interface ActionWords {
  readonly moveUp: string;
  readonly moveDown: string;
  readonly leaveOut: string;

  /** The mark of a new item. */
  readonly mark: string;
}

/**
 * What the place says about a choice. Its element describes the checkbox, so it has an id.
 */
export type ChoiceHint =
  | { readonly kind: "new"; readonly id: string }
  | { readonly kind: "notShown"; readonly id: string; readonly sentence: string };

/**
 * The props of {@link ChoiceActions}.
 */
export interface ChoiceActionsProps {
  /** The short name of the item or the heading of the section, which stands in the name of each button. */
  readonly name: string;

  /** What is said about the choice; undefined when nothing is. A choice with a hint has no moves. */
  readonly hint: ChoiceHint | undefined;

  /** The ways it can move. */
  readonly moves: ChoiceMoves;

  /** The words. */
  readonly words: ActionWords;

  /** Moves it. */
  readonly onMove: (direction: MoveDirection) => void;

  /** Leaves a new item out; left out for a section that is no item and so is never new. */
  readonly onLeaveOut?: () => void;
}

interface ActionButtonProps {
  readonly text: string;
  readonly name: string;
  readonly isAvailable: boolean;
  readonly onPress: () => void;
}

/**
 * A button of the place. It is named by its text and then by the item. An unavailable one stays on the page and keeps
 * focus, and a press on it does nothing. A key that is held down presses it once: the browser would press it again and
 * again, and a held Enter would send an item to the end of its list.
 */
const ActionButton = ({ text, name, isAvailable, onPress }: ActionButtonProps) => (
  <Button
    variant="outlined"
    size="compact"
    aria-label={`${text} ${name}`}
    aria-disabled={!isAvailable}
    onKeyDown={(event) => {
      if (event.key === "Enter" && event.repeat) {
        event.preventDefault();
      }
    }}
    onClick={() => {
      if (isAvailable) {
        onPress();
      }
    }}
  >
    {text}
  </Button>
);

const contentOf = ({ name, hint, moves, words, onMove, onLeaveOut }: ChoiceActionsProps): ReactNode => {
  if (hint?.kind === "notShown") {
    return (
      <p id={hint.id} className={styles["sentence"]}>
        {hint.sentence}
      </p>
    );
  }
  if (hint?.kind === "new") {
    return (
      <>
        <span id={hint.id} className={styles["mark"]}>
          {words.mark}
        </span>
        <ActionButton text={words.leaveOut} name={name} isAvailable onPress={() => onLeaveOut?.()} />
      </>
    );
  }
  return moves === "none" ? null : (
    <>
      <ActionButton
        text={words.moveUp}
        name={name}
        isAvailable={moves !== "down"}
        onPress={() => {
          onMove("up");
        }}
      />
      <ActionButton
        text={words.moveDown}
        name={name}
        isAvailable={moves !== "up"}
        onPress={() => {
          onMove("down");
        }}
      />
    </>
  );
};

/**
 * The one place of a choice or of a section for what belongs to it: the mark "New" with "Leave out", the sentence that
 * says why a ticked item is not shown, the two move buttons, or nothing. It keeps its room when it is empty, so a tick
 * moves no other row. The sentence is no error.
 *
 * @param props - The name, the hint, the moves, the words and the functions of the buttons.
 * @returns The place.
 */
export const ChoiceActions = (props: ChoiceActionsProps) => <div className={styles["actions"]}>{contentOf(props)}</div>;
