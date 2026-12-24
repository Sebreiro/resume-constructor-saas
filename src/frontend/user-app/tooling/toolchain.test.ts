import { expect, test } from "vitest";
import { collectToolchainInput } from "./check-toolchain.ts";
import { allowBuildsExemptionsOf, checkToolchain, type ToolchainInput } from "./toolchain.ts";

const pin = "24.22.1";

const goodPackageJson = {
  name: "sample-app",
  packageManager: "pnpm@12.15.0",
  engines: { node: pin },
  dependencies: { react: "19.3.1", zod: "4.6.7" },
  devDependencies: { typescript: "6.0.3", vitest: "5.0.5" },
};

const goodWorkspace = [
  "allowBuilds:",
  "  esbuild: false",
  "  unrs-resolver: false",
  "",
  "strictDepBuilds: true",
  "engineStrict: true",
  'savePrefix: ""',
  "",
].join("\n");

const goodInput: ToolchainInput = {
  nodeVersion: pin,
  pnpmVersion: "12.15.0",
  nodeVersionFile: `${pin}\n`,
  packageJson: goodPackageJson,
  workspaceYaml: goodWorkspace,
  allowBuildsExemptions: [],
};

const problems = (overrides: Partial<ToolchainInput>): string =>
  checkToolchain({ ...goodInput, ...overrides }).join("\n");

const withPackageJson = (changes: Readonly<Record<string, unknown>>): Partial<ToolchainInput> => ({
  packageJson: { ...goodPackageJson, ...changes },
});

const nonExactSpecs = [
  "^1.2.3",
  "~1.2.3",
  "*",
  "1.x",
  ">=1.2.3",
  "latest",
  "git+https://github.com/example/left-pad.git",
  "https://registry.example.com/left-pad-1.2.3.tgz",
  "npm:other@1.2.3",
];

test("the real toolchain files pass", () => {
  expect(checkToolchain(collectToolchainInput())).toEqual([]);
});

test("a synthetic toolchain with exact pins passes", () => {
  expect(checkToolchain(goodInput)).toEqual([]);
});

test("a running Node that differs from .node-version is reported", () => {
  expect(problems({ nodeVersion: "24.13.0" })).toContain("The running Node is 24.13.0, but .node-version pins 24.22.1");
});

test("an engines.node that differs from .node-version is reported", () => {
  expect(problems(withPackageJson({ engines: { node: ">=24" } }))).toContain(
    'engines.node is ">=24", but .node-version pins 24.22.1',
  );
});

test("a .node-version that differs from the running Node and engines.node is reported", () => {
  const messages = problems({ nodeVersionFile: "24.20.0\n" });
  expect(messages).toContain("The running Node is 24.22.1, but .node-version pins 24.20.0");
  expect(messages).toContain('engines.node is "24.22.1", but .node-version pins 24.20.0');
});

test("a .node-version that is not an exact version is reported", () => {
  expect(problems({ nodeVersionFile: "lts/*\n" })).toContain('.node-version holds "lts/*", not an exact version');
});

test("a missing engines.node is reported", () => {
  expect(problems(withPackageJson({ engines: undefined }))).toContain("package.json has no engines.node");
});

test("a missing packageManager is reported", () => {
  expect(problems(withPackageJson({ packageManager: undefined }))).toContain(
    "package.json has no packageManager; it must be pnpm@x.y.z",
  );
});

test("a packageManager that is not an exact pnpm version is reported", () => {
  for (const value of ["pnpm@^12.15.0", "pnpm@latest", "pnpm", "npm@10.9.2", "yarn@4.5.0"]) {
    expect(problems(withPackageJson({ packageManager: value })), value).toContain(
      `packageManager "${value}" is not an exact pnpm version (pnpm@x.y.z)`,
    );
  }
});

test("a running pnpm that differs from packageManager is reported", () => {
  expect(problems({ pnpmVersion: "11.0.0" })).toContain("The running pnpm is 11.0.0, but packageManager pins 12.15.0");
});

test("a non-exact dependency version is reported with the package name", () => {
  for (const spec of nonExactSpecs) {
    expect(problems(withPackageJson({ dependencies: { "left-pad": spec } })), spec).toContain(
      `dependencies.left-pad: "${spec}" is not an exact version`,
    );
  }
});

test("a non-exact devDependency version is reported with the package name", () => {
  for (const spec of nonExactSpecs) {
    expect(problems(withPackageJson({ devDependencies: { "left-pad": spec } })), spec).toContain(
      `devDependencies.left-pad: "${spec}" is not an exact version`,
    );
  }
});

