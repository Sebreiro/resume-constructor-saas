import { useId } from "react";
import { useTranslation } from "@/shared/i18n";
import { AddItem } from "./add-item";
import { DeleteQuestion } from "./delete-question";
import { HeadedItem } from "./headed-item";
import cardStyles from "./item-card.module.css";
import type { StoredItem } from "./item-kind";
import styles from "./item-section.module.css";
import { ItemView } from "./item-view";
import type { PagePartProps } from "./library-page";
import type { ListKind } from "./list-kind";
import { useItemOrder } from "./use-item-order";
import type { ListedItemProps } from "./use-item-order";

/**
 * The props of {@link ItemSection}.
 *
 * @typeParam Item - A stored item.
 */
export interface ItemSectionProps<Item extends StoredItem> extends PagePartProps {
  /** What the list has of its own. */
  readonly kind: ListKind<Item>;

  /** The items in the stored order. */
  readonly items: readonly Item[];
}

/**
 * The props of {@link ItemQuestion}.
 */
interface ItemQuestionProps<Item extends StoredItem> extends PagePartProps {
  readonly kind: ListKind<Item>;
  readonly item: Item;
}

/**
 * The props of {@link ListedItem}.
 */
interface ListedItemOptions<Item extends StoredItem> extends ItemQuestionProps<Item>, ListedItemProps {
  /** The name of the item. */
  readonly name: string;
}

/**
 * The question before the delete of an item, in the words of its kind. Only an open question is drawn, so a long list
 * does not ask for what one needs.
 */
const ItemQuestion = <Item extends StoredItem>({
  page,
  kind: { kind, useTexts, useListCalls },
  item,
}: ItemQuestionProps<Item>) => {
  const { id, version } = item;
  const { questionOf, confirmText } = useTexts();
  const { remove } = useListCalls();

  return (
    <DeleteQuestion
      page={page}
      part={{ spot: "delete", kind, id }}
      version={version}
      question={questionOf(item)}
      confirm={confirmText}
      remove={(shownVersion) => remove(id, shownVersion)}
    />
  );
};

/**
 * One item of the list: its text with its actions, or its form in their place.
 */
const ListedItem = <Item extends StoredItem>({ page, kind, item, name, moves }: ListedItemOptions<Item>) => {
  const nameId = useId();
  const { look, textOf } = kind;
  const view = {
    page,
    item: { kind: kind.kind, id: item.id },
    moves,
    canDelete: true,
    question: <ItemQuestion page={page} kind={kind} item={item} />,
  } as const;
  const isPlain = look === "plain";

  return (
    <li className={cardStyles["item"]}>
      {look === "headed" ? (
        <HeadedItem {...view} level={3} name={name} details={textOf(item)} />
      ) : (
        <ItemView
          {...view}
          nameId={nameId}
          text={
            <div id={isPlain ? nameId : undefined} className={styles["text"]}>
              {textOf(item)}
              {isPlain ? null : (
                <span id={nameId} hidden>
                  {name}
                </span>
              )}
            </div>
          }
        />
      )}
    </li>
  );
};

/**
 * The list of a kind of item, the same one for every kind: one card with the items in the order of the user, and after
 * it the add button, where the new item will be, or the form of that one in a card of its own. An empty list is the
 * button alone, because the part of the page around it says that there is nothing yet.
 *
 * What differs comes from `kind`, and the list never asks which kind it is.
 *
 * @param props - The page, what the list has of its own, and its items.
 * @returns The list, and the button or the form.
 */
export const ItemSection = <Item extends StoredItem>({ page, kind, items: stored }: ItemSectionProps<Item>) => {
  const { t } = useTranslation("library");
  const { addText, nameOf, movedText } = kind.useTexts();
  const { order } = kind.useListCalls();
  const add = { spot: "add", kind: kind.kind } as const;
  const { items, movesOf } = useItemOrder({
    page,
    list: add,
    items: stored,
    send: order,
    announcementOf: (item, position, total) =>
      movedText?.(item, position, total) ?? t("announce.moved", { name: nameOf(item, position), position, total }),
  });

  return (
    <>
      {items.length === 0 ? null : (
        <ul className={cardStyles["card"]} role="list">
          {items.map((item, index) => (
            <ListedItem
              key={item.id}
              page={page}
              kind={kind}
              item={item}
              name={nameOf(item, index + 1)}
              moves={movesOf(item)}
            />
          ))}
        </ul>
      )}
      <AddItem page={page} part={add} text={addText} />
    </>
  );
};
