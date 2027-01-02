import { expect, onTestFinished, test, vi } from "vitest";
import { page } from "vitest/browser";
import { render, renderHook } from "vitest-browser-react";
import { I18nProvider, languages, setLanguage, useTranslation } from "@/shared/i18n";
import { documentVersions } from "@/shared/legal";
import { DocumentScreen } from "./document-screen";
import { PrivacyScreen } from "./privacy-screen";
import { TermsScreen } from "./terms-screen";

/**
 * The two documents: the name its keys start with, its screen, and the version name the app holds for it.
 */
const documentCases = [
  { name: "terms", Screen: TermsScreen, version: documentVersions.terms },
  { name: "privacy", Screen: PrivacyScreen, version: documentVersions.privacy },
] as const;

type DocumentCase = (typeof documentCases)[number];

const [termsCase, privacyCase] = documentCases;

const sectionNumbers = ["1", "2", "3", "4", "5"] as const;

/**
 * What the privacy policy says about a Google account: the words that state each fact in each language. They are
 * the core of a fact and not a whole paragraph, so the rest of a paragraph can change without this list.
 */
const googleFacts = [
  {
    fact: "the product stores the identifier of the connected Google account",
    en: "the identifier of your connected Google account",
    es: "el identificador de tu cuenta de Google conectada",
  },
  {
    fact: "a sign-in with Google sets two short-lived cookies",
    en: "two more cookies, which last a few minutes",
    es: "dos cookies más, que duran unos minutos",
  },
  {
    fact: "the product exchanges sign-in data with Google",
    en: "Google tells us the identifier of your Google account",
    es: "Google nos dice el identificador de tu cuenta de Google",
  },
] as const;

/**
 * What the privacy policy says about the library and the resumes of a person, in the same form as {@link googleFacts}.
 */
const libraryFacts = [
  {
    fact: "the product stores the name, the location, the contacts and the work history of a person",
    en: "your name, your location, your contacts, your work history,",
    es: "tu nombre, tu ubicación, tus contactos, tu historial laboral,",
  },
  { fact: "the product stores the summaries of a person", en: "your summaries,", es: "tus resúmenes," },
  { fact: "the product stores the education of a person", en: "your education,", es: "tu formación," },
  { fact: "the product stores the skills of a person", en: "your skills,", es: "tus habilidades," },
  {
    fact: "the product stores the languages a person speaks",
    en: "the languages you speak,",
    es: "los idiomas que hablas,",
  },
  { fact: "the product stores the projects of a person", en: "your projects,", es: "tus proyectos," },
  {
    fact: "the product stores the certifications of a person",
    en: "your certifications and",
    es: "tus certificaciones y",
  },
  {
    fact: "the product stores the sections a person makes",
    en: "the sections you make yourself.",
    es: "las secciones que creas.",
  },
  {
    fact: "the product stores the resumes of a person: their names, their items and the order",
    en: "We also store your resumes: their names, which items of your library each one shows or leaves out, and their",
    es: "También guardamos tus currículums: sus nombres, qué elementos de tu biblioteca muestra o deja fuera cada uno,",
  },
  {
    fact: "earlier wordings and deleted items stay stored",
    en: "Earlier wordings and deleted items stay stored",
    es: "Los textos anteriores y los elementos eliminados se conservan",
  },
  {
    fact: "the history of the changes is kept until the account is deleted",
    en: "as the history of your changes until your account is deleted",
    es: "como historial de tus cambios hasta que se elimine tu cuenta",
  },
  {
    fact: "the product keeps the library and the resumes built from it",
    en: "to keep your library and the resumes you build from it, and",
    es: "para conservar tu biblioteca y los currículums que creas a partir de ella, y",
  },
] as const;

/**
 * The version name of the privacy policy that states the facts of {@link googleFacts} and {@link libraryFacts}.
 */
const privacyVersion = "2027-01-draft-3";

/**
 * The words for encryption in both languages. The product does not encrypt what it stores, so the policy uses none.
 */
const encryptionWords = /encrypt|encript|cifrad/i;

/**
 * A word with no place to break, longer than a narrow window is wide.
 */
const longWord = "W".repeat(120);

const columnWidth = 560;

const narrowWidth = 320;

const white = "rgb(255, 255, 255)";
const line = "rgb(225, 228, 233)";
const muted = "rgb(85, 93, 104)";
const bright = "rgb(15, 20, 25)";

/**
 * Reads the texts of the documents through the hook the screens read them with, so a test copies no sentence of
 * the translation files.
 *
 * @returns The holder of the hook's answer: `current.t` is the translation function of the active language.
 */
