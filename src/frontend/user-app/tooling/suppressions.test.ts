import { expect, test } from "vitest";
import { collectSuppressionInput } from "./check-suppressions.ts";
import {
  checkSuppressions,
  filterExempted,
  findSuppressions,
  isScannedPath,
  type SuppressionExemption,
  type SuppressionHit,
} from "./suppressions.ts";

const app = "src/frontend/user-app";
const sourceFile = `${app}/src/features/sample/sample-note.ts`;
const testFile = `${app}/src/features/sample/sample-note.test.ts`;
const styleFile = `${app}/src/features/sample/sample-note.module.css`;
const markdownFile = `${app}/docs/sample-note.md`;
const yamlFile = `${app}/pnpm-workspace.yaml`;
const eslintConfig = `${app}/eslint.config.ts`;
const packageJson = `${app}/package.json`;
const workerFile = `${app}/public-dev/mockServiceWorker.js`;

const workerExemption: SuppressionExemption = { pathGlob: workerFile, text: "/* eslint-disable */" };

const found = (
  path: string,
  lines: readonly string[],
): readonly Pick<SuppressionHit, "line" | "pattern" | "subject">[] =>
  findSuppressions(path, lines.join("\n")).map(({ line, pattern, subject }) => ({ line, pattern, subject }));

const single = (path: string, lines: readonly string[]): Pick<SuppressionHit, "line" | "pattern" | "subject"> => {
  const hits = found(path, lines);
  expect(hits).toHaveLength(1);
  const [hit] = hits;
  if (hit === undefined) {
    throw new Error(`No hit in ${path}`);
  }
  return hit;
};

test("eslint-disable comments in every form are reported with the line as subject", () => {
  expect(single(sourceFile, ["/* eslint-disable */", "export const a = 1;"])).toEqual({
    line: 1,
    pattern: "eslint-disable",
    subject: "/* eslint-disable */",
  });
  expect(
    single(sourceFile, ["export const a = 1;", "// eslint-disable-next-line no-console", "console.log(a);"]),
  ).toEqual({
    line: 2,
    pattern: "eslint-disable",
    subject: "// eslint-disable-next-line no-console",
  });
  expect(single(sourceFile, ["console.log(1); // eslint-disable-line no-console"])).toEqual({
    line: 1,
    pattern: "eslint-disable",
    subject: "console.log(1); // eslint-disable-line no-console",
  });
  expect(single(sourceFile, ["/*", " * eslint-disable no-console", " */"]).pattern).toBe("eslint-disable");
  expect(single(`${app}/src/app/app.tsx`, ["export const A = () => <p>{/* eslint-disable-line */}</p>;"]).pattern).toBe(
    "eslint-disable",
  );
});

test("an inline eslint config comment is reported", () => {
  expect(single(sourceFile, ['/* eslint no-console: "off" */'])).toEqual({
    line: 1,
    pattern: "eslint inline config",
    subject: '/* eslint no-console: "off" */',
  });
  expect(single(sourceFile, ["/* eslint-env node */"]).pattern).toBe("eslint inline config");
});

test("TypeScript suppression comments are reported", () => {
  expect(single(sourceFile, ["// @ts-ignore", "export const a: number = 'x';"])).toEqual({
    line: 1,
    pattern: "@ts-ignore",
    subject: "// @ts-ignore",
  });
  expect(single(sourceFile, ["// @ts-nocheck"]).pattern).toBe("@ts-nocheck");
  expect(single(sourceFile, ["/* @ts-expect-error the next line is wrong */"]).pattern).toBe("@ts-expect-error");
  expect(single(`${app}/tsconfig.app.json`, ["{", "  // @ts-ignore", '  "include": []', "}"]).pattern).toBe(
    "@ts-ignore",
  );
});

test("prettier-ignore comments are reported in TypeScript, CSS, Markdown and YAML", () => {
  expect(single(sourceFile, ["// prettier-ignore", "export const grid = [1,0,", "  0,1];"])).toEqual({
    line: 1,
    pattern: "prettier-ignore",
    subject: "// prettier-ignore",
  });
  expect(single(styleFile, [".grid {", "  /* prettier-ignore */", "  margin: 0  0;", "}"])).toEqual({
    line: 2,
    pattern: "prettier-ignore",
    subject: "/* prettier-ignore */",
  });
  expect(single(markdownFile, ["# Notes", "", "<!-- prettier-ignore-start -->", "| a |"]).pattern).toBe(
    "prettier-ignore",
  );
  expect(single(yamlFile, ["# prettier-ignore", "allowBuilds: {}"]).pattern).toBe("prettier-ignore");
});

