/**
 * A decision record under `docs/decisions/`: its file name and its text.
 */
export interface DecisionRecord {
  readonly name: string;
  readonly text: string;
}

/**
 * Everything the rule-matrix check reads. Paths are repository-relative with `/` separators.
 */
export interface RuleMatrixInput {
  readonly appPath: string;
  readonly rulesText: string;
  readonly matrixText: string;
  readonly readmeText: string;
  readonly decisionRecords: readonly DecisionRecord[];
  readonly trackedFiles: readonly string[];
  readonly readTrackedFile: (path: string) => string;
}

/**
 * A `##` or `###` heading of the rules doc, with its GitHub anchor and the matrix rows its `Enforcement:` line links.
 */
export interface RuleHeading {
  readonly level: number;
  readonly text: string;
  readonly slug: string;
  readonly hasEnforcementLine: boolean;
  readonly enforcementIds: readonly string[];
}

/**
 * One row of the matrix's "Rules" table.
 */
export interface MatrixRuleRow {
  readonly id: string;
  readonly anchor: string;
  readonly rule: string;
  readonly mechanism: string;
  readonly scope: string;
  readonly proof: string;
  readonly level: string;
}

/**
 * One row of the matrix's "Exemptions" table, with the backticks around the glob and the text removed.
 */
export interface MatrixExemptionRow {
  readonly id: string;
  readonly anchor: string;
  readonly pathGlob: string;
  readonly text: string;
  readonly reason: string;
  readonly ruleId: string;
}

/**
 * The parsed rule matrix: both tables and the table lines whose cell count does not fit their table.
 */
export interface ParsedRuleMatrix {
  readonly rules: readonly MatrixRuleRow[];
  readonly exemptions: readonly MatrixExemptionRow[];
  readonly malformedRows: readonly string[];
}

/**
 * The levels a matrix row may name in its Level cell.
 */
export const knownLevels: readonly string[] = [
  "tsc",
  "ESLint",
  "Prettier",
  "jscpd",
  "Node check",
  "Vitest",
  "Playwright",
  ".NET test",
  "CI",
  "PR review",
];