const readLegalTexts = async () => {
  const { result } = await renderHook(() => useTranslation("legal"), { wrapper: I18nProvider });
  return result;
};

/**
 * Renders the page of a document inside the translation provider, with no query client and no router.
 *
 * @param documentCase - The document.
 * @returns The render result and the holder of the texts.
 */
const renderDocument = async ({ Screen }: DocumentCase) => {
  const texts = await readLegalTexts();
  const screen = await render(
    <I18nProvider>
      <Screen />
    </I18nProvider>,
  );
  return { screen, texts };
};

type Screen = Awaited<ReturnType<typeof renderDocument>>["screen"];

/**
 * Finds the parts of a rendered document page, and fails when the page has not exactly one title.
 *
 * @param screen - The render result.
 * @returns The column, the title, the draft notes, the headings of the sections and every paragraph.
 */
const partsOf = (screen: Screen) => {
  const titles = screen.getByRole("heading", { level: 1 }).elements();
  expect(titles).toHaveLength(1);
  const [title = screen.container] = titles;
  return {
    column: screen.container.querySelector("section") ?? screen.container,
    title,
    notes: screen.getByRole("note").elements(),
    headings: screen.getByRole("heading", { level: 2 }).elements(),
    paragraphs: [...screen.container.querySelectorAll("p")],
  };
};

const boxOf = (element: Element | undefined): DOMRect => (element ?? document.body).getBoundingClientRect();

const gapBetween = (upper: Element | undefined, lower: Element | undefined): number =>
  boxOf(lower).top - boxOf(upper).bottom;

const expectTitleNoteAndVersion = async (documentCase: DocumentCase): Promise<void> => {
  const { screen, texts } = await renderDocument(documentCase);
  const { t } = texts.current;
  const { title, notes } = partsOf(screen);
  const versionLine = t("version", { version: documentCase.version });

  expect(title.textContent).toBe(t(`${documentCase.name}.title`));
  expect(notes.map((note) => note.textContent)).toEqual([t("draftNote")]);
  expect(documentCase.version).toMatch(/\S/);
  expect(versionLine).toContain(documentCase.version);
  await expect.element(screen.getByText(versionLine, { exact: true })).toBeVisible();
};

test("the terms page shows its title, the draft note and its version", async () => {
  await expectTitleNoteAndVersion(termsCase);
});

test("the privacy page shows its title, the draft note and its version", async () => {
  await expectTitleNoteAndVersion(privacyCase);
});

/**
 * Opens the privacy page and expects each fact in exactly one paragraph, in every language.
 *
 * @param facts - The facts, each with its words in each language.
 */
const expectPrivacyFacts = async (facts: typeof googleFacts | typeof libraryFacts): Promise<void> => {
  const { screen, texts } = await renderDocument(privacyCase);

  for (const language of languages) {
    await setLanguage(language);
    const title = texts.current.t("privacy.title");
    await expect.element(screen.getByRole("heading", { level: 1, name: title, exact: true })).toBeVisible();

    const paragraphs = partsOf(screen).paragraphs.map((paragraph) => paragraph.textContent);
    for (const stated of facts) {
      expect(
        paragraphs.filter((paragraph) => paragraph.includes(stated[language])),
        `${language}: ${stated.fact}`,
      ).toHaveLength(1);
    }
    expect(paragraphs.filter((paragraph) => encryptionWords.test(paragraph))).toEqual([]);
  }
};

test("the privacy page says what the product does with a Google account, in both languages", async () => {
  await expectPrivacyFacts(googleFacts);
});

test("the privacy policy states each fact about the library and the resumes in both languages", async () => {
  await expectPrivacyFacts(libraryFacts);
});

test("the privacy policy shows its version", async () => {
  const { screen, texts } = await renderDocument(privacyCase);

  for (const language of languages) {
    await setLanguage(language);
    const versionLine = texts.current.t("version", { version: privacyVersion });
    await expect.element(screen.getByText(versionLine, { exact: true })).toBeVisible();
  }
});

test("a document page has five sections", async () => {
  for (const documentCase of documentCases) {
    const { screen, texts } = await renderDocument(documentCase);
    const { t } = texts.current;
    const { headings } = partsOf(screen);

    expect(headings.map((heading) => heading.textContent)).toEqual(
      sectionNumbers.map((number) => t(`${documentCase.name}.s${number}Heading`)),
    );
    expect(
      headings.map((heading) => [heading.nextElementSibling?.tagName, heading.nextElementSibling?.textContent]),
    ).toEqual(sectionNumbers.map((number) => ["P", t(`${documentCase.name}.s${number}Text`)]));
    await screen.unmount();
  }
});

