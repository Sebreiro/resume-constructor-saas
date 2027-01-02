import { memo } from "react";
import type { ResumePress } from "@/shared/resume";
import { CheckboxField } from "@/shared/ui";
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

const DrawnRow = ({ itemId, look, above, name, details, beginning, isTicked, onPress }: ChoiceRowProps) => (
  <div className={styles["row"]}>
    <CheckboxField
      id={boxIdOf(itemId)}
      checked={isTicked}
      onChange={({ currentTarget }) => {
        onPress({ kind: "tick", itemId, isShown: currentTarget.checked });
      }}
    >
      <SmallLine text={above} />
      <ChoiceName name={name} look={look} />
      <SmallLine text={details} />
      <SmallLine text={beginning} />
    </CheckboxField>
  </div>
);

/**
 * One choice: its checkbox, whose label is everything the item shows here. The whole label ticks the box. No text is
 * cut, and no part of a text is a link, so nothing in the label is a second control.
 *
 * A resume is put together from up to 2,000 of them. So the row is drawn again only when one of its values is another
 * one, and it asks for no translation by itself.
 *
 * @param props - The texts, the state and the function that takes a press.
 * @returns The row.
 */
export const ChoiceRow = memo(DrawnRow);
