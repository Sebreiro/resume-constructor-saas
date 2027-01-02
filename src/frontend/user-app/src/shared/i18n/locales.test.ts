import { expect, test } from "vitest";
import { languages, resources } from "./resources";
import type { Language } from "./resources";

const accountKeys = [
  "form.sending",
  "field.email",
  "field.password",
  "field.newPassword",
  "field.passwordHint",
  "field.showPassword",
  "link.goToSignIn",
  "fieldError.emailRequired",
  "fieldError.emailInvalid",
  "fieldError.passwordRequired",
  "fieldError.passwordTooShort",
  "fieldError.passwordTooLong",
  "fieldError.consentRequired",
  "fieldError.unknown",
  "problem.rateLimited",
  "problem.documentsChanged",
  "problem.invalidCredentials",
  "problem.emailNotVerified",
  "problem.resetLinkInvalid",
  "problem.verifyLinkInvalid",
  "signUp.title",
  "signUp.consent",
  "signUp.submit",
  "signUp.haveAccount",
  "inbox.title",
  "inbox.verifyText",
  "inbox.help",
  "inbox.sendAgain",
  "inbox.otherAddress",
  "inbox.verifySent",
  "inbox.resetText",
  "inbox.resetSent",
  "signIn.title",
  "signIn.submit",
  "signIn.forgot",
  "signIn.noAccount",
  "forgot.title",
  "forgot.sentence",
  "forgot.submit",
  "forgot.back",
  "reset.title",
  "reset.submit",
  "reset.doneTitle",
  "reset.doneText",
  "reset.linkTitle",
  "reset.askNewLink",
  "verify.title",
  "verify.checking",
  "verify.verified",
  "account.title",
  "account.checking",
  "problem.lastSignInMethod",
  "problem.passwordAlreadySet",
  "problem.googleAlreadyConnected",
  "google.or",
  "google.continue",
  "google.opening",
  "googleResult.cancelled",
  "googleResult.failed",
  "googleResult.emailNotVerified",
  "googleResult.accountExists",
  "googleResult.googleInUse",
  "googleResult.connected",
  "googleResult.connectFailed",
  "googleSignUp.title",
  "googleSignUp.sentence",
  "googleSignUp.checking",
  "googleSignUp.ended",
  "googleSignUp.back",
  "waysIn.title",
  "waysIn.google",
  "waysIn.passwordSet",
  "waysIn.passwordNotSet",
  "waysIn.googleConnected",
  "waysIn.googleNotConnected",
  "waysIn.removePassword",
  "waysIn.addPassword",
  "waysIn.connectGoogle",
  "waysIn.disconnectGoogle",
  "waysIn.passwordOnly",
  "waysIn.googleOnly",
  "waysIn.checking",
  "waysIn.passwordAdded",
  "waysIn.passwordRemoved",
  "waysIn.googleDisconnected",
];

const sectionNumbers = [1, 2, 3, 4, 5];

const sectionKeys = (document: string): readonly string[] =>
  sectionNumbers.flatMap((section) => [
    `${document}.s${String(section)}Heading`,
    `${document}.s${String(section)}Text`,
  ]);

const legalKeys = [
  "terms.title",
  "privacy.title",
  "draftNote",
  "version",
  ...sectionKeys("terms"),
  ...sectionKeys("privacy"),
];

