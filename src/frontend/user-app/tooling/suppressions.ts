import { basename, extname } from "node:path";
import ts from "typescript";
import { globToRegExp } from "./rule-matrix.ts";

/**
 * The kind of suppression a hit is.
 */
export type SuppressionPattern =
  | "eslint-disable"
  | "eslint inline config"
  | "@ts-ignore"
  | "@ts-nocheck"
  | "@ts-expect-error"
  | "prettier-ignore"
  | "jscpd ignore"
  | "coverage ignore"
  | "skipped or focused test"
  | "rule off or warn"
  | "max-warnings"
  | "failure-ignoring script";

/**
 * One suppression found in a file: its repository-relative path, its 1-based line, its kind and its subject. The
 * subject is the trimmed source line, or for a rule setting of an ESLint config the setting with its whitespace
 * collapsed. An exemption row covers a hit only when its text equals the subject.
 */
export interface SuppressionHit {
  readonly path: string;
  readonly line: number;
  readonly pattern: SuppressionPattern;
  readonly subject: string;
}

/**
 * An exemption row of the rule matrix: a repository-relative path glob and the exact subject it allows.
 */
export interface SuppressionExemption {
  readonly pathGlob: string;
  readonly text: string;
}

/**
 * The hits an exemption row covers and the hits no row covers.
 */
export interface ExemptionResult {
  readonly exempted: readonly SuppressionHit[];
  readonly unlisted: readonly SuppressionHit[];
}

/**
 * A file the scan reads: its repository-relative path and its text.
 */
export interface ScannedFile {
  readonly path: string;
  readonly text: string;
}

/**
 * The result of the scan: one message per violation, and the hits that exemption rows cover.
 */
export interface SuppressionCheckResult {
  readonly violations: readonly string[];
  readonly exempted: readonly SuppressionHit[];
}

/**
 * The matrix row of the rule "No inline suppression outside the rule matrix"; its exemption rows list the allowed
 * suppressions.
 */
export const suppressionRuleId = "F-22";

/**
 * The folders the scan skips, relative to the app: the known-bad proof samples break rules on purpose.
 */
const knownBadSamples = "proofs/**/known-bad/**";
const knownBadPattern = globToRegExp(knownBadSamples);

const noExemptedHitMessage =
  "The scan found no exempted suppression, so it read no real file: at least the worker's exempted line is expected.";

const directives: readonly (readonly [RegExp, SuppressionPattern])[] = [
  [/^eslint-disable(?:-next-line|-line)?(?![\w-])/, "eslint-disable"],
  [/^eslint(?:-env)?(?:\s|$)/, "eslint inline config"],
  [/^@ts-ignore(?![\w-])/, "@ts-ignore"],
  [/^@ts-nocheck(?![\w-])/, "@ts-nocheck"],
  [/^@ts-expect-error(?![\w-])/, "@ts-expect-error"],
  [/^prettier-ignore(?:-start|-end)?(?![\w-])/, "prettier-ignore"],
  [/^jscpd:ignore-(?:start|end)(?![\w-])/, "jscpd ignore"],
  [/^(?:v8|c8|istanbul)\s+ignore(?![\w-])/, "coverage ignore"],
];

const testRoots: ReadonlySet<string> = new Set(["test", "it", "describe", "suite", "bench"]);
const testModifiers: ReadonlySet<string> = new Set([
  "skip",
  "only",
  "todo",
  "fixme",
  "fail",
  "fails",
  "skipIf",
  "runIf",
]);
const testModules: ReadonlySet<string> = new Set(["vitest", "@playwright/test"]);
const unusedDirectiveOptions: ReadonlySet<string> = new Set([
  "reportUnusedDisableDirectives",
  "reportUnusedInlineConfigs",
]);

const scriptKinds: Readonly<Record<string, ts.ScriptKind>> = {
  ".ts": ts.ScriptKind.TS,
  ".mts": ts.ScriptKind.TS,
  ".cts": ts.ScriptKind.TS,
  ".tsx": ts.ScriptKind.TSX,
  ".js": ts.ScriptKind.JS,
  ".mjs": ts.ScriptKind.JS,
  ".cjs": ts.ScriptKind.JS,
  ".jsx": ts.ScriptKind.JSX,
  ".json": ts.ScriptKind.JSON,
};

