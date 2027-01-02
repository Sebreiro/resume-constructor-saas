/**
 * A piece of a formatted text in the library.
 */
export interface LibraryRun {
  readonly text: string;
  readonly bold: boolean;
  readonly link?: string | null | undefined;
}

/**
 * What the module reads of every item of a library.
 */
export interface LibraryItem {
  readonly id: string;

  /** The moment at which the item was made, in UTC and with `+00:00` at its end, so two of them compare as texts. */
  readonly createdAt: string;
}

/**
 * A way to reach the person.
 */
export interface LibraryContact extends LibraryItem {
  readonly type: string;
  readonly value: string;
  readonly label?: string | null | undefined;
}

/**
 * A text about the person. Its label is private: the resume never shows it.
 */
export interface LibrarySummary extends LibraryItem {
  readonly label?: string | null | undefined;
  readonly runs: readonly LibraryRun[];
}

/**
 * One line of what the person did in a role.
 */
export interface LibraryBullet extends LibraryItem {
  readonly runs: readonly LibraryRun[];
}

/**
 * A position the person held in a job.
 */
export interface LibraryRole extends LibraryItem {
  readonly title: string;
  readonly start: string;
  readonly end?: string | null | undefined;
  readonly location?: string | null | undefined;
  readonly bullets: readonly LibraryBullet[];
}

/**
 * A company with the roles the person had there.
 */
export interface LibraryJob extends LibraryItem {
  readonly company: string;
  readonly description?: string | null | undefined;
  readonly roles: readonly LibraryRole[];
}

/**
 * A qualification and where it was earned.
 */
export interface LibraryEducation extends LibraryItem {
  readonly qualification: string;
  readonly institution: string;
  readonly location?: string | null | undefined;
  readonly start?: string | null | undefined;
  readonly end?: string | null | undefined;
  readonly runs?: readonly LibraryRun[] | null | undefined;
}

/**
 * A skill.
 */
export interface LibrarySkill extends LibraryItem {
  readonly name: string;
}

/**
 * A heading over skills.
 */
export interface LibrarySkillGroup extends LibraryItem {
  readonly name: string;
  readonly skills: readonly LibrarySkill[];
}

/**
 * A language the person speaks, with its level as a step such as `B2`.
 */
export interface LibraryLanguage extends LibraryItem {
  readonly name: string;
  readonly level: string;
}

/**
 * A project.
 */
export interface LibraryProject extends LibraryItem {
  readonly name: string;
  readonly link?: string | null | undefined;
  readonly start?: string | null | undefined;
  readonly end?: string | null | undefined;
  readonly runs?: readonly LibraryRun[] | null | undefined;
}

/**
 * A certification.
 */
export interface LibraryCertification extends LibraryItem {
  readonly name: string;
  readonly issuer?: string | null | undefined;
  readonly issued?: string | null | undefined;
  readonly expires?: string | null | undefined;
  readonly link?: string | null | undefined;
}

/**
 * An item of a section that the user made.
 */
export interface LibraryOwnItem extends LibraryItem {
  readonly title: string;
  readonly subtitle?: string | null | undefined;
  readonly start?: string | null | undefined;
  readonly end?: string | null | undefined;
  readonly runs?: readonly LibraryRun[] | null | undefined;
}

/**
 * A section that the user made, with a title of the user.
 */
export interface LibraryOwnSection extends LibraryItem {
  readonly title: string;
  readonly items: readonly LibraryOwnItem[];
}

/**
 * The library, as the server answers it. The module declares what it reads by itself, so it depends on nothing; the
 * types of the generated client fit by their shape. Every list is in the order of the user.
 */
export interface LibraryInput {
  readonly profile?: { readonly fullName: string; readonly location?: string | null | undefined } | null | undefined;
  readonly contacts: readonly LibraryContact[];
  readonly summaries: readonly LibrarySummary[];
  readonly jobs: readonly LibraryJob[];
  readonly education: readonly LibraryEducation[];
  readonly skillGroups: readonly LibrarySkillGroup[];
  readonly spokenLanguages: readonly LibraryLanguage[];
  readonly projects: readonly LibraryProject[];
  readonly certifications: readonly LibraryCertification[];
  readonly customSections: readonly LibraryOwnSection[];
}

/**
 * What a resume says about one item of the library. An item without a row is one the resume says nothing about.
 */
export interface ResumeItemInput {
  readonly itemId: string;

  /** True when the user put the item in, false when the user left it out, missing when neither was said. */
  readonly isShown?: boolean | null | undefined;

  /** The place in its list; for an own section the place among all sections. */
  readonly position?: number | null | undefined;
}

