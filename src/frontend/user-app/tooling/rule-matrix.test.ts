import { expect, test } from "vitest";
import { collectRuleMatrixInput } from "./check-rule-matrix.ts";
import { checkRuleMatrix, type RuleMatrixInput } from "./rule-matrix.ts";

const appPath = "src/frontend/user-app";

interface RuleRow {
  readonly id: string;
  readonly rule: string;
  readonly mechanism: string;
  readonly scope: string;
  readonly proof: string;
  readonly level: string;
}

interface ExemptionRow {
  readonly id: string;
  readonly glob: string;
  readonly text: string;
  readonly reason: string;
  readonly ruleId: string;
}

const goodRow: RuleRow = {
  id: '<a id="f-01"></a>F-01',
  rule: "[Every rule has a row](rules.md#every-rule-has-a-row)",
  mechanism: "`pnpm run check:matrix`",
  scope: "`docs/rules.md` and `docs/rule-matrix.md`",
  proof:
    "`tooling/sample.test.ts::sample proof passes`<br>" +
    "`ResumeConstructor.Core.ArchitectureTests.Sample.SampleTests.Sample_Rule_IsReported`",
  level: "Node check, .NET test",
};

const goodExemption: ExemptionRow = {
  id: '<a id="fx-01"></a>FX-01',
  glob: "`src/frontend/user-app/src/**/*.ts`",
  text: "`the exact text`",
  reason: "A reason",
  ruleId: "[F-01](#f-01)",
};

const goodRules = [
  "# Frontend code rules",
  "",
  "## Rule matrix",
  "",
  "### Every rule has a row",
  "",
  "Enforcement: [F-01](rule-matrix.md#f-01)",
  "",
  "Each rule has a row.",
  "",
].join("\n");

const goodReadme = "# Docs\n\n## Decision records\n\n- [0001 Stack](decisions/0001-stack.md): the stack.\n";

const goodRecord = [
  "# 0001 Stack",
  "",
  "Status: Accepted",
  "",
  "## Context",
  "",
  "Why.",
  "",
  "## Decision",
  "",
  "What.",
  "",
  "## Consequences",
  "",
  "Then.",
  "",
].join("\n");

const goodFiles = new Map<string, string>([
  [`${appPath}/tooling/sample.test.ts`, 'test("sample proof passes", () => {});\n'],
  [
    "src/backend/resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/Sample/SampleTests.cs",
    [
      "namespace ResumeConstructor.Core.ArchitectureTests.Sample;",
      "",
      "public sealed class SampleTests",
      "{",
      "    [Fact]",
      "    public void Sample_Rule_IsReported()",
      "    {",
      "    }",
      "}",
      "",
    ].join("\n"),
  ],
  [`${appPath}/src/feature/a.ts`, "export const a = 1; // the exact text\n"],
]);

const ruleLine = (row: RuleRow): string =>
  `| ${row.id} | ${row.rule} | ${row.mechanism} | ${row.scope} | ${row.proof} | ${row.level} |`;

const exemptionLine = (row: ExemptionRow): string =>
  `| ${row.id} | ${row.glob} | ${row.text} | ${row.reason} | ${row.ruleId} |`;

const matrixOf = (rows: readonly RuleRow[], exemptions: readonly ExemptionRow[]): string =>
  [
    "# Frontend rule matrix",
    "",
    "## Rules",
    "",
    "| ID | Rule | Mechanism | Scope and exemptions | Proof | Level |",
    "| -- | ---- | --------- | -------------------- | ----- | ----- |",
    ...rows.map(ruleLine),
    "",
    "## Exemptions",
    "",
    "| ID | Path glob | Exact text | Reason | Rule ID |",
    "| -- | --------- | ---------- | ------ | ------- |",
    ...exemptions.map(exemptionLine),
    "",
  ].join("\n");

const inputWith = (
  overrides: Partial<RuleMatrixInput> = {},
  files: Map<string, string> = goodFiles,
): RuleMatrixInput => ({
  appPath,
  rulesText: goodRules,
  matrixText: matrixOf([goodRow], [goodExemption]),
  readmeText: goodReadme,
  decisionRecords: [{ name: "0001-stack.md", text: goodRecord }],
  trackedFiles: [...files.keys()],
  readTrackedFile: (path: string): string => files.get(path) ?? "",
  ...overrides,
});

