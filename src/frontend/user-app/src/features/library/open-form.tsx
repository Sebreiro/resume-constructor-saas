import type { ComponentType } from "react";
import { BulletForm } from "./bullet-form";
import { CertificationForm } from "./certification-form";
import { ContactForm } from "./contact-form";
import { EducationForm } from "./education-form";
import { PlacedForm } from "./form-place";
import { JobForm, NewJobForm } from "./job-form";
import { LanguageForm } from "./language-form";
import { OwnItemForm } from "./own-item-form";
import { OwnSectionForm } from "./own-section-form";
import { ProfileForm } from "./profile-part";
import { ProjectForm } from "./project-form";
import { RoleForm } from "./role-form";
import { SkillForm } from "./skill-form";
import { SkillGroupForm } from "./skill-group-form";
import { SummaryForm } from "./summary-form";
import type { OpenItemProps, PagePartProps } from "./library-page";
import type { LibraryItemKind } from "./use-library-focus";

/**
 * The form of each kind, so a kind without one does not compile.
 */
const forms: Readonly<Record<LibraryItemKind, ComponentType<OpenItemProps>>> = {
  profile: ProfileForm,
  contact: ContactForm,
  job: JobForm,
  role: RoleForm,
  bullet: BulletForm,
  summary: SummaryForm,
  education: EducationForm,
  skillGroup: SkillGroupForm,
  skill: SkillForm,
  language: LanguageForm,
  project: ProjectForm,
  certification: CertificationForm,
  ownSection: OwnSectionForm,
  ownItem: OwnItemForm,
};

/**
 * The form of a new item of a kind whose new item is more than the item itself: a job is made with its first role. It
 * stays the form when that item was stored and the user typed on.
 */
const newForms: Readonly<Partial<typeof forms>> = { job: NewJobForm };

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

  if (part === undefined || part.spot === "delete") {
    return null;
  }
  const Form = (opened?.spot === "add" ? newForms[part.kind] : undefined) ?? forms[part.kind];

  return (
    <PlacedForm key={openings} page={page}>
      <Form page={page} part={part} />
    </PlacedForm>
  );
};
