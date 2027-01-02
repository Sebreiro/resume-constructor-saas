import { memo, useRef } from "react";
import type { ResumePress } from "@/shared/resume";
import { CheckboxField } from "@/shared/ui";
import { ChoiceActions } from "./choice-actions";
import type { ActionWords, ChoiceHint, ChoiceMoves, MoveDirection } from "./choice-actions";
import styles from "./choice-row.module.css";
import { boxIdOf } from "./choice-texts";
import type { ChoiceLines } from "./choice-texts";

/**
 * How the name of a choice looks: as a text, in bold for an item that stands over others, or as the heading of an own
 * section.
 */
export type ChoiceLook = "plain" | "bold" | "heading";

/**
 * The props of {@link ChoiceRow}: finished texts, values that are compared as they are, and functions that stay the
 * same. So the row can tell that nothing in it has changed.
 */
export interface ChoiceRowProps extends ChoiceLines {
  /** The id of the item in the library. */
  readonly itemId: string;

  /** How its name looks. */
  readonly look: ChoiceLook;

  /** Whether its box is ticked. */
  readonly isTicked: boolean;

  /** Whether it has the mark "New". */
  readonly isNew: boolean;

  /** The sentence that says why the ticked item is not shown; undefined for every other item. */
  readonly notShown: string | undefined;

  /** The ways it can move; those of its section for the heading of an own section. */
  readonly moves: ChoiceMoves;

  /** The words of its buttons and its mark. It is the same object at each drawing. */
  readonly words: ActionWords;

  /** Takes a press. It is the same function at each drawing. */
  readonly onPress: (press: ResumePress) => void;
}

const ChoiceName = ({ name, look }: Pick<ChoiceRowProps, "name" | "look">) =>
  look === "heading" ? (
    <h3 className={styles["bold"]} dir="auto">
      {name}
    </h3>
  ) : (
    <span className={styles[look]} dir="auto">
      {name}
    </span>
  );

const SmallLine = ({ text }: { readonly text: string | undefined }) =>
  text === undefined ? null : (
    <>
      {" "}
      <span className={styles["small"]} dir="auto">
        {text}
      </span>{" "}
    </>
  );

const moveOf = (look: ChoiceLook, itemId: string, direction: MoveDirection): ResumePress =>
  look === "heading" ? { kind: "moveSection", section: { itemId }, direction } : { kind: "move", itemId, direction };

const DrawnRow = ({ itemId, look, isTicked, isNew, notShown, moves, words, onPress, ...lines }: ChoiceRowProps) => {
  const boxRef = useRef<HTMLInputElement>(null);
  const hintId = `${boxIdOf(itemId)}-hint`;
  const tick = (isShown: boolean): void => {
    onPress({ kind: "tick", itemId, isShown });
  };
  const sentence: ChoiceHint | undefined =
    notShown === undefined ? undefined : { kind: "notShown", id: hintId, sentence: notShown };
  const hint: ChoiceHint | undefined = isNew ? { kind: "new", id: hintId } : sentence;

  return (
    <div className={[styles["row"], styles["boxed"]].join(" ")}>
      <CheckboxField
        ref={boxRef}
        id={boxIdOf(itemId)}
        checked={isTicked}
        aria-describedby={hint?.id}
        onChange={({ currentTarget }) => {
          tick(currentTarget.checked);
        }}
      >
        <SmallLine text={lines.above} />
        <ChoiceName name={lines.name} look={look} />
        <SmallLine text={lines.details} />
        <SmallLine text={lines.beginning} />
      </CheckboxField>
      <ChoiceActions
        name={lines.shortName}
        hint={hint}
        moves={moves}
        words={words}
        onMove={(direction) => {
          onPress(moveOf(look, itemId, direction));
        }}
        onLeaveOut={() => {
          boxRef.current?.focus();
          tick(false);
        }}
      />
    </div>
  );
};

/**
 * One choice: its checkbox, whose label is everything the item shows here. The whole label ticks the box. No text is
 * cut, and no part of a text is a link, so nothing in the label is a second control. Beside it, or under it in a narrow
 * window, stands its place for actions. What is said there about the item describes the box, so a screen reader reads
 * the item, its state and the hint as one thing. "Leave out" puts focus on the box before the button leaves.
 *
 * A resume is put together from up to 2,000 of them. So the row is drawn again only when one of its values is another
 * one, and it asks for no translation by itself.
 *
 * @param props - The texts, the state and the function that takes a press.
 * @returns The row.
 */
export const ChoiceRow = memo(DrawnRow);