test("jscpd ignore markers are reported", () => {
  expect(single(sourceFile, ["// jscpd:ignore-start", "export const a = 1;"])).toEqual({
    line: 1,
    pattern: "jscpd ignore",
    subject: "// jscpd:ignore-start",
  });
  expect(single(sourceFile, ["export const a = 1;", "/* jscpd:ignore-end */"]).pattern).toBe("jscpd ignore");
  expect(single(markdownFile, ["<!-- jscpd:ignore-start -->"]).pattern).toBe("jscpd ignore");
});

test("coverage ignore hints are reported", () => {
  expect(single(sourceFile, ["/* v8 ignore next */", "export const a = 1;"])).toEqual({
    line: 1,
    pattern: "coverage ignore",
    subject: "/* v8 ignore next */",
  });
  expect(single(sourceFile, ["/* v8 ignore start -- @preserve */"]).pattern).toBe("coverage ignore");
  expect(single(sourceFile, ["// c8 ignore next"]).pattern).toBe("coverage ignore");
  expect(single(sourceFile, ["/* istanbul ignore else */"]).pattern).toBe("coverage ignore");
});

/**
 * Asserts that each test line, after a Vitest import, is reported once as a skipped or focused test.
 *
 * @param testLines - The known-bad lines, each with one skip.
 */
const expectEachSkipped = (testLines: readonly string[]): void => {
  for (const testLine of testLines) {
    expect(single(testFile, ['import { test } from "vitest";', testLine]), testLine).toEqual({
      line: 2,
      pattern: "skipped or focused test",
      subject: testLine,
    });
  }
};

test("skipped, focused and expected-failure tests are reported", () => {
  const cases = [
    'test.skip("later", () => {});',
    'it.only("focus", () => {});',
    'describe.skip("group", () => {});',
    'test.todo("later");',
    'test.describe.only("group", () => {});',
    'test.fixme("broken", () => {});',
    'it.skipIf(process.env.CI)("later", () => {});',
    'it.runIf(process.env.CI)("later", () => {});',
    'it.fails("expected to fail", () => {});',
    "test.fail();",
  ];
  expectEachSkipped(cases);
});

test("a skip on an alias of the test API is reported", () => {
  const samples = [
    ['import { test as t } from "vitest";', 't.skip("later", () => {});'],
    ['import * as vitest from "vitest";', 'vitest.test.only("focus", () => {});'],
    ['import { test as base } from "@playwright/test";', "const test = base.extend({}); test.fixme();"],
    ['import { it as check } from "./fixtures.ts";', 'const later = check; later.todo("later");'],
  ];
  for (const [importLine = "", testLine = ""] of samples) {
    expect(single(testFile, [importLine, testLine]), testLine).toEqual({
      line: 2,
      pattern: "skipped or focused test",
      subject: testLine,
    });
  }
});

test("a skip through the test context or Playwright's testInfo is reported", () => {
  const cases = [
    'test("later", (context) => { context.skip(); });',
    'test("broken", async ({ page }, testInfo) => { testInfo.fail(); });',
    "test.beforeEach(async ({ page }, testInfo) => { testInfo.fixme(); });",
    'test("later", ({ skip }) => { skip(); });',
    'test("later", ({ skip: leave }) => { leave(); });',
  ];
  expectEachSkipped(cases);
  expect(
    found(testFile, ['test("runs", async ({ page }, testInfo) => { await page.goto(testInfo.title); });']),
  ).toEqual([]);
});

test("a skip in the options object of a test call is reported", () => {
  expectEachSkipped([
    'test("a", { skip: true }, () => {});',
    'test("b", { only: true }, () => {});',
    'it("c", { todo: true }, () => {});',
    'test("d", { fails: true }, () => {});',
    'describe("e", { "only": true }, () => {});',
    'test.each([1])("f %s", { skip: true }, () => {});',
    'const skip = true; test("g", { skip }, () => {});',
    'const options = { skip: true }; test("h", options, () => {});',
  ]);
  expect(found(testFile, ['test("i", { timeout: 1_000 }, () => {});', "const query = { skip: 0 };"])).toEqual([]);
});

