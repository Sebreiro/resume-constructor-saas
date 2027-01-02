import { useRef } from "react";
import { useAddBullet, useEditBullet } from "@/api";
import type { BulletResponseDto, LibraryResponseDto } from "@/api";
import { FormattedText, FormattedTextField, haveSameText } from "@/shared/formatted-text";
import type { FormattedTextHandle } from "@/shared/formatted-text";
import { useTranslation } from "@/shared/i18n";
import { ItemForm } from "./item-form";
import { bulletFields, bulletFormValues, toBulletRequest } from "./item-values";
import type { BulletFormValues } from "./item-values";
import { checkBullet } from "./library-field-checks";
import { libraryLimits } from "./library-limits";
import { toTextRuns } from "./library-runs";
import { useLibraryTexts } from "./library-texts";
import { useItemSave } from "./use-item-save";
import type { OwnedItemProps } from "./library-page";

const isSameBullet = ({ runs, isLinkTyped }: BulletFormValues, bullet: BulletResponseDto | undefined): boolean =>
  !isLinkTyped && haveSameText(runs, bulletFormValues(bullet).runs);

const bulletIn = ({ jobs }: LibraryResponseDto, bulletId: string): BulletResponseDto | undefined =>
  jobs
    .flatMap(({ roles }) => roles)
    .flatMap(({ bullets }) => bullets)
    .find(({ id }) => id === bulletId);

/**
 * The form of a bullet, a new one of a role or a stored one: one field with bold words and links. An address that is
 * typed and not set yet counts as a change, and "Save" sets it first. An error of the text and one of an address in it
 * stand on the same field. After a new bullet focus goes back to the add button, because the next step is often another
 * one.
 *
 * @param props - The page, and the name of the form: with the id of the bullet, or for a new one of its role.
 * @returns The form.
 */
export const BulletForm = ({ page, part }: OwnedItemProps) => {
  const { t } = useTranslation("library");
  const { fieldErrorText } = useLibraryTexts();
  const addBullet = useAddBullet();
  const editBullet = useEditBullet();
  const areaRef = useRef<HTMLElement>(null);
  const handleRef = useRef<FormattedTextHandle>(null);
  const isNew = part.spot === "add";
  const { form, values, lineOf, onChange } = useItemSave({
    page,
    part,
    fields: bulletFields,
    inputs: { runs: areaRef, "runs.link": areaRef },
    find: (library) => (isNew ? undefined : bulletIn(library, part.id)),
    valuesOf: bulletFormValues,
    isSame: isSameBullet,
    requestOf: (typed) => ({ ...toBulletRequest(typed), isLinkTyped: typed.isLinkTyped }),
    savedText: ({ runs }) => <FormattedText runs={toTextRuns(runs)} />,
    enter: () => handleRef.current?.focus(),
    settle: () => handleRef.current?.settleLink() ?? true,
    check: checkBullet,
    errorText: (field, error) => fieldErrorText(field, error),
    savedPlace: () => part,
    add: (typed) => addBullet({ roleId: part.id, data: toBulletRequest(typed) }),
    edit: (typed, { id, version }) => editBullet({ bulletId: id, data: { version, ...toBulletRequest(typed) } }),
  });

  return (
    <ItemForm title={t(isNew ? "bullet.new" : "bullet.edit")} form={form} isWide>
      <FormattedTextField
        label={t("field.bulletText")}
        maxLength={libraryLimits.bulletText}
        initialRuns={values.runs}
        {...lineOf("runs")}
        {...lineOf("runs.link")}
        onChange={(runs) => {
          onChange({ runs }, bulletFields);
        }}
        onLinkTyped={(isLinkTyped) => {
          onChange({ isLinkTyped }, []);
        }}
        onEnter={form.onSubmit}
        areaRef={areaRef}
        ref={handleRef}
      />
    </ItemForm>
  );
};
