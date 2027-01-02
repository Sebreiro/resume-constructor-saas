import { useRef } from "react";
import type { RefObject } from "react";
import { useAddRole, useEditRole } from "@/api";
import type { RoleResponseDto } from "@/api";
import { useDateTexts } from "@/shared/library-view";
import { useFieldErrorText } from "./field-texts";
import type { ItemKind } from "./item-kind";
import { areSameRoleValues, roleFields, roleFormValues, toRoleRequest } from "./item-values";
import type { RoleField, RoleFormValues } from "./item-values";
import { KindForm } from "./kind-form";
import { checkRole } from "./library-field-checks";
import { libraryKinds } from "./library-kinds";
import { roleTexts } from "./library-texts";
import { RoleFields } from "./role-fields";
import type { OpenItemProps } from "./library-page";
import styles from "./item-text.module.css";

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

const roleKind: ItemKind<RoleResponseDto, RoleFormValues, RoleField> = {
  place: libraryKinds.role,
  fields: roleFields,
  newTitle: "role.new",
  editTitle: "role.edit",
  isHeaded: true,
  valuesOf: roleFormValues,
  isSame: (values, role) => areSameRoleValues(values, roleFormValues(role)),
  requestOf: toRoleRequest,
  check: checkRole,
  savedText: (role) => <RoleText role={role} />,
  useErrorText: () => useFieldErrorText(roleTexts),
  useFields: () => {
    const titleRef: RefObject<HTMLInputElement | null> = useRef(null);
    const locationRef: RefObject<HTMLInputElement | null> = useRef(null);
    const startRef: RefObject<HTMLInputElement | null> = useRef(null);
    const endRef: RefObject<HTMLInputElement | null> = useRef(null);
    const inputs = { title: titleRef, location: locationRef, start: startRef, end: endRef };
    return { inputs, draw: (state) => <RoleFields inputs={inputs} {...state} /> };
  },
  useCalls: () => {
    const [addRole, editRole] = [useAddRole(), useEditRole()];
    return {
      add: (values, jobId) => addRole({ jobId, data: toRoleRequest(values) }),
      edit: (values, { id, version }) => editRole({ roleId: id, data: { version, ...toRoleRequest(values) } }),
    };
  },
};

/**
 * The form of a role, a new one of a job or a stored one: the title, the location and the dates. Its bullets are items
 * of their own and stay as they are.
 *
 * @param props - The page, and the name of the form: with the id of the role, or for a new one of its job.
 * @returns The form.
 */
export const RoleForm = (props: OpenItemProps) => <KindForm {...props} kind={roleKind} />;
