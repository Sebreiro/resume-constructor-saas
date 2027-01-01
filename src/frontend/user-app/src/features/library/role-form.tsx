import { useRef } from "react";
import type { RefObject } from "react";
import { useAddRole, useEditRole } from "@/api";
import type { LibraryResponseDto, RoleResponseDto } from "@/api";
import { useTranslation } from "@/shared/i18n";
import { useDateTexts } from "./date-texts";
import { ItemForm } from "./item-form";
import { areSameRoleValues, roleFields, roleFormValues, toRoleRequest } from "./item-values";
import type { RoleFormValues } from "./item-values";
import { checkRole } from "./library-field-checks";
import { useLibraryTexts } from "./library-texts";
import { RoleFields } from "./role-fields";
import { useItemSave } from "./use-item-save";
import type { OwnedItemProps } from "./use-item-save";
import styles from "./work-part.module.css";

/**
 * The props of a part that shows a stored role.
 */
interface StoredRoleProps {
  /** The stored role. */
  readonly role: RoleResponseDto;
}

/**
 * What stands under the title of a role: its dates, and its location when it has one.
 *
 * @param props - The role.
 * @returns The lines.
 */
export const RoleDetails = ({ role: { start, end, location } }: StoredRoleProps) => {
  const { rangeText } = useDateTexts();

  return (
    <>
      <p className={styles["line"]}>{rangeText(start, end)}</p>
      {location ? (
        <p className={styles["location"]} dir="auto">
          {location}
        </p>
      ) : null}
    </>
  );
};

/**
 * A stored role as its text without its bullets, for the choice after a conflict.
 *
 * @param props - The role.
 * @returns The title and the lines under it.
 */
export const RoleText = ({ role }: StoredRoleProps) => (
  <div>
    <p className={styles["name"]} dir="auto">
      {role.title}
    </p>
    <RoleDetails role={role} />
  </div>
);

const isSameRole = (values: RoleFormValues, role: RoleResponseDto | undefined): boolean =>
  areSameRoleValues(values, roleFormValues(role));

const roleIn = ({ jobs }: LibraryResponseDto, roleId: string): RoleResponseDto | undefined =>
  jobs.flatMap(({ roles }) => roles).find(({ id }) => id === roleId);

/**
 * The form of a role, a new one of a job or a stored one: the title, the location and the dates. Its bullets are items
 * of their own and stay as they are. After a new role focus goes to its title, because the next step is under it.
 *
 * @param props - The page, and the name of the form: with the id of the role, or for a new one of its job.
 * @returns The form.
 */
export const RoleForm = ({ page, part }: OwnedItemProps) => {
  const { t } = useTranslation("library");
  const { fieldErrorText } = useLibraryTexts();
  const addRole = useAddRole();
  const editRole = useEditRole();
  const titleRef: RefObject<HTMLInputElement | null> = useRef(null);
  const locationRef: RefObject<HTMLInputElement | null> = useRef(null);
  const startRef: RefObject<HTMLInputElement | null> = useRef(null);
  const endRef: RefObject<HTMLInputElement | null> = useRef(null);
  const inputs = { title: titleRef, location: locationRef, start: startRef, end: endRef };
  const isNew = part.spot === "add";
  const { form, ...fields } = useItemSave({
    page,
    part,
    fields: roleFields,
    inputs,
    find: (library) => (isNew ? undefined : roleIn(library, part.id)),
    valuesOf: roleFormValues,
    isSame: isSameRole,
    requestOf: toRoleRequest,
    savedText: (role) => <RoleText role={role} />,
    check: checkRole,
    errorText: fieldErrorText,
    savedPlace: ({ id }) => (isNew ? { spot: "heading", kind: "role", id } : part),
    save: (values, shown) =>
      shown === undefined
        ? addRole({ jobId: part.id, data: toRoleRequest(values) })
        : editRole({ roleId: part.id, data: { version: shown.version, ...toRoleRequest(values) } }),
  });

  return (
    <ItemForm title={t(isNew ? "role.new" : "role.edit")} form={form}>
      <RoleFields inputs={inputs} {...fields} />
    </ItemForm>
  );
};
