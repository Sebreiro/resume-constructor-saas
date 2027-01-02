import { useId } from "react";
import type { ReactNode } from "react";
import { useTranslation } from "@/shared/i18n";
import { AddItem } from "./add-item";
import { DeleteQuestion } from "./delete-question";
import { HeadedItem } from "./headed-item";
import cardStyles from "./item-card.module.css";
import { ItemGroupCard } from "./item-group-card";
import type { StoredItem } from "./item-kind";
import styles from "./item-section.module.css";
import { ItemView } from "./item-view";
import type { PagePartProps } from "./library-page";
import type { ListKind } from "./list-kind";
import { useItemOrder } from "./use-item-order";
import type { ListedItemProps } from "./use-item-order";

/**
 * The stored item a list stands in.
 */
export interface ListOwner {
  /** Its id. */
  readonly id: string;

  /** Its stored name, which the name of the add button ends with. */
  readonly name: string;
}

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

  /** The item the list stands in; left out for a list of the page. */
  readonly owner?: ListOwner | undefined;
}

/**
 * The props of {@link ItemQuestion}.
 */
interface ItemQuestionProps<Item extends StoredItem> extends PagePartProps {
  readonly kind: ListKind<Item>;
  readonly item: Item;
  readonly canDelete: boolean;
}

/**
 * The props of {@link ListedItem}.
 */
interface ListedItemOptions<Item extends StoredItem> extends ItemQuestionProps<Item>, ListedItemProps {
  /** The name of the item. */
  readonly name: string;

  /** Whether the list stands in the card of another item. */
  readonly isInCard: boolean;
}

/**
 * The props of {@link ListFrame}.
 */
interface ListFrameProps {
  /** Whether the items are groups. */
  readonly isOfGroups: boolean;

  /** The text of an empty list; nothing when the list has items or none is said. */
  readonly emptyText: string | undefined;

  /** The items. */
  readonly list: ReactNode;

  /** The add button or the place of the form. */
  readonly add: ReactNode;
}

const cardRows = { list: cardStyles["card"], item: cardStyles["item"] };

/**
 * The question before the delete of an item, in the words of its kind. Only an open question is drawn, so a long list
 * does not ask for what one needs.
 */
const ItemQuestion = <Item extends StoredItem>({
  page,
  kind: { kind, useTexts, useListCalls },
  item,
  canDelete,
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
      isOnlyRole={!canDelete}
      remove={(shownVersion) => remove(id, { version: shownVersion })}
    />
  );
};

/**
 * One item of the list in the look of its kind: its text with its actions, or its form in their place.
 */
const ListedItem = <Item extends StoredItem>({ name, isInCard, moves, ...asked }: ListedItemOptions<Item>) => {
  const nameId = useId();
  const { page, kind, item, canDelete } = asked;
  const { look, textOf, listOf, listStyles = cardRows } = kind;
  const place = { kind: kind.kind, id: item.id };
  const view = { page, item: place, moves, canDelete, question: <ItemQuestion {...asked} /> };
  const headed = { ...view, name, details: textOf(item) };
  const isPlain = look === "plain";

  if (look === "group") {
    return (
      <ItemGroupCard {...headed} isInCard={isInCard}>
        {listOf?.(page, item)}
      </ItemGroupCard>
    );
  }
  return (
    <li className={listStyles.item}>
      {look === "headed" ? (
        <HeadedItem {...headed} level={isInCard ? 4 : 3} />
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
 * What a list in the card of an item stands in: its parts 16 px under each other, or for groups a line above each of
 * them and above the add button.
 */
const ListFrame = ({ isOfGroups, emptyText, list, add }: ListFrameProps) => {
  const empty = emptyText === undefined ? null : <p className={styles["empty"]}>{emptyText}</p>;

  return isOfGroups ? (
    <>
      {empty && <div className={styles["part"]}>{empty}</div>}
      {list}
      <div className={styles["section"]}>{add}</div>
    </>
  ) : (
    <div className={styles["part"]}>
      {empty}
      {list}
      {add}
    </div>
  );
};

/**
 * The list of a kind of item, the same one for every kind, with its items in the order of the user. After it stands the
 * add button, where the new item will be, or the form of that one.
 *
 * - A list of the page is one card with its items, or one card for each group. An empty one is the button alone,
 *   because the part of the page around it says that there is nothing yet.
 * - A list in the card of an item (`owner`) says by itself that it is empty. Its add button is compact and is also
 *   named by that item.
 *
 * What differs comes from `kind`, and the list never asks which kind it is.
 *
 * @param props - The page, what the list has of its own, its items, and the item it stands in.
 * @returns The list, and the button or the form.
 */
export const ItemSection = <Item extends StoredItem>({ page, kind, items: stored, owner }: ItemSectionProps<Item>) => {
  const { t } = useTranslation("library");
  const { addText, emptyText, nameOf, movedText } = kind.useTexts();
  const { order } = kind.useListCalls();
  const { look, listStyles = cardRows, canDelete = () => true } = kind;
  const place = { spot: "add", kind: kind.kind, id: owner?.id } as const;
  const { items, movesOf } = useItemOrder({
    page,
    list: place,
    items: stored,
    send: (ids) => order({ ids: [...ids] }, owner?.id ?? page.library.libraryId),
    announcementOf: (item, position, total) =>
      movedText?.(item, position, total) ?? t("announce.moved", { name: nameOf(item, position), position, total }),
  });
  const isOfGroups = look === "group";
  const isEmpty = items.length === 0;

  const rows = items.map((item, index) => (
    <ListedItem
      key={item.id}
      page={page}
      kind={kind}
      item={item}
      name={nameOf(item, index + 1)}
      moves={movesOf(item)}
      canDelete={canDelete(items.length)}
      isInCard={owner !== undefined}
    />
  ));
  const list =
    isOfGroups || isEmpty ? (
      rows
    ) : (
      <ul className={listStyles.list} role="list">
        {rows}
      </ul>
    );
  const add = <AddItem page={page} part={place} text={addText} {...(owner && { ownerName: owner.name })} />;

  return owner === undefined ? (
    <>
      {list}
      {add}
    </>
  ) : (
    <ListFrame isOfGroups={isOfGroups} emptyText={isEmpty ? emptyText : undefined} list={list} add={add} />
  );
};