test("exact and prerelease versions are accepted", () => {
  expect(
    checkToolchain({
      ...goodInput,
      ...withPackageJson({ dependencies: { "left-pad": "1.2.3" }, devDependencies: { "right-pad": "1.2.3-beta.1" } }),
    }),
  ).toEqual([]);
});

test("a minimumReleaseAgeExclude entry is reported", () => {
  const workspaceYaml = `${goodWorkspace}minimumReleaseAgeExclude:\n  - left-pad\n`;
  expect(problems({ workspaceYaml })).toContain(
    "pnpm-workspace.yaml has minimumReleaseAgeExclude; no package may skip the release age",
  );
});

test("an allowBuilds value of true without an exemption is reported", () => {
  const workspaceYaml = goodWorkspace.replace("esbuild: false", "esbuild: true");
  expect(problems({ workspaceYaml })).toContain(
    "pnpm-workspace.yaml: allowBuilds.esbuild is true, and no exemption row of the rule matrix lists it",
  );
});

test("a quoted scoped allowBuilds value of true without an exemption is reported", () => {
  const workspaceYaml = goodWorkspace.replace("  esbuild: false", '  "@scope/native": true');
  expect(problems({ workspaceYaml })).toContain(
    "pnpm-workspace.yaml: allowBuilds.@scope/native is true, and no exemption row of the rule matrix lists it",
  );
});

test("an allowBuilds value of true listed by an exemption row passes", () => {
  const workspaceYaml = goodWorkspace.replace("esbuild: false", "esbuild: true");
  expect(checkToolchain({ ...goodInput, workspaceYaml, allowBuildsExemptions: ["esbuild"] })).toEqual([]);
});

const withEsbuild = (setting: string): string => goodWorkspace.replace("  esbuild: false", setting);

test("an allowBuilds value of true behind a comment or in another case is reported", () => {
  for (const setting of ["  esbuild: true  # needed for the binary", "  esbuild: True", "  esbuild: TRUE"]) {
    expect(problems({ workspaceYaml: withEsbuild(setting) }), setting).toContain(
      "pnpm-workspace.yaml: allowBuilds.esbuild is true, and no exemption row of the rule matrix lists it",
    );
  }
});

test("an allowBuilds value that is not the boolean false is reported", () => {
  expect(problems({ workspaceYaml: withEsbuild('  esbuild: "false"') })).toContain(
    'pnpm-workspace.yaml: allowBuilds.esbuild is ""false"", not false',
  );
  expect(problems({ workspaceYaml: withEsbuild("  esbuild: *builds") })).toContain(
    'pnpm-workspace.yaml: allowBuilds.esbuild is "*builds", not false',
  );
  expect(problems({ workspaceYaml: withEsbuild("  - esbuild") })).toContain(
    'pnpm-workspace.yaml: allowBuilds holds "- esbuild", which is not a "<package>: false" entry',
  );
  expect(problems({ workspaceYaml: goodWorkspace.replace("allowBuilds:", "allowBuilds: *builds") })).toContain(
    'pnpm-workspace.yaml: allowBuilds is "*builds", not a block mapping of packages to false',
  );
});

test("a flow allowBuilds mapping is reported", () => {
  for (const mapping of ["{ esbuild: false, sharp: true }", "{}"]) {
    const workspaceYaml = goodWorkspace.replace("allowBuilds:", `allowBuilds: ${mapping}`);
    expect(problems({ workspaceYaml }), mapping).toContain(
      `pnpm-workspace.yaml: allowBuilds is "${mapping}", not a block mapping of packages to false`,
    );
  }
});

const unreadableTopLevelLines = [
  String.raw`"minimumRelease\x41ge": 0`,
  "'minimumReleaseAge': 0",
  "!!str dangerouslyAllowAllBuilds: true",
  "<<: { dangerouslyAllowAllBuilds: true }",
  "? minimumReleaseAge",
  ": 0",
  "&release minimumReleaseAge: 0",
  "*release : 0",
  "{ minimumReleaseAge: 0 }",
  "minimum-release-age: 0",
  "---",
  "%YAML 1.2",
];

test("a top-level line that is not a key of letters only is reported, whatever YAML spelling it uses", () => {
  for (const line of unreadableTopLevelLines) {
    expect(problems({ workspaceYaml: `${goodWorkspace}${line}\n` }), line).toContain(
      `pnpm-workspace.yaml: "${line}" is not a top-level key of letters only, so the check cannot read it`,
    );
  }
});

