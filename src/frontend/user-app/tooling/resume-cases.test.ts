import { readdirSync, readFileSync } from "node:fs";
import { expect, test } from "vitest";

const appDirectory = new URL("../", import.meta.url);

const testDirectory = new URL("src/shared/resume/", appDirectory);

const idsIn = (text: string, pattern: RegExp): readonly string[] =>
  [...text.matchAll(pattern)].flatMap(([, id]) => (id === undefined ? [] : [id]));

/**
 * Reads the first column of the table of the rules.
 *
 * @returns The ids, in the order of the rows.
 */
const documentedIds = (): readonly string[] =>
  idsIn(readFileSync(new URL("docs/resume-resolver.md", appDirectory), "utf8"), /^\| *(R-\d+) *\|/gm);

/**
 * Reads the beginning of the name of each test of the resolver, also of a name that a table of cases gives.
 *
 * @returns The ids, each as often as a name starts with it.
 */
const testedIds = (): readonly string[] =>
  readdirSync(testDirectory)
    .filter((file) => file.endsWith(".test.ts"))
    .flatMap((file) =>
      idsIn(readFileSync(new URL(file, testDirectory), "utf8"), /(?:\btest\(\s*|\)\(\s*|\bname: )["`](R-\d+)\b/g),
    );

test("every rule of the resolver has a row in its table and a test that names it", () => {
  const documented = documentedIds();
  const tested = testedIds();

  expect(documented).not.toEqual([]);
  expect({
    withoutATest: documented.filter((id) => !tested.includes(id)),
    withoutARow: tested.filter((id) => !documented.includes(id)),
    twiceInTheTable: documented.filter((id, index) => documented.indexOf(id) !== index),
  }).toEqual({ withoutATest: [], withoutARow: [], twiceInTheTable: [] });
});