const libraryKeys = [
  "page.title",
  "page.sentence",
  "load.loading",
  "load.savedNotShown",
  "sections.label",
  "profile.heading",
  "profile.empty",
  "profile.add",
  "profile.edit",
  "contacts.heading",
  "contacts.empty",
  "contacts.add",
  "contacts.new",
  "contacts.edit",
  "contactKind.email",
  "contactKind.phone",
  "contactKind.linkedIn",
  "contactKind.gitHub",
  "contactKind.website",
  "contactKind.other",
  "work.heading",
  "work.empty",
  "work.add",
  "job.new",
  "job.edit",
  "job.firstRole",
  "role.add",
  "role.new",
  "role.edit",
  "bullet.empty",
  "bullet.add",
  "bullet.new",
  "bullet.edit",
  "bullet.name",
  "summaries.heading",
  "summaries.empty",
  "summaries.add",
  "summaries.new",
  "summaries.edit",
  "summaries.name",
  "education.heading",
  "education.empty",
  "education.add",
  "education.new",
  "education.edit",
  "skillGroups.heading",
  "skillGroups.empty",
  "skillGroups.add",
  "skillGroups.new",
  "skillGroups.edit",
  "languages.heading",
  "languages.empty",
  "languages.add",
  "languages.new",
  "languages.edit",
  "projects.heading",
  "projects.empty",
  "projects.add",
  "projects.new",
  "projects.edit",
  "certifications.heading",
  "certifications.empty",
  "certifications.add",
  "certifications.new",
  "certifications.edit",
  "ownSections.heading",
  "ownSections.empty",
  "ownSections.add",
  "ownSections.new",
  "ownSections.edit",
  "skill.empty",
  "skill.add",
  "skill.new",
  "skill.edit",
  "ownItem.empty",
  "ownItem.add",
  "ownItem.new",
  "ownItem.edit",
  "level.none",
  "level.a1",
  "level.a2",
  "level.b1",
  "level.b2",
  "level.c1",
  "level.c2",
  "level.native",
  "field.fullName",
  "field.location",
  "field.locationOptional",
  "field.contactKind",
  "field.contactLabel",
  "field.phone",
  "field.link",
  "field.company",
  "field.description",
  "field.roleTitle",
  "field.startMonth",
  "field.startYear",
  "field.worksHere",
  "field.endMonth",
  "field.endYear",
  "field.bulletText",
  "field.summaryText",
  "field.summaryLabel",
  "field.qualification",
  "field.institution",
  "field.detailsOptional",
  "field.groupName",
  "field.skill",
  "field.languageName",
  "field.level",
  "field.projectName",
  "field.linkOptional",
  "field.descriptionOptional",
  "field.certificationName",
  "field.issuerOptional",
  "field.issuedOptional",
  "field.expiresOptional",
  "field.month",
  "field.year",
  "field.sectionTitle",
  "field.itemTitle",
  "field.subtitleOptional",
  "field.datesOptional",
  "field.studiesHere",
  "field.worksOnIt",
  "field.goesOn",
  "hint.summaryLabel",
  "hint.qualification",
  "hint.groupName",
  "hint.sectionTitle",
  "hint.level",
  "hint.dates",
  "month.none",
  "month.january",
  "month.february",
  "month.march",
  "month.april",
  "month.may",
  "month.june",
  "month.july",
  "month.august",
  "month.september",
  "month.october",
  "month.november",
  "month.december",
  "date.monthYear",
  "date.range",
  "date.present",
  "date.issued",
  "date.validUntil",
  "format.group",
  "format.bold",
  "format.link",
  "format.hint",
  "link.hint",
  "link.set",
  "link.remove",
  "link.back",
  "action.edit",
  "action.moveUp",
  "action.moveDown",
  "action.delete",
  "action.save",
  "action.cancel",
  "action.keep",
  "form.saving",
  "form.deleting",
  "form.finishFirst",
  "form.changedSince",
  "count.roles_one",
  "count.roles_other",
  "count.bullets_one",
  "count.bullets_other",
  "count.skills_one",
  "count.skills_other",
  "count.items_one",
  "count.items_other",
  "delete.jobWithBullets",
  "delete.job",
  "delete.roleWithBullets",
  "delete.role",
  "delete.contact",
  "delete.bullet",
  "delete.confirmJob",
  "delete.confirmRole",
  "delete.confirmContact",
  "delete.confirmBullet",
  "delete.itemWithParts",
  "delete.item",
  "delete.summary",
  "delete.confirmSummary",
  "delete.confirmEducation",
  "delete.confirmSkillGroup",
  "delete.confirmSkill",
  "delete.confirmLanguage",
  "delete.confirmProject",
  "delete.confirmCertification",
  "delete.confirmOwnSection",
  "delete.confirmOwnItem",
  "delete.leavesResumes",
  "conflict.changed",
  "conflict.savedNow",
  "conflict.useSaved",
  "conflict.saveMine",
  "conflict.deleteChanged",
  "conflict.listChanged",
  "gone.item",
  "gone.parent",
  "problem.lastRole",
  "problem.full",
  "fieldError.nameRequired",
  "fieldError.companyRequired",
  "fieldError.titleRequired",
  "fieldError.labelRequired",
  "fieldError.emailRequired",
  "fieldError.phoneRequired",
  "fieldError.linkRequired",
  "fieldError.contactLinkInvalid",
  "fieldError.bulletLinkInvalid",
  "fieldError.bulletRequired",
  "fieldError.bulletTooMixed",
  "fieldError.tooLong",
  "fieldError.character",
  "fieldError.startRequired",
  "fieldError.endRequired",
  "fieldError.yearInvalid",
  "fieldError.endBeforeStart",
  "fieldError.summaryRequired",
  "fieldError.qualificationRequired",
  "fieldError.institutionRequired",
  "fieldError.groupNameRequired",
  "fieldError.skillRequired",
  "fieldError.languageRequired",
  "fieldError.levelRequired",
  "fieldError.projectRequired",
  "fieldError.certificationRequired",
  "fieldError.sectionTitleRequired",
  "fieldError.itemTitleRequired",
  "fieldError.yearMissing",
  "fieldError.endForBox",
  "fieldError.startForBox",
  "fieldError.expiresBeforeIssued",
  "announce.added",
  "announce.saved",
  "announce.deleted",
  "announce.moved",
  "announce.movedBullet",
  "announce.savedTextKept",
  "announce.movedSummary",
];

