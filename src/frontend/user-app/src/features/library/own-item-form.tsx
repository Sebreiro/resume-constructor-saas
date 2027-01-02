import { useRef } from "react";
import { useAddCustomItem, useEditCustomItem } from "@/api";
import type { CustomItemResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { DatedTextFields, useDatedText } from "./dated-text";
import { dateRangeTexts, formattedTexts, lineTexts, useFieldErrorText } from "./field-texts";
import type { ItemFields, ItemKind } from "./item-kind";
import { KindForm } from "./kind-form";
import styles from "./library-fields.module.css";
import { libraryKinds } from "./library-kinds";
import type { OpenItemProps } from "./library-page";
import { LineField } from "./one-line-form";
import { checkOwnItem, isSameOwnItem, ownItemFields, ownItemValuesOf, toOwnItemRequest } from "./own-item-values";
import type { OwnItemField, OwnItemValues } from "./own-item-values";
import { OwnItemView } from "./own-item-view";
import itemStyles from "./work-part.module.css";

const ownItemTexts = {
  title: lineTexts("itemTitleRequired"),
  subtitle: lineTexts(),
  ...dateRangeTexts("field.goesOn"),
  ...formattedTexts(),
};

/**
 * The fields of an item in the order of the form: the title, the organization or place, the dates with their box, and
 * the description. Only the description is as wide as the form.
 */
const useOwnItemFields = (): ItemFields<OwnItemValues, OwnItemField> => {
  const { t } = useTranslation("library");
  const titleRef = useRef<HTMLInputElement>(null);
  const subtitleRef = useRef<HTMLInputElement>(null);
  const { settle, ...dated } = useDatedText();

  return {
    inputs: { title: titleRef, subtitle: subtitleRef, ...dated.inputs },
    settle,
    draw: (state, save) => (
      <div className={styles["fields"]}>
        <LineField
          label={t("field.itemTitle")}
          isRequired
          text={state.values.title}
          inputRef={titleRef}
          line={state.lineOf("title")}
          onType={(title) => {
            state.onChange({ title }, ["title"]);
          }}
        />
        <LineField
          label={t("field.subtitleOptional")}
          isRequired={false}
          text={state.values.subtitle}
          inputRef={subtitleRef}
          line={state.lineOf("subtitle")}
          onType={(subtitle) => {
            state.onChange({ subtitle }, ["subtitle"]);
          }}
        />
        <DatedTextFields
          {...state}
          {...dated}
          boxLabel={t("field.goesOn")}
          textLabel={t("field.descriptionOptional")}
          onEnter={save}
        />
      </div>
    ),
  };
};

const ownItemKind: ItemKind<CustomItemResponseDto, OwnItemValues, OwnItemField> = {
  place: libraryKinds.ownItem,
  fields: ownItemFields,
  newTitle: "ownItem.new",
  editTitle: "ownItem.edit",
  isHeaded: false,
  isWide: true,
  valuesOf: ownItemValuesOf,
  isSame: isSameOwnItem,
  requestOf: (values) => ({ ...toOwnItemRequest(values), isLinkTyped: values.isLinkTyped }),
  check: checkOwnItem,
  savedText: (item) => (
    <div>
      <p className={itemStyles["name"]} dir="auto">
        {item.title}
      </p>
      <OwnItemView item={item} />
    </div>
  ),
  useErrorText: () => useFieldErrorText(ownItemTexts),
  useFields: useOwnItemFields,
  useCalls: () => {
    const [addItem, editItem] = [useAddCustomItem(), useEditCustomItem()];
    return {
      add: (values, customSectionId) => addItem({ customSectionId, data: toOwnItemRequest(values) }),
      edit: (values, { id, version }) => editItem({ customItemId: id, data: { version, ...toOwnItemRequest(values) } }),
    };
  },
};

/**
 * The form of an item of an own section, a new one or a stored one: the title, and what may be missing, the
 * organization or the place, the dates and the description.
 *
 * @param props - The page, and the name of the form: with the id of the item, or for a new one of its section.
 * @returns The form.
 */
export const OwnItemForm = (props: OpenItemProps) => <KindForm {...props} kind={ownItemKind} />;