const decisionHeadings = ["## Context", "## Decision", "## Consequences"];
const documentedScopePrefix = "Documented scope:";
const anchorPattern = /<a id="([^"]*)"><\/a>/;
const enforcementLinkPattern = /\[F-(\d{2})\]\(rule-matrix\.md#f-(\d{2})\)/g;
const ruleLinkPattern = /\]\(rules\.md#([^)\s]+)\)/;
const toolingProofPattern = /^((?:tooling\/[^:]+\.test|e2e\/[^:]+\.spec)\.ts|src\/[^:]+\.test\.tsx?)::(.+)$/;
const dotnetProofPattern = /^(?:ResumeConstructor|Sebreiro)(?:\.[A-Za-z_]\w*){2,}$/;

const escapeRegExp = (text: string): string => text.replace(/[.*+?^${}()|[\]\\/]/g, "\\$&");

/**
 * Computes the anchor GitHub gives a heading: lower case, punctuation other than `-` and `_` removed, and each
 * space turned into `-`.
 *
 * @param headingText - The heading text without the leading hashes.
 * @returns The anchor, without `#`.
 */
export const githubSlug = (headingText: string): string =>
  headingText
    .trim()
    .toLowerCase()
    .replace(/[^\p{L}\p{N} _-]/gu, "")
    .replace(/ /g, "-");

const outsideFences = (lines: readonly string[]): readonly boolean[] => {
  let inFence = false;
  return lines.map((line) => {
    if (/^\s*(```|~~~)/.test(line)) {
      inFence = !inFence;
      return false;
    }
    return !inFence;
  });
};

const enforcementOf = (
  lines: readonly string[],
  headingIndex: number,
): Pick<RuleHeading, "hasEnforcementLine" | "enforcementIds"> => {
  const firstLine = lines
    .slice(headingIndex + 1)
    .map((line) => line.trim())
    .find((line) => line.length > 0);
  if (!firstLine?.startsWith("Enforcement:")) {
    return { hasEnforcementLine: false, enforcementIds: [] };
  }
  const enforcementIds = [...firstLine.matchAll(enforcementLinkPattern)]
    .filter((link) => link[1] === link[2])
    .map((link) => `F-${link[1] ?? ""}`);
  return { hasEnforcementLine: true, enforcementIds };
};

/**
 * Lists the `##` and `###` headings of the rules doc outside fenced code blocks, each with its anchor and the rows
 * its `Enforcement:` line links to. The `Enforcement:` line is the first non-empty line after the heading.
 *
 * @param markdown - The text of `docs/rules.md`.
 * @returns The headings in document order.
 */
export const parseRuleHeadings = (markdown: string): readonly RuleHeading[] => {
  const lines = markdown.split("\n");
  const content = outsideFences(lines);
  return lines.flatMap((line, index) => {
    const heading = /^(#{2,3}) (.+)$/.exec(line.trimEnd());
    if (content[index] !== true || heading === null) {
      return [];
    }
    const text = (heading[2] ?? "").trim();
    const level = (heading[1] ?? "").length;
    return [{ level, text, slug: githubSlug(text), ...enforcementOf(lines, index) }];
  });
};

const splitCells = (line: string): readonly string[] => {
  let inner = line.trim().replace(/^\|/, "");
  if (inner.endsWith("|") && !inner.endsWith("\\|")) {
    inner = inner.slice(0, -1);
  }
  return inner.split(/(?<!\\)\|/).map((cell) => cell.replaceAll("\\|", "|").trim());
};

const tableRows = (
  lines: readonly string[],
  heading: string,
  cellCount: number,
  malformed: string[],
): readonly (readonly string[])[] => {
  const start = lines.findIndex((line) => line.trimEnd() === heading);
  if (start < 0) {
    return [];
  }
  const sectionEnd = lines.findIndex((line, index) => index > start && line.startsWith("## "));
  const tableLines = lines
    .slice(start + 1, sectionEnd < 0 ? lines.length : sectionEnd)
    .map((line) => line.trim())
    .filter((line) => line.startsWith("|"))
    .slice(2);
  return tableLines.flatMap((line) => {
    const cells = splitCells(line);
    if (cells.length !== cellCount) {
      malformed.push(line);
      return [];
    }
    return [cells];
  });
};

const idText = (cell: string): string => cell.replace(anchorPattern, "").trim();

const anchorOf = (cell: string): string => anchorPattern.exec(cell)?.[1] ?? "";

const unquote = (cell: string): string =>
  cell.length >= 2 && cell.startsWith("`") && cell.endsWith("`") ? cell.slice(1, -1) : cell;

const cell = (cells: readonly string[], index: number): string => cells[index] ?? "";

/**
 * Parses the "Rules" and "Exemptions" tables of the rule matrix. A missing table gives no rows.
 *
 * @param markdown - The text of `docs/rule-matrix.md`.
 * @returns Both tables and the malformed table lines.
 */
export const parseRuleMatrix = (markdown: string): ParsedRuleMatrix => {
  const lines = markdown.split("\n");
  const malformedRows: string[] = [];
  const rules = tableRows(lines, "## Rules", 6, malformedRows).map((cells) => ({
    id: idText(cell(cells, 0)),
    anchor: anchorOf(cell(cells, 0)),
    rule: cell(cells, 1),
    mechanism: cell(cells, 2),
    scope: cell(cells, 3),
    proof: cell(cells, 4),
    level: cell(cells, 5),
  }));
  const exemptions = tableRows(lines, "## Exemptions", 5, malformedRows).map((cells) => ({
    id: idText(cell(cells, 0)),
    anchor: anchorOf(cell(cells, 0)),
    pathGlob: unquote(cell(cells, 1)),
    text: unquote(cell(cells, 2)),
    reason: cell(cells, 3),
    ruleId: /\bF-\d{2}\b/.exec(cell(cells, 4))?.[0] ?? "",
  }));
  return { rules, exemptions, malformedRows };
};

/**
 * Lists the proofs named in a Proof cell: every backticked item, in order.
 *
 * @param proofCell - The Proof cell of a rule row.
 * @returns The proofs without their backticks.
 */
export const parseProofs = (proofCell: string): readonly string[] =>
  [...proofCell.matchAll(/`([^`]+)`/g)].map((match) => (match[1] ?? "").trim());

const globToken = (glob: string, index: number): { readonly pattern: string; readonly length: number } => {
  if (glob.startsWith("**/", index)) {
    return { pattern: "(?:.*/)?", length: 3 };
  }
  if (glob.startsWith("**", index)) {
    return { pattern: ".*", length: 2 };
  }
  const character = glob.charAt(index);
  if (character === "*") {
    return { pattern: "[^/]*", length: 1 };
  }
  if (character === "?") {
    return { pattern: "[^/]", length: 1 };
  }
  if (character === "{") {
    const end = glob.indexOf("}", index);
    if (end > index) {
      const options = glob
        .slice(index + 1, end)
        .split(",")
        .map(escapeRegExp);
      return { pattern: `(?:${options.join("|")})`, length: end - index + 1 };
    }
  }
  return { pattern: escapeRegExp(character), length: 1 };
};

/**
 * Turns a path glob into a regular expression over repository-relative paths: `*` within one folder, `**` across
 * folders, `?` for one character and `{a,b}` for either.
 *
 * @param glob - The path glob of an exemption row.
 * @returns A regular expression that matches the whole path.
 */
export const globToRegExp = (glob: string): RegExp => {
  let pattern = "";
  let index = 0;
  while (index < glob.length) {
    const token = globToken(glob, index);
    pattern += token.pattern;
    index += token.length;
  }
  return new RegExp(`^${pattern}$`);
};

const duplicateIds = (ids: readonly string[]): readonly string[] =>
  [...new Set(ids.filter((id, index) => ids.indexOf(id) !== index))].map((id) => `${id} is used by more than one row`);

const checkRowId = (id: string, anchor: string, prefix: "F" | "FX"): readonly string[] => {
  const match = new RegExp(`^${prefix}-(\\d{2})$`).exec(id);
  if (match === null) {
    return [`"${id}" is not an ${prefix}-NN row ID`];
  }
  const expected = `${prefix.toLowerCase()}-${match[1] ?? ""}`;
  return anchor === expected ? [] : [`${id}: the ID cell needs the anchor <a id="${expected}"></a>`];
};

const emptyCells = (id: string, cells: Readonly<Record<string, string>>): readonly string[] =>
  Object.entries(cells)
    .filter(([, value]) => value.trim().length === 0)
    .map(([name]) => `${id}: the ${name} cell is empty`);

const checkPresence = (headings: readonly RuleHeading[], matrix: ParsedRuleMatrix): readonly string[] => [
  ...(headings.length === 0 ? ["rules.md has no rule headings"] : []),
  ...(matrix.rules.length === 0 ? ["rule-matrix.md has no rule rows"] : []),
];

const checkHeadings = (headings: readonly RuleHeading[], rowIds: ReadonlySet<string>): readonly string[] =>
  headings.flatMap((heading) => {
    const name = `rules.md: "### ${heading.text}"`;
    if (!heading.hasEnforcementLine) {
      return [`${name} has no Enforcement line`];
    }
    if (heading.enforcementIds.length === 0) {
      return [`${name} has an Enforcement line with no [F-NN](rule-matrix.md#f-nn) link`];
    }
    return heading.enforcementIds
      .filter((id) => !rowIds.has(id))
      .map((id) => `${name} links to ${id}, which has no matrix row`);
  });

const checkRuleLink = (row: MatrixRuleRow, headings: readonly RuleHeading[]): readonly string[] => {
  const slug = ruleLinkPattern.exec(row.rule)?.[1];
  if (slug === undefined) {
    return [`${row.id}: the rule cell does not link to a heading in rules.md`];
  }
  const heading = headings.find((candidate) => candidate.slug === slug);
  if (heading === undefined) {
    return [`${row.id}: the rule link rules.md#${slug} points at no rule heading`];
  }
  return heading.enforcementIds.includes(row.id)
    ? []
    : [`${row.id}: the heading "### ${heading.text}" does not link back to ${row.id}`];
};

const checkRuleRow = (
  row: MatrixRuleRow,
  headings: readonly RuleHeading[],
  exemptionIds: ReadonlySet<string>,
): readonly string[] => {
  const levels = row.level
    .split(",")
    .map((level) => level.trim())
    .filter((level) => level.length > 0);
  return [
    ...checkRowId(row.id, row.anchor, "F"),
    ...emptyCells(row.id, { rule: row.rule, mechanism: row.mechanism, scope: row.scope, level: row.level }),
    ...checkRuleLink(row, headings),
    ...(parseProofs(row.proof).length === 0 ? [`${row.id}: the proof cell names no proof`] : []),
    ...levels.filter((level) => !knownLevels.includes(level)).map((level) => `${row.id}: unknown level "${level}"`),
    ...[...row.scope.matchAll(/\bFX-\d{2}\b/g)]
      .map((match) => match[0])
      .filter((id) => !exemptionIds.has(id))
      .map((id) => `${row.id}: names ${id}, which has no exemption row`),
  ];
};

const hasTestTitled = (source: string, title: string): boolean =>
  new RegExp(`(?<![\\w.])(?:test|it)\\(\\s*(["'\`])${escapeRegExp(title)}\\1`).test(source);

const declaresDotnetTest = (source: string, name: string): boolean => {
  const parts = name.split(".");
  const method = parts.at(-1) ?? "";
  const className = parts.at(-2) ?? "";
  const namespace = parts.slice(0, -2).join(".");
  return (
    new RegExp(`^\\s*namespace\\s+${escapeRegExp(namespace)}\\s*[;{]`, "m").test(source) &&
    new RegExp(`\\bclass\\s+${escapeRegExp(className)}\\b`).test(source) &&
    new RegExp(`\\b(?:void|Task|ValueTask)(?:<[^>]*>)?\\s+${escapeRegExp(method)}\\s*\\(`).test(source)
  );
};

const proofChecker = (input: RuleMatrixInput): ((rowId: string, proof: string) => readonly string[]) => {
  const tracked = new Set(input.trackedFiles);
  let backendSources: readonly string[] | undefined;
  const backend = (): readonly string[] => {
    backendSources ??= input.trackedFiles
      .filter((path) => path.startsWith("src/backend/") && path.endsWith(".cs"))
      .map((path) => input.readTrackedFile(path));
    return backendSources;
  };
  return (rowId, proof) => {
    const tooling = toolingProofPattern.exec(proof);
    if (tooling !== null) {
      const relativePath = tooling[1] ?? "";
      const title = tooling[2] ?? "";
      const file = `${input.appPath}/${relativePath}`;
      if (!tracked.has(file)) {
        return [`${rowId}: the proof file ${file} is not tracked`];
      }
      return hasTestTitled(input.readTrackedFile(file), title)
        ? []
        : [`${rowId}: ${relativePath} has no test titled "${title}"`];
    }
    if (dotnetProofPattern.test(proof)) {
      return backend().some((source) => declaresDotnetTest(source, proof))
        ? []
        : [`${rowId}: no tracked .cs file under src/backend/ declares ${proof}`];
    }
    return [`${rowId}: "${proof}" is neither a tooling test, an e2e test nor a .NET test name`];
  };
};

const checkExemption = (
  row: MatrixExemptionRow,
  ruleIds: ReadonlySet<string>,
  input: RuleMatrixInput,
): readonly string[] => {
  const violations = [
    ...checkRowId(row.id, row.anchor, "FX"),
    ...emptyCells(row.id, { "path glob": row.pathGlob, text: row.text, reason: row.reason }),
  ];
  if (!ruleIds.has(row.ruleId)) {
    violations.push(`${row.id}: names rule "${row.ruleId}", which has no row`);
  }
  if (row.pathGlob.trim().length === 0) {
    return violations;
  }
  const glob = globToRegExp(row.pathGlob);
  const matched = input.trackedFiles.filter((path) => glob.test(path));
  if (matched.length === 0) {
    violations.push(`${row.id}: the path glob ${row.pathGlob} matches no tracked file`);
  } else if (
    !row.reason.startsWith(documentedScopePrefix) &&
    !matched.some((path) => input.readTrackedFile(path).includes(row.text))
  ) {
    violations.push(`${row.id}: the text "${row.text}" is in none of the files ${row.pathGlob} matches`);
  }
  return violations;
};

const checkDecisionRecords = (input: RuleMatrixInput): readonly string[] =>
  input.decisionRecords.flatMap((record) => {
    const name = `decisions/${record.name}`;
    return [
      ...(/^Status: \S/m.test(record.text) ? [] : [`${name}: no Status line`]),
      ...decisionHeadings
        .filter((heading) => !new RegExp(`^${heading}\\s*$`, "m").test(record.text))
        .map((heading) => `${name}: no "${heading}" heading`),
      ...(input.readmeText.includes(`](${name})`) ? [] : [`${name}: not linked from docs/README.md`]),
    ];
  });

/**
 * Checks the rules doc, the rule matrix and the decision records against each other and the tracked files: every
 * `###` rule heading has an `Enforcement:` line linking existing rows, every row links back to its heading and names
 * a mechanism, a scope, a known level and proofs that exist, every exemption matches tracked text and an existing
 * rule, and every decision record is complete and linked from the docs README.
 *
 * @param input - The doc texts, the tracked file list and a reader for tracked files.
 * @returns One message per violation; empty when everything is complete.
 */
export const checkRuleMatrix = (input: RuleMatrixInput): readonly string[] => {
  const headings = parseRuleHeadings(input.rulesText).filter((heading) => heading.level === 3);
  const matrix = parseRuleMatrix(input.matrixText);
  const ruleIds = new Set(matrix.rules.map((row) => row.id));
  const exemptionIds = new Set(matrix.exemptions.map((row) => row.id));
  const checkProof = proofChecker(input);
  return [
    ...checkPresence(headings, matrix),
    ...matrix.malformedRows.map((line) => `Malformed table row: ${line}`),
    ...duplicateIds(matrix.rules.map((row) => row.id)),
    ...duplicateIds(matrix.exemptions.map((row) => row.id)),
    ...checkHeadings(headings, ruleIds),
    ...matrix.rules.flatMap((row) => checkRuleRow(row, headings, exemptionIds)),
    ...matrix.rules.flatMap((row) => parseProofs(row.proof).flatMap((proof) => checkProof(row.id, proof))),
    ...matrix.exemptions.flatMap((row) => checkExemption(row, ruleIds, input)),
    ...checkDecisionRecords(input),
  ];
};
