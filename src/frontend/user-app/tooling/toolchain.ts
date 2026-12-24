import { globToRegExp, parseRuleMatrix } from "./rule-matrix.ts";

/**
 * Everything the toolchain check reads: the running versions, the pin files and the allowed exemptions.
 */
export interface ToolchainInput {
  readonly nodeVersion: string;
  readonly pnpmVersion: string | undefined;
  readonly nodeVersionFile: string;
  readonly packageJson: unknown;
  readonly workspaceYaml: string;
  readonly allowBuildsExemptions: readonly string[];
}

/**
 * The matrix row of the rule "The lockfile is frozen and dependency install scripts stay off"; its exemption rows
 * on `pnpm-workspace.yaml` allow an `allowBuilds` value of `true`.
 */
export const installScriptsRuleId = "F-10";

const exactVersionPattern = /^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$/;
const packageManagerPattern = /^pnpm@(\d+\.\d+\.\d+)$/;
const dependencySections = ["dependencies", "devDependencies", "optionalDependencies"] as const;
const allowBuildsTruePattern = /^\s*(["']?)([^"'\s:]+)\1\s*:\s*true\s*$/;

const isRecord = (value: unknown): value is Readonly<Record<string, unknown>> =>
  typeof value === "object" && value !== null && !Array.isArray(value);

const field = (value: unknown, name: string): unknown => (isRecord(value) ? value[name] : undefined);

const checkNode = (input: ToolchainInput): readonly string[] => {
  const pin = input.nodeVersionFile.trim();
  if (!exactVersionPattern.test(pin)) {
    return [`.node-version holds "${pin}", not an exact version`];
  }
  const engines = field(field(input.packageJson, "engines"), "node");
  return [
    ...(input.nodeVersion === pin ? [] : [`The running Node is ${input.nodeVersion}, but .node-version pins ${pin}`]),
    ...(typeof engines === "string" ? [] : ["package.json has no engines.node"]),
    ...(typeof engines === "string" && engines !== pin
      ? [`engines.node is "${engines}", but .node-version pins ${pin}`]
      : []),
  ];
};

const checkPackageManager = (input: ToolchainInput): readonly string[] => {
  const value = field(input.packageJson, "packageManager");
  if (typeof value !== "string") {
    return ["package.json has no packageManager; it must be pnpm@x.y.z"];
  }
  const pinned = packageManagerPattern.exec(value)?.[1];
  if (pinned === undefined) {
    return [`packageManager "${value}" is not an exact pnpm version (pnpm@x.y.z)`];
  }
  return input.pnpmVersion === undefined || input.pnpmVersion === pinned
    ? []
    : [`The running pnpm is ${input.pnpmVersion}, but packageManager pins ${pinned}`];
};

const checkDependencies = (packageJson: unknown): readonly string[] =>
  dependencySections.flatMap((section) => {
    const entries = field(packageJson, section);
    if (!isRecord(entries)) {
      return [];
    }
    return Object.entries(entries)
      .filter(([, spec]) => typeof spec !== "string" || !exactVersionPattern.test(spec))
      .map(([name, spec]) => `${section}.${name}: ${JSON.stringify(spec)} is not an exact version`);
  });

/**
 * One top-level entry of `pnpm-workspace.yaml`, its comments removed: its text, its key and value when the line is a
 * plain `key: value` with a key of letters only, and the lines nested under it. `key` is `undefined` for a top-level
 * line the check cannot read. A sequence item (`- x`) at the start of a line belongs to the entry above it, as YAML
 * reads it.
 */
interface WorkspaceEntry {
  readonly text: string;
  readonly key: string | undefined;
  readonly value: string;
  readonly nested: string[];
}

const yamlTrue: ReadonlySet<string> = new Set(["true", "True", "TRUE"]);
const yamlFalse: ReadonlySet<string> = new Set(["false", "False", "FALSE"]);
const topLevelKeyPattern = /^([A-Za-z]+):(?:[ \t]+(.*))?$/;
const allowBuildsEntryPattern = /^(["']?)(@?[A-Za-z0-9][\w.-]*(?:\/[A-Za-z0-9][\w.-]*)?)\1:(?:[ \t]+(.*))?$/;
const nestedLinePattern = /^(?:\s|-(?:\s|$))/;

const workspaceEntriesOf = (text: string): readonly WorkspaceEntry[] => {
  const entries: WorkspaceEntry[] = [];
  const lines = text.split("\n").map((raw) => raw.replace(/(?:^|\s)#.*$/, "").trimEnd());
  for (const line of lines.filter((candidate) => candidate.trim() !== "")) {
    const last = entries.at(-1);
    const nested = nestedLinePattern.test(line);
    if (nested && last !== undefined) {
      last.nested.push(line.trim());
    } else {
      const entry = nested ? null : topLevelKeyPattern.exec(line);
      entries.push({ text: line.trim(), key: entry?.[1], value: (entry?.[2] ?? "").trim(), nested: [] });
    }
  }
  return entries;
};

const allowBuildsEntryProblem = (text: string, exemptions: readonly string[]): readonly string[] => {
  const entry = allowBuildsEntryPattern.exec(text);
  const name = entry?.[2];
  const value = (entry?.[3] ?? "").trim();
  if (name === undefined) {
    return [`pnpm-workspace.yaml: allowBuilds holds "${text}", which is not a "<package>: false" entry`];
  }
  if (yamlFalse.has(value) || (yamlTrue.has(value) && exemptions.includes(name))) {
    return [];
  }
  return yamlTrue.has(value)
    ? [`pnpm-workspace.yaml: allowBuilds.${name} is true, and no exemption row of the rule matrix lists it`]
    : [`pnpm-workspace.yaml: allowBuilds.${name} is "${value}", not false`];
};

const allowBuildsProblems = (entry: WorkspaceEntry, exemptions: readonly string[]): readonly string[] => [
  ...(entry.value === ""
    ? []
    : [`pnpm-workspace.yaml: allowBuilds is "${entry.value}", not a block mapping of packages to false`]),
  ...entry.nested.flatMap((text) => allowBuildsEntryProblem(text, exemptions)),
];

const forbiddenWorkspaceKeys: Readonly<Record<string, string>> = {
  minimumReleaseAge: "pnpm-workspace.yaml sets minimumReleaseAge; the release age keeps its default",
  minimumReleaseAgeExclude: "pnpm-workspace.yaml has minimumReleaseAgeExclude; no package may skip the release age",
  dangerouslyAllowAllBuilds:
    "pnpm-workspace.yaml sets dangerouslyAllowAllBuilds; every build script needs its own allowBuilds decision",
};

/**
 * The top-level keys the check reads besides `allowBuilds`, each with the values it accepts and what it expects.
 */
const scalarWorkspaceKeys: Readonly<Record<string, { accepts: (value: string) => boolean; expected: string }>> = {
  strictDepBuilds: {
    accepts: (value) => yamlTrue.has(value),
    expected: "not true; a build script with no decision must fail the install",
  },
  engineStrict: { accepts: (value) => yamlTrue.has(value) || yamlFalse.has(value), expected: "not a YAML boolean" },
  savePrefix: { accepts: (value) => value === '""' || value === "''", expected: "not empty" },
};

const knownWorkspaceKeys = ["allowBuilds", ...Object.keys(scalarWorkspaceKeys)].join(", ");

const scalarEntryProblems = (entry: WorkspaceEntry, key: string): readonly string[] => {
  const known = scalarWorkspaceKeys[key];
  if (known === undefined) {
    return [`pnpm-workspace.yaml: the top-level key "${key}" is not one the check reads (${knownWorkspaceKeys})`];
  }
  return [
    ...(known.accepts(entry.value) ? [] : [`pnpm-workspace.yaml: ${key} is "${entry.value}", ${known.expected}`]),
    ...entry.nested.map(
      (text) => `pnpm-workspace.yaml: ${key} has the nested line "${text}", which the check cannot read`,
    ),
  ];
};

const workspaceEntryProblems = (entry: WorkspaceEntry, exemptions: readonly string[]): readonly string[] => {
  if (entry.key === undefined) {
    return [`pnpm-workspace.yaml: "${entry.text}" is not a top-level key of letters only, so the check cannot read it`];
  }
  const forbidden = forbiddenWorkspaceKeys[entry.key];
  if (forbidden !== undefined) {
    return [forbidden];
  }
  return entry.key === "allowBuilds" ? allowBuildsProblems(entry, exemptions) : scalarEntryProblems(entry, entry.key);
};

const checkWorkspace = (input: ToolchainInput): readonly string[] => {
  const entries = workspaceEntriesOf(input.workspaceYaml);
  return [
    ...entries.flatMap((entry) => workspaceEntryProblems(entry, input.allowBuildsExemptions)),
    ...(entries.some((entry) => entry.key === "strictDepBuilds")
      ? []
      : ["pnpm-workspace.yaml must set strictDepBuilds: true, so a build script with no decision fails the install"]),
  ];
};

/**
 * Checks the toolchain pins and the dependency settings: the running Node, `.node-version` and `engines.node` hold
 * the same exact version; `packageManager` is an exact pnpm version and the running pnpm matches it; every direct
 * dependency is an exact version; `pnpm-workspace.yaml` sets `strictDepBuilds: true` and an empty `savePrefix`, sets
 * no `minimumReleaseAge`, `minimumReleaseAgeExclude` or `dangerouslyAllowAllBuilds`, and gives every `allowBuilds`
 * entry the YAML boolean `false`, or `true` when an exemption lists the package. The workspace file is read line by
 * line with its comments removed, and the check fails closed: it reads only top-level keys of letters only from its
 * own list and, under `allowBuilds`, package names that are plain or simply quoted, and reports every other line,
 * such as a quoted, escaped or tagged key, a merge key, an explicit `?` key, an anchor, an alias or a flow mapping.
 *
 * @param input - The running versions, the pin files and the exemptions.
 * @returns One message per problem; empty when the toolchain is pinned and every setting holds.
 */
export const checkToolchain = (input: ToolchainInput): readonly string[] => [
  ...checkNode(input),
  ...checkPackageManager(input),
  ...checkDependencies(input.packageJson),
  ...checkWorkspace(input),
];

/**
 * Lists the packages whose `allowBuilds` value of `true` an exemption row of the rule matrix allows: rows of the
 * install-script rule whose glob matches the app's `pnpm-workspace.yaml` and whose exact text is `<name>: true`.
 *
 * @param matrixText - The text of `docs/rule-matrix.md`.
 * @param appPath - The app folder, repository-relative.
 * @returns The exempted package names.
 */
export const allowBuildsExemptionsOf = (matrixText: string, appPath: string): readonly string[] =>
  parseRuleMatrix(matrixText)
    .exemptions.filter(
      (row) => row.ruleId === installScriptsRuleId && globToRegExp(row.pathGlob).test(`${appPath}/pnpm-workspace.yaml`),
    )
    .map((row) => allowBuildsTruePattern.exec(row.text)?.[2])
    .filter((name): name is string => name !== undefined);