const textCommentPatterns: Readonly<Record<string, RegExp>> = {
  ".css": /\/\*[\s\S]*?\*\//g,
  ".html": /<!--[\s\S]*?-->/g,
  ".md": /<!--[\s\S]*?-->/g,
  ".svg": /<!--[\s\S]*?-->/g,
  ".yaml": /(?<=^|\s)#.*$/gm,
  ".yml": /(?<=^|\s)#.*$/gm,
};

interface Range {
  readonly pos: number;
  readonly end: number;
}

/**
 * Turns offsets of a text into 1-based lines and gives the trimmed text of a line.
 */
class LineIndex {
  private readonly starts: readonly number[];
  private readonly lines: readonly string[];

  constructor(text: string) {
    this.lines = text.split("\n");
    let offset = 0;
    this.starts = this.lines.map((line) => {
      const start = offset;
      offset += line.length + 1;
      return start;
    });
  }

  lineOf(position: number): number {
    const index = this.starts.findLastIndex((start) => start <= position);
    return index + 1;
  }

  trimmedLine(line: number): string {
    return (this.lines[line - 1] ?? "").trim();
  }
}

const hitAt = (
  path: string,
  lines: LineIndex,
  position: number,
  pattern: SuppressionPattern,
  subject?: string,
): SuppressionHit => {
  const line = lines.lineOf(position);
  return { path, line, pattern, subject: subject ?? lines.trimmedLine(line) };
};