/**
 * The place of a fixed section among all sections.
 */
export interface ResumeSectionInput {
  readonly section: string;
  readonly position?: number | null | undefined;
}

/**
 * The stored resume: statements about items of the library by their ids, and no text of them. The order of the rows
 * means nothing.
 */
export interface ResumeInput {
  /** The moment at which the resume was made, in the form of the moment of an item. */
  readonly createdAt: string;
  readonly items: readonly ResumeItemInput[];
  readonly sections: readonly ResumeSectionInput[];
}

/**
 * The item of the library behind each of the thirteen kinds.
 */
export interface LibraryItems {
  readonly contact: LibraryContact;
  readonly summary: LibrarySummary;
  readonly job: LibraryJob;
  readonly role: LibraryRole;
  readonly bullet: LibraryBullet;
  readonly education: LibraryEducation;
  readonly skillGroup: LibrarySkillGroup;
  readonly skill: LibrarySkill;
  readonly language: LibraryLanguage;
  readonly project: LibraryProject;
  readonly certification: LibraryCertification;
  readonly ownSection: LibraryOwnSection;
  readonly ownItem: LibraryOwnItem;
}

/**
 * The name of a kind of item.
 */
export type ItemKind = keyof LibraryItems;

/**
 * An item of the library beside the name of its kind, so a look at the name gives the type of the item.
 *
 * @typeParam Kind - The kinds the item may have; every kind when it is not given.
 */
export type KindedItem<Kind extends ItemKind = ItemKind> = {
  readonly [Name in Kind]: { readonly kind: Name; readonly item: LibraryItems[Name] };
}[Kind];

/**
 * The name of a section that every resume has, as the contract of the server writes it.
 */
export type FixedSectionName =
  "Summaries" | "WorkExperience" | "Education" | "Skills" | "Languages" | "Projects" | "Certifications";

/**
 * A piece of a formatted text in a resume, with the marks of the library.
 */
export interface ResolvedRun {
  readonly text: string;
  readonly bold: boolean;
  readonly link?: string;
}

/**
 * A contact in the head of a resume. The label is the one the user gave a contact of the type `Other`.
 */
export interface ResolvedContact {
  readonly id: string;
  readonly type: string;
  readonly value: string;
  readonly label?: string;
}

/**
 * The head of a resume. It comes before every section. The name is missing while the library has no profile.
 */
export interface ResolvedHead {
  readonly name?: string;
  readonly location?: string;
  readonly contacts: readonly ResolvedContact[];
}

/**
 * A summary or a bullet: an item that is one formatted text.
 */
export interface ResolvedText {
  readonly id: string;
  readonly runs: readonly ResolvedRun[];
}

/**
 * A role with its shown bullets, which may be none. Without an end it goes on.
 */
export interface ResolvedRole {
  readonly id: string;
  readonly title: string;
  readonly start: string;
  readonly end?: string;
  readonly location?: string;
  readonly bullets: readonly ResolvedText[];
}

/**
 * A job with its shown roles, at least one.
 */
export interface ResolvedJob {
  readonly id: string;
  readonly company: string;
  readonly description?: string;
  readonly roles: readonly ResolvedRole[];
}

/**
 * An entry of the education.
 */
export interface ResolvedEducation {
  readonly id: string;
  readonly qualification: string;
  readonly institution: string;
  readonly location?: string;
  readonly start?: string;
  readonly end?: string;
  readonly runs?: readonly ResolvedRun[];
}

/**
 * A skill.
 */
export interface ResolvedSkill {
  readonly id: string;
  readonly name: string;
}

/**
 * A group of skills with its shown skills, at least one.
 */
export interface ResolvedSkillGroup {
  readonly id: string;
  readonly name: string;
  readonly skills: readonly ResolvedSkill[];
}

/**
 * A language with its level as a step such as `B2`; the word for it belongs to the language of the resume.
 */
export interface ResolvedLanguage {
  readonly id: string;
  readonly name: string;
  readonly level: string;
}

/**
 * A project.
 */
export interface ResolvedProject {
  readonly id: string;
  readonly name: string;
  readonly link?: string;
  readonly start?: string;
  readonly end?: string;
  readonly runs?: readonly ResolvedRun[];
}

/**
 * A certification.
 */
export interface ResolvedCertification {
  readonly id: string;
  readonly name: string;
  readonly issuer?: string;
  readonly issued?: string;
  readonly expires?: string;
  readonly link?: string;
}

/**
 * An item of an own section.
 */
export interface ResolvedOwnItem {
  readonly id: string;
  readonly title: string;
  readonly subtitle?: string;
  readonly start?: string;
  readonly end?: string;
  readonly runs?: readonly ResolvedRun[];
}