test("a skip destructured from the test API is reported", () => {
  expectEachSkipped([
    'const { skip } = test; skip("a", () => {});',
    'const { only: focus } = it; focus("b", () => {});',
    'const { describe: { skip } } = test; skip("c", () => {});',
  ]);
});

test("a rule turned off or to warn in eslint.config.ts is reported with the rule setting as subject", () => {
  const config = (setting: string): readonly string[] => [
    "export default [",
    "  {",
    "    rules: {",
    `      ${setting},`,
    "    },",
    "  },",
    "];",
  ];
  const settings = [
    '"no-console": "off"',
    '"no-console": "warn"',
    '"no-console": 0',
    '"no-console": 1',
    '"max-len": ["warn", { code: 100 }]',
    '"max-len": [0, { code: 100 }]',
  ];
  for (const setting of settings) {
    expect(single(eslintConfig, config(setting))).toEqual({ line: 4, pattern: "rule off or warn", subject: setting });
  }
  expect(
    single(eslintConfig, ["export default [{ linterOptions: { reportUnusedDisableDirectives: false } }];"]).subject,
  ).toBe("reportUnusedDisableDirectives: false");
});

test("a rule turned off through a type wrapper, a constant or a rules variable is reported", () => {
  const ruleConfig = (setting: string): readonly string[] => [
    "export default [{",
    "  rules: {",
    `    ${setting},`,
    "  },",
    "}];",
  ];
  for (const setting of [
    '"no-console": "off" as const',
    '"no-console": ("warn")',
    '"no-console": "off" satisfies string',
  ]) {
    expect(single(eslintConfig, ruleConfig(setting)), setting).toEqual({
      line: 3,
      pattern: "rule off or warn",
      subject: setting,
    });
  }
  expect(single(eslintConfig, ['const off = "off";', ...ruleConfig('"no-console": off')]).subject).toBe(
    '"no-console": off',
  );
  expect(single(eslintConfig, ['const rules = { "no-console": 0 };', "export default [{ rules }];"]).subject).toBe(
    '"no-console": 0',
  );
  expect(
    single(eslintConfig, ['const base = { "no-console": 1 };', "export default [{ rules: { ...base } }];"]).subject,
  ).toBe('"no-console": 1');
  expect(
    found(eslintConfig, [
      "const limits = { max: 1 };",
      'export default [{ rules: { "max-lines": ["error", limits] } }];',
    ]),
  ).toEqual([]);
});

test("a --max-warnings other than 0 or a failure-ignoring script in package.json is reported", () => {
  const scripts = (script: string): readonly string[] => ["{", '  "scripts": {', `    ${script}`, "  }", "}"];
  expect(single(packageJson, scripts('"lint": "eslint --max-warnings 5 ."'))).toEqual({
    line: 3,
    pattern: "max-warnings",
    subject: '"lint": "eslint --max-warnings 5 ."',
  });
  expect(single(packageJson, scripts('"lint": "eslint --max-warnings=10 ."')).pattern).toBe("max-warnings");
  expect(single(packageJson, scripts('"test": "vitest run || true"'))).toEqual({
    line: 3,
    pattern: "failure-ignoring script",
    subject: '"test": "vitest run || true"',
  });
  expect(single(packageJson, scripts('"test": "vitest run || exit 0"')).pattern).toBe("failure-ignoring script");
  for (const script of [
    '"test": "vitest run || echo skipped"',
    '"test": "vitest run; exit 0"',
    '"test": "vitest run --passWithNoTests"',
    '"test:e2e": "playwright test --pass-with-no-tests"',
  ]) {
    expect(single(packageJson, scripts(script)), script).toEqual({
      line: 3,
      pattern: "failure-ignoring script",
      subject: script,
    });
  }
});

