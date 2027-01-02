import type { LibraryResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { ItemForm } from "./item-form";
import type { ItemKind, StoredItem } from "./item-kind";
import type { OpenItemProps } from "./library-page";
import { useItemSave } from "./use-item-save";

/**
 * The props of {@link KindForm}.
 *
 * @typeParam Item - A stored item.
 * @typeParam Values - What the fields hold.
 * @typeParam Field - The fields.
 */
export interface KindFormProps<Item extends StoredItem, Values, Field extends string> extends OpenItemProps {
  /** What the kind has of its own. It is the same one as long as the form is open. */
  readonly kind: ItemKind<Item, Values, Field>;
}

/**
 * The form of {@link KindForm} with everything it needs.
 */
const OpenKindForm = <Item extends StoredItem, Values, Field extends string>({
  page,
  part,
  kind,
}: KindFormProps<Item, Values, Field>) => {
  const { place, newTitle, editTitle, isHeaded, isWide = false, useErrorText, useFields, useCalls, ...rules } = kind;
  const { t } = useTranslation("library");
  const errorText = useErrorText();
  const { draw, ...elements } = useFields();
  const { add, edit } = useCalls();
  const isNew = part.spot === "add";
  const itemsIn = (library: LibraryResponseDto): readonly Item[] =>
    place.listsOf(library).flatMap(({ items }) => items);
  const ownerId = part.id ?? page.library.libraryId;
  const { form, ...state } = useItemSave<Item, Values, Field>({
    page,
    part,
    ...rules,
    ...elements,
    find: (library) => (isNew ? undefined : itemsIn(library).find(({ id }) => id === part.id)),
    errorText,
    ...(add && { add: (typed: Values) => add(typed, ownerId) }),
    edit,
    savedPlace: ({ id }) => (isNew && isHeaded ? { spot: "heading", kind: part.kind, id } : part),
  });

  return (
    <ItemForm title={t(isNew ? newTitle : editTitle)} form={form} isWide={isWide}>
      {draw(state, form.onSubmit)}
    </ItemForm>
  );
};

/**
 * The form of an item of any kind, a new one or a stored one. What differs from kind to kind comes from `kind`, and the
 * form never asks which kind it is. Whether the item is new is read from the name of the form at each drawing, because
 * the form of a new item becomes the one of the item it stored: it has to stay the same form then, so its page gives it
 * no key that changes with that.
 *
 * @param props - The page, the name of the form, and what the kind has of its own.
 * @returns The form, or nothing for a kind under another item when the name holds no id.
 */
export const KindForm = <Item extends StoredItem, Values, Field extends string>(
  props: KindFormProps<Item, Values, Field>,
) => (props.kind.place.parent !== undefined && props.part.id === undefined ? null : <OpenKindForm {...props} />);
