import type { ReactNode } from "react";
import { BulletForm } from "./bullet-form";
import { ContactForm } from "./contact-item";
import { PlacedForm } from "./form-place";
import { JobForm, NewJobForm } from "./job-form";
import { ProfileForm } from "./profile-part";
import { RoleForm } from "./role-form";
import type { OpenItemProps, OwnedItemProps, PagePartProps } from "./use-item-save";
import type { LibraryItemKind } from "./use-library-focus";

const hasId = (props: OpenItemProps): props is OwnedItemProps => props.part.id !== undefined;

const forms: Readonly<Record<LibraryItemKind, (props: OpenItemProps, isForNew: boolean) => ReactNode>> = {
  profile: (props) => <ProfileForm {...props} />,
  contact: (props) => <ContactForm {...props} />,
  job: (props, isForNew) => {
    if (isForNew) {
      return <NewJobForm {...props} />;
    }
    return hasId(props) ? <JobForm {...props} /> : null;
  },
  role: (props) => (hasId(props) ? <RoleForm {...props} /> : null),
  bullet: (props) => (hasId(props) ? <BulletForm {...props} /> : null),
};

/**
 * The one open form of the library page. It is drawn here and not by the part it stands in, so it stays the same form
 * when it becomes the one of the item that was just made: see `FormPlace`. Each opening makes a new form. A question
 * before a delete is no form and stands in its item.
 *
 * @param props - The page.
 * @returns The form, or nothing while none is open.
 */
export const OpenForm = ({ page }: PagePartProps) => {
  const { part, opened, openings } = page.openPart;

  return part === undefined || part.spot === "delete" ? null : (
    <PlacedForm key={openings} page={page}>
      {forms[part.kind]({ page, part }, opened?.spot === "add")}
    </PlacedForm>
  );
};
