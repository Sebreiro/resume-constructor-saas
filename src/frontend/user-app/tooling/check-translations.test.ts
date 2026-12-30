import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { afterEach, expect, test } from "vitest";
import { checkTranslations } from "./check-translations.ts";
import { runCommand, type CommandResult } from "./proof-runner.ts";

const appDirectory = fileURLToPath(new URL("..", import.meta.url));
const locales = "src/shared/i18n/locales";
const knownBad = join(appDirectory, "proofs/translations/known-bad");
const clean = join(appDirectory, "proofs/translations/clean");

const temporaryFolders: string[] = [];

const treeOf = (files: Readonly<Record<string, string>>): string => {
  const root = mkdtempSync(join(tmpdir(), "check-translations-"));
  temporaryFolders.push(root);
  for (const [path, text] of Object.entries(files)) {
    const file = join(root, locales, path);
    mkdirSync(dirname(file), { recursive: true });
    writeFileSync(file, text);
  }
  return root;
};

const runScript = (root?: string): CommandResult =>
  runCommand(
    process.execPath,
    [join(appDirectory, "tooling", "check-translations.ts"), ...(root === undefined ? [] : [root])],
    appDirectory,
  );

const outputOf = (result: CommandResult): string => `${result.stdout}\n${result.stderr}`;

afterEach(() => {
  for (const folder of temporaryFolders.splice(0)) {
    rmSync(folder, { recursive: true, force: true });
  }
});

test("a translation file missing in one language is reported with the path of the missing file", () => {
  expect(checkTranslations(knownBad)).toContain(
    `${locales}/es/start.json: the file is missing; ${locales}/en/start.json exists`,
  );

  const extraInSpanish = treeOf({ "en/common.json": '{ "save": "Save" }', "es/extra.json": '{ "open": "Abrir" }' });
  expect(checkTranslations(extraInSpanish)).toEqual([
    `${locales}/es/common.json: the file is missing; ${locales}/en/common.json exists`,
    `${locales}/en/extra.json: the file is missing; ${locales}/es/extra.json exists`,
  ]);
});

test("a key missing in one language is reported with its file and key, in both directions", () => {
  const problems = checkTranslations(knownBad);

  expect(problems).toContain(
    `${locales}/es/common.json: the key "actions.close" is missing; ${locales}/en/common.json has it`,
  );
  expect(problems).toContain(
    `${locales}/en/common.json: the key "actions.open" is missing; ${locales}/es/common.json has it`,
  );
});

test("an empty or whitespace-only text is reported with its file and key", () => {
  const problems = checkTranslations(knownBad);

  expect(problems).toContain(`${locales}/es/common.json: the text of "actions.save" is empty`);
  expect(problems).toContain(`${locales}/es/common.json: the text of "actions.undo" is empty`);

  const emptyInEnglish = treeOf({ "en/common.json": '{ "save": " \\t" }', "es/common.json": '{ "save": "Guardar" }' });
  expect(checkTranslations(emptyInEnglish)).toEqual([`${locales}/en/common.json: the text of "save" is empty`]);
});

test("a text with other placeholders than the English text is reported with its file, its key and both sets", () => {
  expect(checkTranslations(knownBad)).toContain(
    `${locales}/es/common.json: the text of "greeting" has the placeholders {{nombre}}, ` +
      "and the English text has the placeholders {{name}}",
  );

  const droppedPlaceholder = treeOf({
    "en/common.json": '{ "range": "From {{start}} to {{end}}", "total": "{{count}} in total" }',
    "es/common.json": '{ "range": "Hasta {{ end }} desde {{start}}", "total": "En total" }',
  });
  expect(checkTranslations(droppedPlaceholder)).toEqual([
    `${locales}/es/common.json: the text of "total" has no placeholder, ` +
      "and the English text has the placeholders {{count}}",
  ]);
});

test("a folder with no language folder or with no English folder is reported instead of passing", () => {
  const noLocales = join(appDirectory, "proofs/translations");
  expect(checkTranslations(noLocales)).toEqual([`no language folder found in ${locales} under ${noLocales}`]);

  const noEnglish = treeOf({ "es/common.json": '{ "save": "Guardar" }' });
  expect(checkTranslations(noEnglish)).toEqual([
    `${locales}/en: the English folder is missing; every other language is compared with it`,
  ]);

  const emptyEnglish = treeOf({ "en/notes.txt": "no translation file here" });
  expect(checkTranslations(emptyEnglish)).toEqual([`${locales}/en: the English folder holds no translation file`]);
});

test("the known-bad sample gives one message per defect and no other message", () => {
  expect(checkTranslations(knownBad)).toEqual([
    `${locales}/es/common.json: the text of "actions.save" is empty`,
    `${locales}/es/common.json: the text of "actions.undo" is empty`,
    `${locales}/es/common.json: the key "actions.close" is missing; ${locales}/en/common.json has it`,
    `${locales}/en/common.json: the key "actions.open" is missing; ${locales}/es/common.json has it`,
    `${locales}/es/common.json: the text of "greeting" has the placeholders {{nombre}}, ` +
      "and the English text has the placeholders {{name}}",
    `${locales}/es/start.json: the file is missing; ${locales}/en/start.json exists`,
  ]);
});

test("a file that is not a JSON object of texts is reported with its path and compared no further", () => {
  const broken = treeOf({
    "en/common.json": '{ "save": "Save", "steps": ["One"], "count": 3 }',
    "en/start.json": '{ "title": "Start" }',
    "es/common.json": '{ "save": "Guardar"',
    "es/start.json": '["Inicio"]',
  });

  expect(checkTranslations(broken)).toEqual([
    `${locales}/en/common.json: the value of "steps" is not a text`,
    `${locales}/en/common.json: the value of "count" is not a text`,
    `${locales}/es/common.json: the file is not valid JSON`,
    `${locales}/es/start.json: the file does not hold an object of texts`,
  ]);
});

test("the clean sample gives no message", () => {
  expect(checkTranslations(clean)).toEqual([]);
});

test("the real app gives no message", () => {
  expect(checkTranslations(appDirectory)).toEqual([]);
});

test("the script prints every message of the known-bad sample and ends with exit code 1", () => {
  const result = runScript(knownBad);

  expect(result.exitCode).toBe(1);
  for (const problem of checkTranslations(knownBad)) {
    expect(result.stderr).toContain(problem);
  }
  expect(result.stderr).toContain("Translation check failed with 6 problem(s).");
});

test("the script prints the passed line for the real app and ends with exit code 0", () => {
  const result = runScript();

  expect(outputOf(result)).toContain("Translation check passed");
  expect(result.exitCode).toBe(0);
});
