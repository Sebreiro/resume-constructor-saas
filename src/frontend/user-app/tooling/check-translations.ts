import { existsSync, readdirSync, readFileSync } from "node:fs";
import { join, relative, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const appDirectory = fileURLToPath(new URL("..", import.meta.url));

const localesFolder = "src/shared/i18n/locales";
const referenceLanguage = "en";
const referenceName = "English";
const placeholderPattern = /\{\{-?\s*([^\s,}]+)[^}]*\}\}/g;

/**
 * The values of one translation file by dotted key: a nested object is flattened, so `{ "a": { "b": "x" } }` holds
 * the key `a.b`.
 */
type Texts = ReadonlyMap<string, unknown>;

/**
 * The translation files of one language by file path relative to the language folder. A file that cannot be read as
 * an object of texts holds the message that says so.
 */
interface LanguageTexts {
  readonly language: string;
  readonly files: ReadonlyMap<string, Texts | string>;
}

const isObject = (value: unknown): value is Readonly<Record<string, unknown>> =>
  typeof value === "object" && value !== null && !Array.isArray(value);

const flatten = (value: Readonly<Record<string, unknown>>, prefix: string): readonly (readonly [string, unknown])[] =>
  Object.entries(value).flatMap(([name, child]) => {
    const key = `${prefix}${name}`;
    return isObject(child) ? flatten(child, `${key}.`) : [[key, child] as const];
  });

const parseJson = (text: string): unknown => {
  try {
    return JSON.parse(text) as unknown;
  } catch {
    return undefined;
  }
};

const pathOf = (language: string, file: string): string => `${localesFolder}/${language}/${file}`;

const languagesOf = (root: string): readonly string[] => {
  const folder = join(root, localesFolder);
  if (!existsSync(folder)) {
    return [];
  }
  return readdirSync(folder, { withFileTypes: true })
    .filter((entry) => entry.isDirectory())
    .map((entry) => entry.name)
    .toSorted();
};

const filesOf = (root: string, language: string): readonly string[] => {
  const folder = join(root, localesFolder, language);
  return readdirSync(folder, { recursive: true, withFileTypes: true })
    .filter((entry) => entry.isFile() && entry.name.endsWith(".json"))
    .map((entry) => relative(folder, join(entry.parentPath, entry.name)).replaceAll("\\", "/"))
    .toSorted();
};

const readTexts = (root: string, path: string): Texts | string => {
  const value = parseJson(readFileSync(join(root, path), "utf8"));
  if (value === undefined) {
    return `${path}: the file is not valid JSON`;
  }
  if (!isObject(value)) {
    return `${path}: the file does not hold an object of texts`;
  }
  return new Map(flatten(value, ""));
};

const readLanguage = (root: string, language: string): LanguageTexts => ({
  language,
  files: new Map(filesOf(root, language).map((file) => [file, readTexts(root, pathOf(language, file))])),
});

const isEmpty = (text: string): boolean => text.trim().length === 0;

const textProblems = (path: string, texts: Texts): readonly string[] =>
  [...texts].flatMap(([key, value]) => {
    if (typeof value !== "string") {
      return [`${path}: the value of "${key}" is not a text`];
    }
    return isEmpty(value) ? [`${path}: the text of "${key}" is empty`] : [];
  });

const missingKeys = (path: string, texts: Texts, otherPath: string, other: Texts): readonly string[] =>
  [...other.keys()]
    .filter((key) => !texts.has(key))
    .map((key) => `${path}: the key "${key}" is missing; ${otherPath} has it`);

const placeholdersOf = (text: string): string => {
  const names = [...new Set([...text.matchAll(placeholderPattern)].map((match) => match[1] ?? ""))].toSorted();
  return names.length === 0 ? "no placeholder" : `the placeholders ${names.map((name) => `{{${name}}}`).join(", ")}`;
};

const placeholderProblems = (path: string, texts: Texts, reference: Texts): readonly string[] =>
  [...texts].flatMap(([key, value]) => {
    const referenceValue = reference.get(key);
    if (typeof value !== "string" || typeof referenceValue !== "string" || isEmpty(value)) {
      return [];
    }
    const own = placeholdersOf(value);
    const expected = placeholdersOf(referenceValue);
    return own === expected
      ? []
      : [`${path}: the text of "${key}" has ${own}, and the ${referenceName} text has ${expected}`];
  });

const referenceProblems = (reference: LanguageTexts): readonly string[] => {
  if (reference.files.size === 0) {
    return [`${localesFolder}/${reference.language}: the ${referenceName} folder holds no translation file`];
  }
  return [...reference.files].flatMap(([file, texts]) =>
    typeof texts === "string" ? [texts] : textProblems(pathOf(reference.language, file), texts),
  );
};

const fileProblems = (file: string, reference: LanguageTexts, own: LanguageTexts): readonly string[] => {
  const path = pathOf(own.language, file);
  const referencePath = pathOf(reference.language, file);
  const texts = own.files.get(file);
  const referenceTexts = reference.files.get(file);
  if (texts === undefined) {
    return [`${path}: the file is missing; ${referencePath} exists`];
  }
  if (referenceTexts === undefined) {
    return [`${referencePath}: the file is missing; ${path} exists`];
  }
  if (typeof texts === "string") {
    return [texts];
  }
  if (typeof referenceTexts === "string") {
    return textProblems(path, texts);
  }
  return [
    ...textProblems(path, texts),
    ...missingKeys(path, texts, referencePath, referenceTexts),
    ...missingKeys(referencePath, referenceTexts, path, texts),
    ...placeholderProblems(path, texts, referenceTexts),
  ];
};

const languageProblems = (reference: LanguageTexts, own: LanguageTexts): readonly string[] =>
  [...new Set([...reference.files.keys(), ...own.files.keys()])]
    .toSorted()
    .flatMap((file) => fileProblems(file, reference, own));

/**
 * Checks the translation files of an app folder: every `*.json` file under `src/shared/i18n/locales/<language>/`.
 * English (`en`) is the reference. Every other language has the same files and the same keys as English, no text of
 * any language is empty or whitespace only, every value is a text, and a text carries the same `{{name}}`
 * placeholders as the English text of its key. A nested object counts as dotted keys.
 *
 * @param root - The app folder to check.
 * @returns One message per problem, each with the file and the key it is about; or one message when the folder has
 * no language folder or no English folder.
 */
export const checkTranslations = (root: string): readonly string[] => {
  const languages = languagesOf(root);
  if (languages.length === 0) {
    return [`no language folder found in ${localesFolder} under ${root}`];
  }
  if (!languages.includes(referenceLanguage)) {
    return [
      `${localesFolder}/${referenceLanguage}: the ${referenceName} folder is missing; ` +
        "every other language is compared with it",
    ];
  }
  const reference = readLanguage(root, referenceLanguage);
  return [
    ...referenceProblems(reference),
    ...languages
      .filter((language) => language !== referenceLanguage)
      .flatMap((language) => languageProblems(reference, readLanguage(root, language))),
  ];
};

const runCheck = (root: string): number => {
  const problems = checkTranslations(root);
  for (const problem of problems) {
    console.error(problem);
  }
  if (problems.length > 0) {
    console.error(`Translation check failed with ${String(problems.length)} problem(s).`);
    return 1;
  }
  console.log(
    "Translation check passed: every language has the files, the keys and the placeholders of English, " +
      "and no text is empty.",
  );
  return 0;
};

const isEntryPoint = process.argv[1] !== undefined && resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isEntryPoint) {
  process.exitCode = runCheck(resolve(process.argv[2] ?? appDirectory));
}
