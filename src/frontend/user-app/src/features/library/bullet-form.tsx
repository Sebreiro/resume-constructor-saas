import { useAddBullet, useEditBullet } from "@/api";
import type { BulletResponseDto } from "@/api";
import { FormattedText } from "@/shared/formatted-text";
import { useTranslation } from "@/shared/i18n";
import { toTextRuns } from "@/shared/library-view";
import { useFieldErrorText } from "./field-texts";
import type { ItemFields, ItemKind } from "./item-kind";
import { bulletFields, bulletFormValues, toBulletRequest } from "./item-values";
import type { BulletField, BulletFormValues } from "./item-values";
import { KindForm } from "./kind-form";
import { checkBullet } from "./library-field-checks";
import { libraryKinds } from "./library-kinds";
import { bulletTexts } from "./library-texts";
import type { OpenItemProps } from "./library-page";
import { isSameText, TextPart, useTextPart } from "./text-part";

/**
 * The one field of a bullet. It is the first one of its form, so the form enters it by its own way in.
 */
const useBulletFields = (): ItemFields<BulletFormValues, BulletField> => {
  const { t } = useTranslation("library");
  const { inputs, handleRef, settle, enter } = useTextPart();

  return {
    inputs,
    enter,
    settle,
    draw: (state, save) => (
      <TextPart {...state} inputs={inputs} handleRef={handleRef} label={t("field.bulletText")} onEnter={save} />
    ),
  };
};

const bulletKind: ItemKind<BulletResponseDto, BulletFormValues, BulletField> = {
  place: libraryKinds.bullet,
  fields: bulletFields,
  newTitle: "bullet.new",
  editTitle: "bullet.edit",
  isHeaded: false,
  isWide: true,
  valuesOf: bulletFormValues,
  isSame: (values, bullet) => isSameText(values, bulletFormValues(bullet)),
  requestOf: (values) => ({ ...toBulletRequest(values), isLinkTyped: values.isLinkTyped }),
  check: checkBullet,
  savedText: ({ runs }) => <FormattedText runs={toTextRuns(runs)} />,
  useErrorText: () => useFieldErrorText(bulletTexts),
  useFields: useBulletFields,
  useCalls: () => {
    const [addBullet, editBullet] = [useAddBullet(), useEditBullet()];
    return {
      add: (values, roleId) => addBullet({ roleId, data: toBulletRequest(values) }),
      edit: (values, { id, version }) => editBullet({ bulletId: id, data: { version, ...toBulletRequest(values) } }),
    };
  },
};

/**
 * The form of a bullet, a new one of a role or a stored one: one field with bold words and links.
 *
 * @param props - The page, and the name of the form: with the id of the bullet, or for a new one of its role.
 * @returns The form.
 */
export const BulletForm = (props: OpenItemProps) => <KindForm {...props} kind={bulletKind} />;
