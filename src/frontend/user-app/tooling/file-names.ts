import { globToRegExp } from "./rule-matrix.ts";

/**
 * An exemption row of the rule matrix: a repository-relative path glob and the exact file name it allows.
 */
export interface FileNameExemption {
  readonly pathGlob: string;
  readonly text: string;
}

/**
 * What the file-name check reads: the app's folder relative to the repository root, the tracked files of the app
 * relative to the app folder, the files among them that ESLint lints with the check-file rules, and the exemption
 * rows of the kebab-case rule.
 */
export interface FileNameInput {
  readonly appPath: string;
  readonly paths: readonly string[];
  readonly lintedPaths: ReadonlySet<string>;
  readonly exemptions: readonly FileNameExemption[];
}

/**
 * The matrix row of the rule "File and folder names are kebab-case"; its exemption rows list the allowed names.
 */
export const fileNamesRuleId = "F-23";

/**
 * The folders the check skips, relative to the app: the known-bad proof samples break the rule on purpose.
 */
const knownBadSamples = "proofs/**/known-bad/**";
const knownBadPattern = globToRegExp(knownBadSamples);

const kebabCaseWord = /^[a-z0-9]+(?:-[a-z0-9]+)*$/;

/**
 * Tells whether a file name is kebab-case: lower-case letters and digits in words joined by `-`, with any number of
 * leading dots and of dot-separated extensions, each kebab-case too (`sample.module.css`, `.node-version`).
 *
 * @param name - The file name without its folder.
 * @returns `true` when the name is kebab-case.
 */
export const isKebabCaseFileName = (name: string): boolean =>
  name
    .replace(/^\.+/, "")
    .split(".")
    .every((part) => kebabCaseWord.test(part));

/**
 * Tells whether a folder name is kebab-case, a leading dot allowed.
 *
 * @param name - The folder name.
 * @returns `true` when the name is kebab-case.
 */
export const isKebabCaseFolderName = (name: string): boolean => kebabCaseWord.test(name.replace(/^\./, ""));

const fileName = (path: string): string => path.slice(path.lastIndexOf("/") + 1);

const folderProblems = (paths: readonly string[]): readonly string[] => {
  const folders = new Set(
    paths.flatMap((path) => {
      const segments = path.split("/").slice(0, -1);
      return segments.map((_, index) => segments.slice(0, index + 1).join("/"));
    }),
  );
  return [...folders]
    .filter((folder) => !isKebabCaseFolderName(fileName(folder)))
    .map((folder) => `${folder}/: the folder "${fileName(folder)}" is not kebab-case`);
};

/**
 * Checks the names of the tracked files that ESLint does not lint, and of their folders: every name is kebab-case
 * unless an exemption row of the kebab-case rule names the file by path glob and exact file name. The TypeScript
 * files that ESLint lints are left to the check-file rules, and the known-bad proof samples are skipped.
 *
 * @param input - The tracked files, the linted files and the exemption rows.
 * @returns One message per file or folder whose name is not kebab-case, files first, each folder once.
 */
export const findFileNameProblems = (input: FileNameInput): readonly string[] => {
  const exemptions = input.exemptions.map((row) => ({ glob: globToRegExp(row.pathGlob), text: row.text }));
  const isExempt = (path: string): boolean =>
    exemptions.some((row) => row.glob.test(`${input.appPath}/${path}`) && row.text === fileName(path));
  const checked = input.paths.filter((path) => !knownBadPattern.test(path) && !input.lintedPaths.has(path));
  const fileProblems = checked
    .filter((path) => !isKebabCaseFileName(fileName(path)) && !isExempt(path))
    .map((path) => `${path}: the file name "${fileName(path)}" is not kebab-case`);
  return [...fileProblems, ...folderProblems(checked)];
};