const headerKeys = [
  "header.signIn",
  "header.signUp",
  "header.library",
  "header.resumes",
  "header.account",
  "header.signOut",
];

const marksWithText = {
  "account:signUp.consent": ["privacy", "terms"],
  "account:signUp.haveAccount": ["link"],
  "account:signIn.noAccount": ["link"],
};

const markPattern = /<\/?([A-Za-z][A-Za-z0-9]*)>/g;

const unsafePattern = /[<>]|\$t\(|\{\{-/;

type Text = readonly [key: string, text: string];

const isGroup = (value: unknown): value is Readonly<Record<string, unknown>> =>
  typeof value === "object" && value !== null;

/**
 * Lists the texts of a namespace, or of a group inside one, by dotted key, in the order of the file.
 *
 * @param value - The namespace or the group; anything else holds no text.
 * @param prefix - The dotted key of the group, with its closing dot.
 * @returns The dotted key and the text of every text below the value.
 */
const textsOf = (value: unknown, prefix = ""): readonly Text[] => {
  if (!isGroup(value)) {
    return [];
  }
  return Object.entries(value).flatMap(([name, child]): readonly Text[] =>
    typeof child === "string" ? [[`${prefix}${name}`, child]] : textsOf(child, `${prefix}${name}.`),
  );
};

const namespacesOf = (language: Language): Readonly<Record<string, unknown>> => resources[language];

const keysOf = (language: Language, namespace: string): readonly string[] =>
  textsOf(namespacesOf(language)[namespace])
    .map(([key]) => key)
    .toSorted();

const marksOf = (text: string): readonly string[] =>
  [...new Set([...text.matchAll(markPattern)].map((match) => match[1] ?? ""))].toSorted();

/**
 * Lists the texts of a language that hold a mark, each with the names of its marks.
 *
 * @param language - The language whose texts are read.
 * @returns The mark names, sorted, by namespace and dotted key; a text with no mark is left out.
 */
const marksByText = (language: Language): Readonly<Record<string, readonly string[]>> =>
  Object.fromEntries(
    Object.entries(namespacesOf(language)).flatMap(([namespace, texts]) =>
      textsOf(texts)
        .map(([key, text]) => [`${namespace}:${key}`, marksOf(text)] as const)
        .filter(([, marks]) => marks.length > 0),
    ),
  );

test("every language has the same link marks in every text", () => {
  const marksByLanguage = languages.map((language) => marksByText(language));

  expect(marksByLanguage).toEqual(languages.map(() => marksWithText));
});

test("the account namespace holds the keys of the plan", () => {
  const keysByLanguage = languages.map((language) => ({
    account: keysOf(language, "account"),
    legal: keysOf(language, "legal"),
  }));

  expect(keysByLanguage).toEqual(
    languages.map(() => ({ account: accountKeys.toSorted(), legal: legalKeys.toSorted() })),
  );
  expect(accountKeys).toHaveLength(85);
  expect(legalKeys).toHaveLength(24);
});

test("the header texts are in the common namespace", () => {
  const headerKeysByLanguage = languages.map((language) =>
    keysOf(language, "common").filter((key) => key.startsWith("header.")),
  );

  expect(headerKeysByLanguage).toEqual(languages.map(() => headerKeys.toSorted()));
});

test("the library namespace holds the keys of the design contract", () => {
  const keysByLanguage = languages.map((language) => keysOf(language, "library"));

  expect(keysByLanguage).toEqual(languages.map(() => libraryKeys.toSorted()));
  expect(libraryKeys).toHaveLength(250);
});

test("no library text holds a tag or asks for another text, so a typed name inside it stays plain text", () => {
  const unsafeKeys = languages.flatMap((language) =>
    textsOf(namespacesOf(language)["library"])
      .filter(([, text]) => unsafePattern.test(text))
      .map(([key]) => `${language}:${key}`),
  );

  expect(unsafeKeys).toEqual([]);
});
