import { useDeleteCustomItem, useDeleteCustomSection, useOrderCustomItems, useOrderCustomSections } from "@/api";
import type { CustomItemResponseDto, CustomSectionResponseDto } from "@/api";
import { isolatedName, useTranslation } from "@/shared/i18n";
import { OwnItemView } from "@/shared/library-view";
import { ItemSection } from "./item-section";
import type { PagePartProps } from "./library-page";
import type { ListKind } from "./list-kind";

/**
 * The items of an own section. Each one is a group named by its title, with a line above it: the title, and what the
 * item says under it.
 */
const ownItemList: ListKind<CustomItemResponseDto> = {
  kind: "ownItem",
  look: "group",
  textOf: (item) => <OwnItemView item={item} />,
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("ownItem.add"),
      emptyText: t("ownItem.empty"),
      nameOf: (item) => item.title,
      questionOf: (item) => t("delete.item", { name: isolatedName(item.title) }),
      confirmText: t("delete.confirmOwnItem"),
    };
  },
  useListCalls: () => {
    const [deleteItem, orderItems] = [useDeleteCustomItem(), useOrderCustomItems()];
    return {
      remove: (customItemId, params) => deleteItem({ customItemId, params }),
      order: (data, customSectionId) => orderItems({ customSectionId, data }),
    };
  },
};

/**
 * The sections of the user's own. Each one is a card named by its title, with its items under it. The question before
 * the delete of a section says how many items go with it, as the page shows them, when it has one.
 */
const ownSectionList: ListKind<CustomSectionResponseDto> = {
  kind: "ownSection",
  look: "group",
  textOf: () => null,
  listOf: (page, { id, title: name, items }) => (
    <ItemSection page={page} kind={ownItemList} items={items} owner={{ id, name }} />
  ),
  useTexts: () => {
    const { t } = useTranslation("library");
    return {
      addText: t("ownSections.add"),
      nameOf: ({ title }) => title,
      questionOf: ({ title, items: { length: count } }) => {
        const name = isolatedName(title);
        return count === 0
          ? t("delete.item", { name })
          : t("delete.itemWithParts", { name, parts: t("count.items", { count }) });
      },
      confirmText: t("delete.confirmOwnSection"),
    };
  },
  useListCalls: () => {
    const [deleteSection, orderSections] = [useDeleteCustomSection(), useOrderCustomSections()];
    return {
      remove: (customSectionId, params) => deleteSection({ customSectionId, params }),
      order: (data) => orderSections({ data }),
    };
  },
};

/**
 * What stands under the heading "Your own sections": one card for each section in the order of the user, with its
 * items, and after them "Add a section", or the form of a new section in the place of that button.
 *
 * @param props - The page.
 * @returns The cards, and the button or the form.
 */
export const OwnSectionsSection = ({ page }: PagePartProps) => (
  <ItemSection page={page} kind={ownSectionList} items={page.library.customSections} />
);