test("a document page follows the language", async () => {
  const { screen, texts } = await renderDocument(termsCase);
  const englishTitle = texts.current.t("terms.title");
  await expect.element(screen.getByRole("heading", { level: 1, name: englishTitle, exact: true })).toBeVisible();

  await setLanguage("es");

  const spanishTitle = texts.current.t("terms.title");
  expect(spanishTitle).not.toBe(englishTitle);
  await expect.element(screen.getByRole("heading", { level: 1, name: spanishTitle, exact: true })).toBeVisible();
  await expect.element(screen.getByRole("note")).toHaveTextContent(texts.current.t("draftNote"));
});

test("a document page makes no request", async () => {
  const fetchSpy = vi.spyOn(window, "fetch");
  onTestFinished(() => {
    fetchSpy.mockRestore();
  });

  for (const documentCase of documentCases) {
    const { screen } = await renderDocument(documentCase);
    const { headings } = partsOf(screen);

    expect(headings).toHaveLength(sectionNumbers.length);
    await screen.unmount();
  }

  expect(fetchSpy).not.toHaveBeenCalled();
});

test("a long document text wraps and is not cut", async () => {
  onTestFinished(() => page.viewport(414, 896));
  await page.viewport(narrowWidth, 700);
  const screen = await render(
    <I18nProvider>
      <DocumentScreen
        title={longWord}
        draftNote={longWord}
        version={longWord}
        sections={[{ heading: longWord, text: longWord }]}
      />
    </I18nProvider>,
  );
  const { title, notes, headings, paragraphs } = partsOf(screen);
  const parts = [...new Set([title, ...notes, ...headings, ...paragraphs])];

  expect(parts).toHaveLength(5);
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(narrowWidth);
  for (const part of parts) {
    const oneLine = Number.parseFloat(getComputedStyle(part).lineHeight);

    expect(boxOf(part).right).toBeLessThanOrEqual(narrowWidth);
    expect(part.scrollWidth).toBeLessThanOrEqual(part.clientWidth);
    expect(part.clientHeight).toBeGreaterThan(2 * oneLine);
    expect(getComputedStyle(part).overflow).toBe("visible");
  }
});

test("a document page has no horizontal scroll bar at 320 px and is 560 px wide in a wide window", async () => {
  onTestFinished(() => page.viewport(414, 896));

  for (const documentCase of documentCases) {
    const { screen, texts } = await renderDocument(documentCase);
    for (const language of languages) {
      await setLanguage(language);
      const title = texts.current.t(`${documentCase.name}.title`);
      await expect.element(screen.getByRole("heading", { level: 1, name: title, exact: true })).toBeVisible();
      await page.viewport(narrowWidth, 700);
      const { column, paragraphs } = partsOf(screen);

      expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(narrowWidth);
      expect(paragraphs.every((paragraph) => boxOf(paragraph).right <= narrowWidth)).toBe(true);
      await page.viewport(1280, 900);
      expect(boxOf(column).width).toBe(columnWidth);
      expect(paragraphs.every((paragraph) => boxOf(paragraph).right <= boxOf(column).right)).toBe(true);
    }
    await screen.unmount();
  }
});

test("a document page keeps the looks and the gaps of the contract", async () => {
  const { screen, texts } = await renderDocument(termsCase);
  const { title, notes, headings } = partsOf(screen);
  const [note] = notes;
  const [firstHeading, secondHeading] = headings;
  const firstText = firstHeading?.nextElementSibling ?? undefined;
  const versionLine = screen
    .getByText(texts.current.t("version", { version: termsCase.version }), { exact: true })
    .element();
  const noteLook = getComputedStyle(note ?? title);
  const versionLook = getComputedStyle(versionLine);
  const headingLook = getComputedStyle(firstHeading ?? title);

  expect([noteLook.backgroundColor, noteLook.borderRadius, noteLook.padding]).toEqual([white, "6px", "16px"]);
  expect([noteLook.borderTopWidth, noteLook.borderTopStyle, noteLook.borderTopColor]).toEqual(["1px", "solid", line]);
  expect([versionLook.fontSize, versionLook.fontWeight, versionLook.color]).toEqual(["13px", "400", muted]);
  expect([headingLook.fontSize, headingLook.fontWeight, headingLook.color]).toEqual(["15px", "700", bright]);
  expect(gapBetween(title, note)).toBeCloseTo(16, 1);
  expect(gapBetween(note, versionLine)).toBeCloseTo(8, 1);
  expect(gapBetween(versionLine, firstHeading)).toBeCloseTo(24, 1);
  expect(gapBetween(firstHeading, firstText)).toBeCloseTo(8, 1);
  expect(gapBetween(firstText, secondHeading)).toBeCloseTo(24, 1);
});
