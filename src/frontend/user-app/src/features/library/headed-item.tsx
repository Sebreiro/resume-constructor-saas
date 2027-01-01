import type { ReactNode } from "react";
import { ItemHeading } from "./item-heading";
import type { ItemHeadingProps } from "./item-heading";
import { ItemView } from "./item-view";
import type { ItemViewProps } from "./item-view";
import { MoveProblem } from "./move-problem";
import styles from "./work-part.module.css";

/**
 * The props of {@link HeadedItem}.
 */
export interface HeadedItemProps extends Omit<ItemViewProps, "text" | "nameId">, Pick<ItemHeadingProps, "level"> {
  /** The name of the item, which is its heading and names its buttons. */
  readonly name: string;

  /** What stands under the heading, or nothing. */
  readonly details: ReactNode;
}

/**
 * A stored item whose name is a heading, because a list of its own stands under it: a job with its roles, a role with
 * its bullets. While its form is open the name is no heading of the page, and the text of a move that belongs under the
 * heading stands under the form.
 *
 * @param props - The page, the item, its name, what stands under it, its actions, its form and its question.
 * @returns The parts of the item, without its list.
 */
export const HeadedItem = ({ level, name, details, form, ...view }: HeadedItemProps) => {
  const { page, item } = view;
  const heading = { ...item, spot: "heading" } as const;

  return (
    <ItemView
      {...view}
      nameId={page.focus.idOf(heading)}
      text={
        <div className={styles["text"]}>
          <ItemHeading page={page} level={level} item={item} text={name} />
          {details}
        </div>
      }
      form={
        <>
          {form}
          <MoveProblem page={page} place={heading} />
        </>
      }
    />
  );
};
