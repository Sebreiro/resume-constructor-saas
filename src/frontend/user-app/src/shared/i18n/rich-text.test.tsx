import type { ReactNode } from "react";
import { beforeEach, expect, expectTypeOf, onTestFinished, test } from "vitest";
import { render } from "vitest-browser-react";
import { I18nProvider } from "./i18n-provider";
import { i18n, initI18n } from "./instance";
import { resources } from "./resources";
import type { Language } from "./resources";
import { RichText, richTextMarks } from "./rich-text";
import type { RichTextKey } from "./rich-text";

const markPattern = /<\/?[A-Za-z][A-Za-z0-9]*>/g;

const email = "ada@example.com";

/**
 * Reads the words a text holds between the two marks of one name.
 *
 * @param text - The text of the translation files, with its marks.
 * @param mark - The name of the mark.
 * @returns The words between the opening and the closing mark; an empty text when the mark is absent.
 */
const wordsOf = (text: string, mark: string): string => text.split(`<${mark}>`)[1]?.split(`</${mark}>`)[0] ?? "";

const withoutMarks = (text: string): string => text.replaceAll(markPattern, "");

/**
 * Renders a text inside one paragraph and the module's provider.
 *
 * @param text - The text component to render.
 * @returns The render result with its locators.
 */
const renderInParagraph = (text: ReactNode) =>
  render(
    <I18nProvider>
      <p>{text}</p>
    </I18nProvider>,
  );

const renderHaveAccount = () =>
  renderInParagraph(<RichText ns="account" i18nKey="signUp.haveAccount" marks={{ link: <a href="/sign-in" /> }} />);

const renderConsent = () =>
  renderInParagraph(
    <RichText
      ns="account"
      i18nKey="signUp.consent"
      marks={{ terms: <a href="/terms" />, privacy: <a href="/privacy" /> }}
    />,
  );

/**
 * Reads the links of a rendered text, in their order on the page.
 *
 * @param container - The element the text is rendered into.
 * @returns The address and the words of each link.
 */
const linksOf = (container: Element) =>
  [...container.querySelectorAll("a")].map((link) => ({ href: link.getAttribute("href"), words: link.textContent }));

/**
 * Lists the two links the consent text of a language must give, in the order of that language's text.
 *
 * @param language - The language of the text.
 * @returns The address and the words of each link, the one whose mark comes first in the text first.
 */
const consentLinksOf = (language: Language) => {
  const text = resources[language].account.signUp.consent;
  return [
    { href: "/terms", mark: "terms" },
    { href: "/privacy", mark: "privacy" },
  ]
    .toSorted((first, second) => text.indexOf(`<${first.mark}>`) - text.indexOf(`<${second.mark}>`))
    .map(({ href, mark }) => ({ href, words: wordsOf(text, mark) }));
};

beforeEach(async () => {
  await initI18n("en");
});

test("a mark becomes the element the caller gave", async () => {
  const text = resources.en.account.signUp.haveAccount;

  const screen = await renderHaveAccount();

  const link = screen.getByRole("link", { name: wordsOf(text, "link") });
  await expect.element(link).toHaveAttribute("href", "/sign-in");
  const paragraph = screen.container.querySelector("p");
  expect(paragraph?.textContent).toBe(withoutMarks(text));
  expect([...(paragraph?.children ?? [])]).toEqual([link.element()]);
  expect(link.element().textContent).toBe(wordsOf(text, "link"));
});

test("two marks of one text become two elements, in the order of the language", async () => {
  const screen = await renderConsent();
  await expect.element(screen.getByText(withoutMarks(resources.en.account.signUp.consent))).toBeVisible();
  const englishLinks = linksOf(screen.container);

  await initI18n("es");
  await expect.element(screen.getByText(withoutMarks(resources.es.account.signUp.consent))).toBeVisible();

  expect(englishLinks).toEqual(consentLinksOf("en"));
  expect(linksOf(screen.container)).toEqual(consentLinksOf("es"));
});

test("a placeholder beside marks is filled", async () => {
  const text = resources.en.account.inbox.verifyText;

  const screen = await renderInParagraph(
    <RichText ns="account" i18nKey="inbox.verifyText" marks={{}} values={{ email }} />,
  );

  await expect.element(screen.getByText(text.replace("{{email}}", email))).toBeVisible();
});

test("the text follows a change of language", async () => {
  const screen = await renderHaveAccount();
  await expect.element(screen.getByText(withoutMarks(resources.en.account.signUp.haveAccount))).toBeVisible();

  await initI18n("es");

  const text = resources.es.account.signUp.haveAccount;
  await expect.element(screen.getByText(withoutMarks(text))).toBeVisible();
  await expect.element(screen.getByRole("link", { name: wordsOf(text, "link") })).toBeVisible();
});

test("a value put into a text is shown as text, never as a mark", async () => {
  const value = `<link>${email}</link>`;

  const screen = await renderInParagraph(
    <RichText
      ns="account"
      i18nKey="inbox.verifyText"
      marks={{ link: <a href="/other" /> }}
      values={{ email: value }}
    />,
  );

  const shown = resources.en.account.inbox.verifyText.replace("{{email}}", value);
  await expect.element(screen.getByText(shown)).toBeVisible();
  expect(screen.container.querySelector("a")).toBeNull();
});

test("markup of a text that is not a mark the caller named stays text", async () => {
  const text = resources.en.account.signIn.noAccount;
  const withMarkup = `<strong>${text}</strong><br/><privacy>${email}</privacy>`;
  i18n.addResource("en", "account", "signIn.noAccount", withMarkup);
  onTestFinished(() => {
    i18n.addResource("en", "account", "signIn.noAccount", text);
  });

  const screen = await renderInParagraph(
    <RichText ns="account" i18nKey="signIn.noAccount" marks={{ link: <a href="/sign-up" /> }} />,
  );

  await expect.element(screen.getByRole("link", { name: wordsOf(text, "link") })).toBeVisible();
  const paragraph = screen.container.querySelector("p");
  expect(paragraph?.textContent).toBe(withMarkup.replaceAll(/<\/?link>/g, ""));
  expect(paragraph?.querySelectorAll("*")).toHaveLength(1);
});

test("a text that is asked for with no mark names keeps its marks", () => {
  const text = resources.en.account.signUp.haveAccount;

  expect(richTextMarks.process(text, "signUp.haveAccount", {}, undefined)).toBe(text);
});

test("a key that is not in the namespace fails the type check", () => {
  expectTypeOf<"signUp.consent">().toExtend<RichTextKey<"account">>();
  expectTypeOf<"signUp.nothing">().not.toExtend<RichTextKey<"account">>();
  expectTypeOf<"signUp.consent">().not.toExtend<RichTextKey<"legal">>();
});