test("text that keeps every rule is not reported", () => {
  expect(
    found(sourceFile, [
      'const note = "// eslint-disable-next-line no-console";',
      "const comment = `/* @ts-ignore */ ${note}`;",
      "const pattern = /eslint-disable|prettier-ignore/;",
      "/** Reports a test.skip call and a v8 ignore hint. */",
      'export const texts = [note, comment, pattern, "test.skip("];',
      "// The line above names eslint-disable without using it.",
    ]),
  ).toEqual([]);
  expect(found(`${app}/src/app/app.tsx`, ["export const A = () => <p>// eslint-disable-line</p>;"])).toEqual([]);
  expect(
    found(eslintConfig, [
      "const isOff = (severity: string): boolean => severity === 'off';",
      'export default [{ linterOptions: { reportUnusedDisableDirectives: "error" }, rules: { a: "error", b: 2 } }];',
    ]),
  ).toEqual([]);
  expect(found(packageJson, ['{ "scripts": { "lint": "eslint --max-warnings 0 .", "a": "x && true" } }'])).toEqual([]);
  expect(found(markdownFile, ["Never write `eslint-disable` or `prettier-ignore` in the code."])).toEqual([]);
});

test("a hit whose path and exact text match an exemption row is accepted", () => {
  const hits = findSuppressions(workerFile, "/* eslint-disable */\nconst a = 1\n");
  const result = filterExempted(hits, [workerExemption]);
  expect(result.unlisted).toEqual([]);
  expect(result.exempted).toEqual(hits);
  expect(hits).toHaveLength(1);
});

test("the exempt text in a file the row's glob does not match is reported", () => {
  const hits = findSuppressions(`${app}/public-dev/other-worker.js`, "/* eslint-disable */\n");
  const result = filterExempted(hits, [workerExemption]);
  expect(result.exempted).toEqual([]);
  expect(result.unlisted).toEqual(hits);
  expect(hits).toHaveLength(1);
});

test("the exempt text with an extra rule on the same line is reported", () => {
  const hits = findSuppressions(workerFile, "/* eslint-disable no-console */\n");
  expect(hits).toHaveLength(1);
  expect(filterExempted(hits, [workerExemption]).unlisted).toEqual(hits);
});

test("an exemption row covers only its own hit, not the rest of the file", () => {
  const hits = findSuppressions(workerFile, "/* eslint-disable */\n// @ts-ignore\nconst a = 1\n");
  const result = filterExempted(hits, [workerExemption]);
  expect(result.exempted.map((hit) => hit.subject)).toEqual(["/* eslint-disable */"]);
  expect(result.unlisted.map((hit) => hit.subject)).toEqual(["// @ts-ignore"]);
});

test("the known-bad proof samples are outside the scan and every other app file is inside it", () => {
  expect(isScannedPath("proofs/lint-error/known-bad/src/save-draft.ts")).toBe(false);
  expect(isScannedPath("proofs/lint-error/clean/src/save-draft.ts")).toBe(true);
  expect(isScannedPath("public-dev/mockServiceWorker.js")).toBe(true);
  expect(isScannedPath("src/api/generated/endpoints/sample/sample.ts")).toBe(true);
});

test("a scan with no exempted hit fails, so the scan cannot pass on empty input", () => {
  expect(checkSuppressions([], [workerExemption]).violations).toEqual([
    "The scan found no exempted suppression, so it read no real file: at least the worker's exempted line is expected.",
  ]);
});

test("an unlisted suppression fails the check with its path, line and subject", () => {
  const result = checkSuppressions(
    [
      { path: workerFile, text: "/* eslint-disable */\n" },
      { path: sourceFile, text: "export const a = 1;\n// @ts-ignore\n" },
    ],
    [workerExemption],
  );
  expect(result.violations).toEqual([`${sourceFile}:2: @ts-ignore: // @ts-ignore`]);
  expect(result.exempted).toHaveLength(1);
});

/**
 * It reads and parses every file of the app, so its time grows with the app and is no sign of a fault. The limit only
 * ends a run that hangs.
 */
test("the real app has an exempted suppression and no unlisted one", { timeout: 60_000 }, () => {
  const input = collectSuppressionInput();
  const result = checkSuppressions(input.files, input.exemptions);
  expect(result.violations).toEqual([]);
  expect(result.exempted.map((hit) => `${hit.path}: ${hit.subject}`)).toContain(`${workerFile}: /* eslint-disable */`);
  expect(input.files.some((file) => file.path.includes("/known-bad/"))).toBe(false);
});