test("a top-level key the check does not read is reported", () => {
  expect(problems({ workspaceYaml: `${goodWorkspace}resolutionMode: highest\n` })).toContain(
    'pnpm-workspace.yaml: the top-level key "resolutionMode" is not one the check reads ' +
      "(allowBuilds, strictDepBuilds, engineStrict, savePrefix)",
  );
});

test("an allowBuilds entry whose key the check cannot read is reported", () => {
  for (const setting of [String.raw`  "esb\x75ild": true`, "  !!str esbuild: true", "  <<: *builds", "  ? esbuild"]) {
    expect(problems({ workspaceYaml: withEsbuild(setting) }), setting).toContain(
      `pnpm-workspace.yaml: allowBuilds holds "${setting.trim()}", which is not a "<package>: false" entry`,
    );
  }
});

test("an allowBuilds value written as an anchor or an alias is reported", () => {
  for (const value of ["&off false", "*off"]) {
    expect(problems({ workspaceYaml: withEsbuild(`  esbuild: ${value}`) }), value).toContain(
      `pnpm-workspace.yaml: allowBuilds.esbuild is "${value}", not false`,
    );
  }
});

test("a known key with a value or a nested line the check cannot read is reported", () => {
  expect(problems({ workspaceYaml: goodWorkspace.replace("engineStrict: true", "engineStrict: &on true") })).toContain(
    'pnpm-workspace.yaml: engineStrict is "&on true", not a YAML boolean',
  );
  expect(problems({ workspaceYaml: `${goodWorkspace}  - minimumReleaseAge\n` })).toContain(
    'pnpm-workspace.yaml: savePrefix has the nested line "- minimumReleaseAge", which the check cannot read',
  );
});

test("a savePrefix that is not empty is reported", () => {
  for (const value of ['"^"', "~", "^"]) {
    expect(problems({ workspaceYaml: goodWorkspace.replace('savePrefix: ""', `savePrefix: ${value}`) })).toContain(
      `pnpm-workspace.yaml: savePrefix is "${value}", not empty`,
    );
  }
});

test("a dangerouslyAllowAllBuilds setting is reported", () => {
  expect(problems({ workspaceYaml: `${goodWorkspace}dangerouslyAllowAllBuilds: true\n` })).toContain(
    "pnpm-workspace.yaml sets dangerouslyAllowAllBuilds; every build script needs its own allowBuilds decision",
  );
});

test("a strictDepBuilds that is missing or not true is reported", () => {
  const message =
    "pnpm-workspace.yaml must set strictDepBuilds: true, so a build script with no decision fails the install";
  expect(
    problems({ workspaceYaml: goodWorkspace.replace("strictDepBuilds: true", "strictDepBuilds: false") }),
  ).toContain(
    'pnpm-workspace.yaml: strictDepBuilds is "false", not true; a build script with no decision must fail the install',
  );
  expect(problems({ workspaceYaml: goodWorkspace.replace("strictDepBuilds: true", "") })).toContain(message);
});

test("a minimumReleaseAge setting is reported", () => {
  expect(problems({ workspaceYaml: `${goodWorkspace}minimumReleaseAge: 0  # skip the wait\n` })).toContain(
    "pnpm-workspace.yaml sets minimumReleaseAge; the release age keeps its default",
  );
});

test("allowBuilds exemptions are read from the exemption rows of the install-script rule", () => {
  const matrix = [
    "## Exemptions",
    "",
    "| ID | Path glob | Exact text | Reason | Rule ID |",
    "| --- | --- | --- | --- | --- |",
    '| <a id="fx-01"></a>FX-01 | `src/frontend/user-app/pnpm-workspace.yaml` | `esbuild: true` | Needs its binary ' +
      "| [F-10](#f-10) |",
    '| <a id="fx-02"></a>FX-02 | `src/frontend/user-app/pnpm-workspace.yaml` | `sharp: true` | Another rule ' +
      "| [F-09](#f-09) |",
    '| <a id="fx-03"></a>FX-03 | `src/frontend/user-app/src/**` | `fsevents: true` | Wrong file | [F-10](#f-10) |',
    "",
  ].join("\n");
  expect(allowBuildsExemptionsOf(matrix, "src/frontend/user-app")).toEqual(["esbuild"]);
});