const commentHits = (path: string, lines: LineIndex, text: string, comment: Range): readonly SuppressionHit[] => {
  const hits: SuppressionHit[] = [];
  let offset = comment.pos;
  for (const commentLine of text.slice(comment.pos, comment.end).split("\n")) {
    const directiveText = commentLine.replace(/^(?:<!--|[\s/*#])*/, "");
    const directive = directives.find(([pattern]) => pattern.test(directiveText));
    if (directive !== undefined) {
      hits.push(hitAt(path, lines, offset, directive[1]));
    }
    offset += commentLine.length + 1;
  }
  return hits;
};

const isJsDoc = (node: ts.Node): boolean =>
  node.kind >= ts.SyntaxKind.FirstJSDocNode && node.kind <= ts.SyntaxKind.LastJSDocNode;

const syntaxNodes = (sourceFile: ts.SourceFile): readonly ts.Node[] => {
  const nodes: ts.Node[] = [];
  const visit = (node: ts.Node): void => {
    if (isJsDoc(node)) {
      return;
    }
    nodes.push(node);
    node.getChildren(sourceFile).forEach(visit);
  };
  visit(sourceFile);
  return nodes;
};

const scriptComments = (sourceFile: ts.SourceFile, nodes: readonly ts.Node[]): readonly Range[] => {
  const text = sourceFile.text;
  const jsxTexts = nodes.filter((node) => node.kind === ts.SyntaxKind.JsxText);
  const comments = new Map<number, Range>();
  const add = (pos: number, end: number): void => {
    if (!jsxTexts.some((jsxText) => pos >= jsxText.pos && pos < jsxText.end)) {
      comments.set(pos, { pos, end });
    }
  };
  for (const node of nodes) {
    ts.forEachLeadingCommentRange(text, node.pos, add);
    ts.forEachTrailingCommentRange(text, node.end, add);
  }
  return [...comments.values()];
};

const rootName = (expression: ts.Expression): string | undefined => {
  if (ts.isIdentifier(expression)) {
    return expression.text;
  }
  if (
    ts.isPropertyAccessExpression(expression) ||
    ts.isElementAccessExpression(expression) ||
    ts.isCallExpression(expression) ||
    ts.isNonNullExpression(expression) ||
    ts.isParenthesizedExpression(expression)
  ) {
    return rootName(expression.expression);
  }
  return undefined;
};

/**
 * The names of one file that reach the test API: the test roots (`test`, `it`, `describe`, `suite`, `bench`, their
 * import aliases, a namespace import of Vitest or Playwright, and every variable made from a root, such as
 * `base.extend(...)`), the parameters of the callbacks passed to a root (Vitest's test context, Playwright's
 * `testInfo`), the `skip`-like functions destructured from those parameters or from a root, and the variables passed
 * to a root call, which may hold its options object.
 */
interface TestNames {
  readonly roots: ReadonlySet<string>;
  readonly contexts: ReadonlySet<string>;
  readonly modifierFunctions: ReadonlySet<string>;
  readonly rootArguments: ReadonlySet<string>;
}

const importedRoots = (node: ts.ImportDeclaration): readonly string[] => {
  const bindings = node.importClause?.namedBindings;
  if (bindings === undefined) {
    return [];
  }
  if (ts.isNamespaceImport(bindings)) {
    const fromTestModule = ts.isStringLiteral(node.moduleSpecifier) && testModules.has(node.moduleSpecifier.text);
    return fromTestModule ? [bindings.name.text] : [];
  }
  return bindings.elements
    .filter((element) => testRoots.has((element.propertyName ?? element.name).text))
    .map((element) => element.name.text);
};

const destructuredModifiers = (pattern: ts.ObjectBindingPattern): readonly string[] =>
  pattern.elements.flatMap((element): readonly string[] => {
    if (ts.isObjectBindingPattern(element.name)) {
      return destructuredModifiers(element.name);
    }
    const key = element.propertyName ?? element.name;
    return ts.isIdentifier(key) && testModifiers.has(key.text) && ts.isIdentifier(element.name)
      ? [element.name.text]
      : [];
  });

const callbackParameters = (call: ts.CallExpression): readonly ts.ParameterDeclaration[] =>
  call.arguments.flatMap((argument) =>
    ts.isArrowFunction(argument) || ts.isFunctionExpression(argument) ? [...argument.parameters] : [],
  );

const identifierArguments = (call: ts.CallExpression): readonly string[] =>
  call.arguments.flatMap((argument) => (ts.isIdentifier(argument) ? [argument.text] : []));

const collectTestNames = (nodes: readonly ts.Node[]): TestNames => {
  const roots = new Set(testRoots);
  const contexts = new Set<string>();
  const modifierFunctions = new Set<string>();
  const rootArguments = new Set<string>();
  const isRoot = (expression: ts.Expression): boolean => roots.has(rootName(expression) ?? "");
  for (const node of nodes) {
    if (ts.isImportDeclaration(node)) {
      importedRoots(node).forEach((name) => roots.add(name));
    }
    if (ts.isVariableDeclaration(node) && ts.isIdentifier(node.name) && node.initializer && isRoot(node.initializer)) {
      roots.add(node.name.text);
    }
    if (ts.isVariableDeclaration(node) && ts.isObjectBindingPattern(node.name) && node.initializer) {
      (isRoot(node.initializer) ? destructuredModifiers(node.name) : []).forEach((name) => modifierFunctions.add(name));
    }
    if (ts.isCallExpression(node) && isRoot(node.expression)) {
      identifierArguments(node).forEach((name) => rootArguments.add(name));
      for (const parameter of callbackParameters(node)) {
        if (ts.isIdentifier(parameter.name)) {
          contexts.add(parameter.name.text);
        } else if (ts.isObjectBindingPattern(parameter.name)) {
          destructuredModifiers(parameter.name).forEach((name) => modifierFunctions.add(name));
        }
      }
    }
  }
  return { roots, contexts, modifierFunctions, rootArguments };
};

const isTestReceiver = (expression: ts.Expression, names: TestNames): boolean => {
  const root = rootName(expression) ?? "";
  return names.roots.has(root) || names.contexts.has(root);
};

/**
 * Whether an object literal is the options object of a test call: an argument of a call on a test root, such as
 * `test("a", { skip: true }, fn)`, or the initializer of a variable passed to one.
 */
const isTestOptions = (literal: ts.ObjectLiteralExpression, names: TestNames): boolean => {
  const holder = literal.parent;
  if (ts.isCallExpression(holder)) {
    return holder.arguments.includes(literal) && names.roots.has(rootName(holder.expression) ?? "");
  }
  return ts.isVariableDeclaration(holder) && ts.isIdentifier(holder.name) && names.rootArguments.has(holder.name.text);
};

const testModifierOf = (node: ts.Node, names: TestNames): ts.Node | undefined => {
  if (
    (ts.isPropertyAssignment(node) || ts.isShorthandPropertyAssignment(node)) &&
    testModifiers.has(propertyName(node.name)) &&
    ts.isObjectLiteralExpression(node.parent)
  ) {
    return isTestOptions(node.parent, names) ? node.name : undefined;
  }
  if (ts.isPropertyAccessExpression(node) && testModifiers.has(node.name.text)) {
    return isTestReceiver(node.expression, names) ? node.name : undefined;
  }
  if (
    ts.isElementAccessExpression(node) &&
    ts.isStringLiteralLike(node.argumentExpression) &&
    testModifiers.has(node.argumentExpression.text)
  ) {
    return isTestReceiver(node.expression, names) ? node.argumentExpression : undefined;
  }
  if (ts.isCallExpression(node) && ts.isIdentifier(node.expression)) {
    return names.modifierFunctions.has(node.expression.text) ? node.expression : undefined;
  }
  return undefined;
};

const propertyName = (name: ts.PropertyName): string =>
  ts.isIdentifier(name) || ts.isStringLiteralLike(name) || ts.isNumericLiteral(name) ? name.text : "";

/**
 * What an ESLint config file binds that a rule setting can reach: the initializer of every variable, so a severity
 * held in a constant is read through it, and the names of the variables used as a `rules` object.
 */
interface ConfigNames {
  readonly values: ReadonlyMap<string, ts.Expression>;
  readonly rulesObjects: ReadonlySet<string>;
}

const isExpressionWrapper = (node: ts.Node): node is ts.Expression & { readonly expression: ts.Expression } =>
  ts.isParenthesizedExpression(node) ||
  ts.isAsExpression(node) ||
  ts.isSatisfiesExpression(node) ||
  ts.isTypeAssertionExpression(node) ||
  ts.isNonNullExpression(node);

const unwrapped = (expression: ts.Expression): ts.Expression =>
  isExpressionWrapper(expression) ? unwrapped(expression.expression) : expression;

const resolved = (expression: ts.Expression, names: ConfigNames, depth = 0): ts.Expression => {
  const value = unwrapped(expression);
  const next = ts.isIdentifier(value) ? names.values.get(value.text) : undefined;
  return next === undefined || depth > 8 ? value : resolved(next, names, depth + 1);
};

const ownerOf = (node: ts.Node): ts.Node => (isExpressionWrapper(node.parent) ? ownerOf(node.parent) : node.parent);

const isRulesProperty = (node: ts.Node): boolean =>
  (ts.isPropertyAssignment(node) || ts.isShorthandPropertyAssignment(node)) && propertyName(node.name) === "rules";

const isRulesObjectLiteral = (object: ts.Node, rulesObjects: ReadonlySet<string>): boolean => {
  const owner = ownerOf(object);
  return (
    isRulesProperty(owner) ||
    (ts.isVariableDeclaration(owner) && ts.isIdentifier(owner.name) && rulesObjects.has(owner.name.text))
  );
};

const spreadNames = (object: ts.ObjectLiteralExpression): readonly string[] =>
  object.properties.flatMap((property) => {
    const spread = ts.isSpreadAssignment(property) ? unwrapped(property.expression) : undefined;
    return spread !== undefined && ts.isIdentifier(spread) ? [spread.text] : [];
  });

const collectConfigNames = (nodes: readonly ts.Node[]): ConfigNames => {
  const values = new Map<string, ts.Expression>();
  const rulesObjects = new Set<string>();
  for (const node of nodes) {
    if (ts.isVariableDeclaration(node) && ts.isIdentifier(node.name) && node.initializer !== undefined) {
      values.set(node.name.text, node.initializer);
    }
    if (ts.isShorthandPropertyAssignment(node) && isRulesProperty(node)) {
      rulesObjects.add(node.name.text);
    }
    const rulesValue = ts.isPropertyAssignment(node) && isRulesProperty(node) ? unwrapped(node.initializer) : undefined;
    if (rulesValue !== undefined && ts.isIdentifier(rulesValue)) {
      rulesObjects.add(rulesValue.text);
    }
  }
  for (const node of nodes) {
    if (ts.isObjectLiteralExpression(node) && isRulesObjectLiteral(node, rulesObjects)) {
      spreadNames(node).forEach((name) => rulesObjects.add(name));
    }
  }
  return { values, rulesObjects };
};

const isWeakSeverity = (value: ts.Expression | undefined, inRules: boolean, names: ConfigNames): boolean => {
  if (value === undefined) {
    return false;
  }
  const severity = resolved(value, names);
  if (ts.isStringLiteralLike(severity)) {
    return severity.text === "off" || severity.text === "warn";
  }
  return inRules && ts.isNumericLiteral(severity) && (severity.text === "0" || severity.text === "1");
};

const isErrorSeverity = (value: ts.Expression, names: ConfigNames): boolean => {
  const severity = resolved(value, names);
  return (
    (ts.isStringLiteralLike(severity) && severity.text === "error") ||
    (ts.isNumericLiteral(severity) && severity.text === "2")
  );
};

const isWeakSetting = (property: ts.PropertyAssignment, names: ConfigNames): boolean => {
  const value = resolved(property.initializer, names);
  const severity = ts.isArrayLiteralExpression(value) ? value.elements[0] : value;
  if (isWeakSeverity(severity, isRulesObjectLiteral(property.parent, names.rulesObjects), names)) {
    return true;
  }
  return unusedDirectiveOptions.has(propertyName(property.name)) && !isErrorSeverity(value, names);
};

const isEslintConfig = (path: string): boolean => /^eslint\.config\.[cm]?[jt]s$/.test(basename(path));

const scriptHits = (path: string, text: string, kind: ts.ScriptKind): readonly SuppressionHit[] => {
  const sourceFile = ts.createSourceFile(path, text, ts.ScriptTarget.Latest, true, kind);
  const lines = new LineIndex(text);
  const nodes = syntaxNodes(sourceFile);
  const hits = scriptComments(sourceFile, nodes).flatMap((comment) => commentHits(path, lines, text, comment));
  const testNames = collectTestNames(nodes);
  const configNames = isEslintConfig(path) ? collectConfigNames(nodes) : undefined;
  for (const node of nodes) {
    const modifier = testModifierOf(node, testNames);
    if (modifier !== undefined) {
      hits.push(hitAt(path, lines, modifier.getStart(sourceFile), "skipped or focused test"));
    }
    if (configNames !== undefined && ts.isPropertyAssignment(node) && isWeakSetting(node, configNames)) {
      const setting = node.getText(sourceFile).replace(/\s+/g, " ");
      hits.push(hitAt(path, lines, node.getStart(sourceFile), "rule off or warn", setting));
    }
  }
  return hits;
};

const textHits = (path: string, text: string, commentPattern: RegExp): readonly SuppressionHit[] => {
  const lines = new LineIndex(text);
  return [...text.matchAll(commentPattern)].flatMap((match) =>
    commentHits(path, lines, text, { pos: match.index, end: match.index + match[0].length }),
  );
};

const packageScriptHits = (path: string, text: string): readonly SuppressionHit[] =>
  text.split("\n").flatMap((line, index): readonly SuppressionHit[] => {
    const at = { path, line: index + 1, subject: line.trim() };
    const maxWarnings = /--max-warnings(?:=|\s+)([^\s"]+)/.exec(line)?.[1];
    return [
      ...(maxWarnings !== undefined && maxWarnings !== "0" ? [{ ...at, pattern: "max-warnings" as const }] : []),
      ...(/\|\||;|--pass(?:WithNoTests|-with-no-tests)(?![\w-])/.test(line)
        ? [{ ...at, pattern: "failure-ignoring script" as const }]
        : []),
    ];
  });

/**
 * Finds every inline suppression in one file: suppression and coverage comments of ESLint, TypeScript, Prettier,
 * jscpd, V8, c8 and Istanbul, skipped, focused and expected-failure tests (through any alias of the test API, the
 * test context or Playwright's `testInfo`), rules set to off or warn in an ESLint config (through `as`, `satisfies`,
 * parentheses or a constant, and in a `rules` object held in a variable), and a non-zero `--max-warnings`, a `||`, a
 * `;` or a `--passWithNoTests` in `package.json`. Comments are read the way
 * the tools read them: in TypeScript, JavaScript and JSON through the TypeScript parser, so a string, a template, a
 * regular expression or JSX text that only names a suppression is no hit; in CSS, HTML, Markdown and YAML through
 * their comment syntax. A comment line is a hit when it starts with the directive.
 *
 * @param path - The repository-relative path, with `/` separators.
 * @param text - The file text.
 * @returns The hits in line order.
 */
export const findSuppressions = (path: string, text: string): readonly SuppressionHit[] => {
  const extension = extname(path).toLowerCase();
  const scriptKind = scriptKinds[extension];
  const commentPattern = textCommentPatterns[extension];
  const hits = [
    ...(scriptKind === undefined ? [] : scriptHits(path, text, scriptKind)),
    ...(commentPattern === undefined ? [] : textHits(path, text, commentPattern)),
    ...(basename(path) === "package.json" ? packageScriptHits(path, text) : []),
  ];
  return hits.toSorted((left, right) => left.line - right.line);
};

/**
 * Splits hits into those an exemption row covers and those no row covers. A row covers a hit when its glob matches
 * the hit's path and its text equals the hit's subject exactly, so a row never covers a whole file or a line with
 * an extra code on it.
 *
 * @param hits - The hits of the scan.
 * @param exemptions - The exemption rows of the suppression rule.
 * @returns The covered and the unlisted hits.
 */
export const filterExempted = (
  hits: readonly SuppressionHit[],
  exemptions: readonly SuppressionExemption[],
): ExemptionResult => {
  const rows = exemptions.map((row) => ({ glob: globToRegExp(row.pathGlob), text: row.text }));
  const isCovered = (hit: SuppressionHit): boolean =>
    rows.some((row) => row.glob.test(hit.path) && row.text === hit.subject);
  return { exempted: hits.filter(isCovered), unlisted: hits.filter((hit) => !isCovered(hit)) };
};

/**
 * Tells whether the scan reads a file of the app: every file except the known-bad proof samples.
 *
 * @param appRelativePath - The path relative to the app folder, with `/` separators.
 * @returns `true` when the scan reads the file.
 */
export const isScannedPath = (appRelativePath: string): boolean => !knownBadPattern.test(appRelativePath);

/**
 * Formats a hit as `path:line: pattern: subject`.
 *
 * @param hit - The hit.
 * @returns The message.
 */
export const formatHit = (hit: SuppressionHit): string =>
  `${hit.path}:${String(hit.line)}: ${hit.pattern}: ${hit.subject}`;

/**
 * Scans files and checks every hit against the exemption rows. Each unlisted hit is a violation, and a scan that
 * finds no exempted hit at all is one too, so the check cannot pass on empty input.
 *
 * @param files - The files to scan.
 * @param exemptions - The exemption rows of the suppression rule.
 * @returns The violations and the exempted hits.
 */
export const checkSuppressions = (
  files: readonly ScannedFile[],
  exemptions: readonly SuppressionExemption[],
): SuppressionCheckResult => {
  const hits = files.flatMap((file) => findSuppressions(file.path, file.text));
  const { exempted, unlisted } = filterExempted(hits, exemptions);
  return {
    violations: [...unlisted.map(formatHit), ...(exempted.length === 0 ? [noExemptedHitMessage] : [])],
    exempted,
  };
};