/**
 * A section of a resume with its shown items, at least one. A fixed section has no title here, because its words belong
 * to the language of the resume; the title of an own section is a text of the user and stands here.
 */
export type ResolvedSection =
  | { readonly kind: "Summaries"; readonly items: readonly ResolvedText[] }
  | { readonly kind: "WorkExperience"; readonly items: readonly ResolvedJob[] }
  | { readonly kind: "Education"; readonly items: readonly ResolvedEducation[] }
  | { readonly kind: "Skills"; readonly items: readonly ResolvedSkillGroup[] }
  | { readonly kind: "Languages"; readonly items: readonly ResolvedLanguage[] }
  | { readonly kind: "Projects"; readonly items: readonly ResolvedProject[] }
  | { readonly kind: "Certifications"; readonly items: readonly ResolvedCertification[] }
  | {
      readonly kind: "Own";
      readonly id: string;
      readonly title: string;
      readonly items: readonly ResolvedOwnItem[];
    };

/**
 * What a resume shows, in its order. It is plain JSON: written and read back it is equal. Dates are the texts of the
 * library, a missing value is a missing member and never null, and each item has the id it has in the library.
 */
export interface ResolvedResume {
  /** The number of this form. A change of the form that an older reader does not understand gets the next number. */
  readonly format: 1;
  readonly head: ResolvedHead;
  readonly sections: readonly ResolvedSection[];
}

/**
 * Names one section in an order of sections: a fixed one by its name, an own one by its id.
 */
export type SectionPlace = { readonly section: FixedSectionName } | { readonly itemId: string };

/**
 * A change of a stored resume, as it is sent: a tick of items, the whole new order of one list, or the whole new order
 * of the sections.
 */
export type ResumeChange =
  | { readonly kind: "shown"; readonly isShown: boolean; readonly itemIds: readonly string[] }
  | { readonly kind: "itemOrder"; readonly itemIds: readonly string[] }
  | { readonly kind: "sectionOrder"; readonly sections: readonly SectionPlace[] };

/**
 * What a user pressed in the list of choices.
 */
export type ResumePress =
  | { readonly kind: "tick"; readonly itemId: string; readonly isShown: boolean }
  | { readonly kind: "leaveOutNew" }
  | { readonly kind: "move"; readonly itemId: string; readonly direction: "up" | "down" }
  | { readonly kind: "moveSection"; readonly section: SectionPlace; readonly direction: "up" | "down" };

/**
 * Why a ticked item is not in the resume: an item above it is not ticked (`job`, `role`, `group`, `section`), nothing
 * under it is shown (`needsRole`, `needsSkill`, `needsItem`), or there is nothing under it (`empty`).
 */
export type NotShownReason = "job" | "role" | "group" | "section" | "needsRole" | "needsSkill" | "needsItem" | "empty";

/**
 * One item of the library as a choice for the resume.
 */
export type ItemChoice = KindedItem & {
  readonly id: string;
  readonly isTicked: boolean;
  readonly isShown: boolean;

  /** Whether the item was made after the resume and the resume says nothing about its tick. */
  readonly isNew: boolean;

  /** Whether the item can be moved at all: it is shown, and so is another one of its list. */
  readonly hasMoves: boolean;
  readonly canMoveUp: boolean;
  readonly canMoveDown: boolean;

  /** Why a ticked item is not shown; undefined for every other item. */
  readonly notShown: NotShownReason | undefined;

  /** The items under this one, in the order of the resume. */
  readonly children: readonly ItemChoice[];
};

/**
 * What the choice of a fixed and of an own section have in common.
 */
export interface SectionMoves {
  readonly items: readonly ItemChoice[];
  readonly hasMoves: boolean;
  readonly canMoveUp: boolean;
  readonly canMoveDown: boolean;
}

/**
 * One section with its items as choices. An own section is an item of the library too and has its own tick.
 */
export type SectionChoice =
  | (SectionMoves & { readonly kind: FixedSectionName; readonly place: { readonly section: FixedSectionName } })
  | (SectionMoves & { readonly kind: "Own"; readonly place: { readonly itemId: string }; readonly own: ItemChoice });

/**
 * Every item of the library as a choice, in the order of the resume.
 */
export interface ResumeChoices {
  readonly contacts: readonly ItemChoice[];
  readonly sections: readonly SectionChoice[];

  /** The ids of the new items, in the order of the page. */
  readonly newItemIds: readonly string[];

  /** Whether the library has no item. */
  readonly isEmpty: boolean;
}