const withRow = (row: Partial<RuleRow>): RuleMatrixInput =>
  inputWith({ matrixText: matrixOf([{ ...goodRow, ...row }], [goodExemption]) });

const withExemption = (row: Partial<ExemptionRow>): RuleMatrixInput =>
  inputWith({ matrixText: matrixOf([goodRow], [{ ...goodExemption, ...row }]) });

test("complete synthetic docs pass", () => {
  expect(checkRuleMatrix(inputWith())).toEqual([]);
});

test("the real rules doc and matrix pass", () => {
  expect(checkRuleMatrix(collectRuleMatrixInput())).toEqual([]);
});

test("rule heading without an Enforcement line is reported", () => {
  const rules = goodRules.replace("Enforcement: [F-01](rule-matrix.md#f-01)", "No link here.");

  expect(checkRuleMatrix(inputWith({ rulesText: rules }))).toContain(
    'rules.md: "### Every rule has a row" has no Enforcement line',
  );
});

test("rule without a matrix row is reported", () => {
  const rules = `${goodRules}\n### A second rule\n\nEnforcement: [F-02](rule-matrix.md#f-02)\n`;

  expect(checkRuleMatrix(inputWith({ rulesText: rules }))).toContain(
    'rules.md: "### A second rule" links to F-02, which has no matrix row',
  );
});

test("row whose rule link points at no heading is reported", () => {
  const violations = checkRuleMatrix(withRow({ rule: "[Gone](rules.md#gone)" }));

  expect(violations).toContain("F-01: the rule link rules.md#gone points at no rule heading");
});

test("row whose heading does not link back is reported", () => {
  const rules = `${goodRules}\n### A second rule\n\nEnforcement: [F-01](rule-matrix.md#f-01)\n`;
  const second: RuleRow = { ...goodRow, id: '<a id="f-02"></a>F-02', rule: "[A second rule](rules.md#a-second-rule)" };
  const input = inputWith({ rulesText: rules, matrixText: matrixOf([goodRow, second], []) });

  expect(checkRuleMatrix(input)).toContain('F-02: the heading "### A second rule" does not link back to F-02');
});

test("row with an empty mechanism or scope is reported", () => {
  const violations = checkRuleMatrix(withRow({ mechanism: " ", scope: "" }));

  expect(violations).toEqual(
    expect.arrayContaining(["F-01: the mechanism cell is empty", "F-01: the scope cell is empty"]),
  );
});

test("row without a proof is reported", () => {
  expect(checkRuleMatrix(withRow({ proof: "none yet" }))).toContain("F-01: the proof cell names no proof");
});

test("row with an unknown level is reported", () => {
  expect(checkRuleMatrix(withRow({ level: "Node check, Jest" }))).toContain('F-01: unknown level "Jest"');
});

test("row with a malformed ID or anchor is reported", () => {
  const violations = checkRuleMatrix(
    inputWith({
      matrixText: matrixOf(
        [
          { ...goodRow, id: '<a id="f-1"></a>F-01' },
          { ...goodRow, id: "F1" },
        ],
        [],
      ),
    }),
  );

  expect(violations).toEqual(
    expect.arrayContaining(['F-01: the ID cell needs the anchor <a id="f-01"></a>', '"F1" is not an F-NN row ID']),
  );
});

test("tooling proof in an untracked file is reported", () => {
  const violations = checkRuleMatrix(withRow({ proof: "`tooling/missing.test.ts::sample proof passes`" }));

  expect(violations).toContain(`F-01: the proof file ${appPath}/tooling/missing.test.ts is not tracked`);
});

test("tooling proof with no test of that exact title is reported", () => {
  const violations = checkRuleMatrix(withRow({ proof: "`tooling/sample.test.ts::sample proof fails`" }));

  expect(violations).toContain('F-01: tooling/sample.test.ts has no test titled "sample proof fails"');
});

test("e2e spec proof with its exact title passes", () => {
  const files = new Map([
    ...goodFiles,
    [`${appPath}/e2e/sample.spec.ts`, 'test("sample spec passes", async () => {});\n'],
  ]);
  const violations = checkRuleMatrix(
    inputWith(
      { matrixText: matrixOf([{ ...goodRow, proof: "`e2e/sample.spec.ts::sample spec passes`" }], [goodExemption]) },
      files,
    ),
  );

  expect(violations).toEqual([]);
});

