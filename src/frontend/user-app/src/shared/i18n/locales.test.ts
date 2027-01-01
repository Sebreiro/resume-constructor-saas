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

const headerKeys = ["header.signIn", "header.signUp", "header.account", "header.signOut"];

const marksWithText = {
  "account:signUp.consent": ["privacy", "terms"],
  "account:signUp.haveAccount": ["link"],
  "account:signIn.noAccount": ["link"],
};

const markPattern = /<\/?([A-Za-z][A-Za-z0-9]*)>/g;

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
