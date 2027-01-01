import type { ReactNode } from "react";
import { FormPlace } from "./form-place";
import { ItemActions } from "./item-actions";
import type { ItemActionsProps } from "./item-actions";
import styles from "./item-card.module.css";
import { MoveProblem } from "./move-problem";
import { isSamePlace } from "./use-library-focus";

/**
 * The props of {@link ItemView}: those of its action row, and the three things it shows.
 */
export interface ItemViewProps extends ItemActionsProps {
  /** The stored item as its normal text. One element in it has the id `nameId`. */
  readonly text: ReactNode;

  /** What stands under the form of the item while that is open; nothing stands there when absent. */
  readonly underForm?: ReactNode;

  /** The question before the delete of the item. */
  readonly question: ReactNode;
}

/**
 * One stored item, the same way for every kind: its text with its actions, and under them the question before its
 * delete while that is open, or its form in their place. The text of a move of the item stands last. What belongs to
 * the item, such as the roles of a job, stands after it and stays while the form is open.
 *
 * @param props - The page, the item, its actions, its text, its question and what stands under its form.
 * @returns The parts of the item.
 */
export const ItemView = ({ text, underForm, question, ...actions }: ItemViewProps) => {
  const { page, item } = actions;
  const { part } = page.openPart;
  const edit = { ...item, spot: "edit" } as const;

  return (
    <>
      {isSamePlace(page.formAt, edit) ? (
        <>
          <FormPlace page={page} />
          {underForm}
        </>
      ) : (
        <div className={styles["row"]}>
          {text}
          <ItemActions {...actions} />
        </div>
      )}
      {isSamePlace(part, { ...item, spot: "delete" }) ? question : null}
      <MoveProblem page={page} place={edit} />
    </>
  );
};