test("component test proof with its exact title passes", () => {
  const files = new Map([
    ...goodFiles,
    [`${appPath}/src/shared/sample.test.tsx`, 'test("sample component test passes", async () => {});\n'],
  ]);
  const violations = checkRuleMatrix(
    inputWith(
      {
        matrixText: matrixOf(
          [{ ...goodRow, proof: "`src/shared/sample.test.tsx::sample component test passes`" }],
          [goodExemption],
        ),
      },
      files,
    ),
  );

  expect(violations).toEqual([]);
});

test("e2e spec proof with no test of that exact title is reported", () => {
  const files = new Map([
    ...goodFiles,
    [`${appPath}/e2e/sample.spec.ts`, 'test("sample spec passes", async () => {});\n'],
  ]);
  const violations = checkRuleMatrix(
    inputWith(
      { matrixText: matrixOf([{ ...goodRow, proof: "`e2e/sample.spec.ts::sample spec fails`" }], [goodExemption]) },
      files,
    ),
  );

  expect(violations).toContain('F-01: e2e/sample.spec.ts has no test titled "sample spec fails"');
});

test("proof in an unknown form is reported", () => {
  const violations = checkRuleMatrix(withRow({ proof: "`sample proof passes`" }));

  expect(violations).toContain(
    'F-01: "sample proof passes" is neither a tooling test, an e2e test nor a .NET test name',
  );
});

test(".NET proof that no tracked backend file declares is reported", () => {
  const missingMethod = "ResumeConstructor.Core.ArchitectureTests.Sample.SampleTests.Sample_Other_IsReported";
  const missingClass = "ResumeConstructor.Core.ArchitectureTests.Sample.OtherTests.Sample_Rule_IsReported";
  const violations = checkRuleMatrix(withRow({ proof: `\`${missingMethod}\`<br>\`${missingClass}\`` }));

  expect(violations).toEqual(
    expect.arrayContaining([
      `F-01: no tracked .cs file under src/backend/ declares ${missingMethod}`,
      `F-01: no tracked .cs file under src/backend/ declares ${missingClass}`,
    ]),
  );
});

test("exemption whose glob matches no tracked file is reported", () => {
  const violations = checkRuleMatrix(withExemption({ glob: "`src/frontend/user-app/lib/**/*.ts`" }));

  expect(violations).toContain("FX-01: the path glob src/frontend/user-app/lib/**/*.ts matches no tracked file");
});

test("exemption whose exact text is in no matched file is reported", () => {
  const violations = checkRuleMatrix(withExemption({ text: "`other text`" }));

  expect(violations).toContain(
    'FX-01: the text "other text" is in none of the files src/frontend/user-app/src/**/*.ts matches',
  );
});

test("exemption with a documented scope needs only a glob match", () => {
  const violations = checkRuleMatrix(
    withExemption({ text: "`generated files`", reason: "Documented scope: the generated client" }),
  );

  expect(violations).toEqual([]);
});

test("exemption naming a rule without a row is reported", () => {
  const violations = checkRuleMatrix(withExemption({ ruleId: "[F-09](#f-09)" }));

  expect(violations).toContain('FX-01: names rule "F-09", which has no row');
});

test("decision record without a Status line or a required heading is reported", () => {
  const record = goodRecord.replace("Status: Accepted", "Accepted").replace("## Decision", "## Choice");
  const violations = checkRuleMatrix(inputWith({ decisionRecords: [{ name: "0001-stack.md", text: record }] }));

  expect(violations).toEqual(
    expect.arrayContaining([
      "decisions/0001-stack.md: no Status line",
      'decisions/0001-stack.md: no "## Decision" heading',
    ]),
  );
});

test("decision record not linked from the docs README is reported", () => {
  const violations = checkRuleMatrix(inputWith({ readmeText: "# Docs\n" }));

  expect(violations).toContain("decisions/0001-stack.md: not linked from docs/README.md");
});

test("empty rules doc or empty matrix is reported", () => {
  const violations = checkRuleMatrix(inputWith({ rulesText: "", matrixText: "" }));

  expect(violations).toEqual(
    expect.arrayContaining(["rules.md has no rule headings", "rule-matrix.md has no rule rows"]),
  );
});
