import { useRef } from "react";
import { useAddBullet, useEditBullet } from "@/api";
import type { BulletResponseDto } from "@/api";
import { FormattedText, FormattedTextField, haveSameText } from "@/shared/formatted-text";
import type { FormattedTextHandle } from "@/shared/formatted-text";
import { useTranslation } from "@/shared/i18n";
import type { ItemFields, ItemKind } from "./item-kind";
import { bulletFields, bulletFormValues, toBulletRequest } from "./item-values";
import type { BulletField, BulletFormValues } from "./item-values";
import { KindForm } from "./kind-form";
import { checkBullet } from "./library-field-checks";
import { libraryKinds } from "./library-kinds";
import { libraryLimits } from "./library-limits";
import { toTextRuns } from "./library-runs";
import { useLibraryTexts } from "./library-texts";
import type { OpenItemProps } from "./library-page";

/**
 * The one field of a bullet, with its two error lines on it: the one of the text and the one of an address in it. An
 * address that is typed and not set yet counts as a change, and a save sets it first.
 */
const useBulletFields = (): ItemFields<BulletFormValues, BulletField> => {
  const { t } = useTranslation("library");
  const areaRef = useRef<HTMLElement>(null);
  const handleRef = useRef<FormattedTextHandle>(null);

  return {
    inputs: { runs: areaRef, "runs.link": areaRef },
    enter: () => handleRef.current?.focus(),
    settle: () => handleRef.current?.settleLink() ?? true,
    draw: ({ values, lineOf, onChange }, save) => (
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
        onEnter={save}
        areaRef={areaRef}
        ref={handleRef}
      />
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
  isSame: ({ runs, isLinkTyped }, bullet) => !isLinkTyped && haveSameText(runs, bulletFormValues(bullet).runs),
  requestOf: (values) => ({ ...toBulletRequest(values), isLinkTyped: values.isLinkTyped }),
  check: checkBullet,
  savedText: ({ runs }) => <FormattedText runs={toTextRuns(runs)} />,
  useErrorText: () => {
    const { fieldErrorText } = useLibraryTexts();
    return (field, error) => fieldErrorText(field, error);
  },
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
