import { join } from "node:path";
import eslintReact from "@eslint-react/eslint-plugin";
import stylistic from "@stylistic/eslint-plugin";
import tanstackQuery from "@tanstack/eslint-plugin-query";
import type { ESLint, Linter } from "eslint";
import { defineConfig } from "eslint/config";
import boundariesExports from "eslint-plugin-boundaries";
import checkFile from "eslint-plugin-check-file";
import jsdoc from "eslint-plugin-jsdoc";
import reactHooks from "eslint-plugin-react-hooks";
import tsdoc from "eslint-plugin-tsdoc";
import tseslint from "typescript-eslint";
import { localRulesPlugin } from "./tooling/eslint-rules/index.ts";

const maxLineLength = 120;

/**
 * The one file through which a module is reached from outside it.
 */
const moduleIndex = "index.ts";

/**
 * The tool configs that their tools read through a default export.
 */
const defaultExportConfigs = [
  "eslint.config.ts",
  "orval.config.ts",
  "playwright.config.ts",
  "vite.config.ts",
  "vitest.config.ts",
];

/**
 * The packages of the translation library, which only the shared i18n module imports.
 */
const translationLibraryPackages = ["i18next", "react-i18next"];

const translationLibraryMessage =
  "Import the translation API from @/shared/i18n: only that module imports the translation library.";

const translationLibraryNames = translationLibraryPackages.join("|");

/**
 * The selector of an `import()` call whose path is a translation library package or a sub-path of one. The slash is
 * written as `\u002F`, because a regular expression of a selector cannot hold a slash.
 */
const translationLibraryImportCall = `ImportExpression[source.value=/^(${translationLibraryNames})(\\u002F|$)/]`;

const editorPackagesMessage =
  "Edit a formatted text through @/shared/formatted-text: only that module imports the editor packages.";

/**
 * The selector of an `import()` call whose path is an editor package, by name or by sub-path.
 */
const editorPackagesImportCall = "ImportExpression[source.value=/^(@tiptap\\u002F|prosemirror-)/]";

const rawHtmlMessage = "Show a text as React elements: HTML written into the page can run code that a user typed.";

/**
 * The selectors of every spelling that writes raw HTML into the page: the React prop as an attribute and as an object
 * key, an assignment to the HTML of an element and the call that inserts HTML, each by name and in brackets.
 */
const rawHtmlSelectors = [
  'JSXAttribute[name.name="dangerouslySetInnerHTML"]',
  'Property[key.name="dangerouslySetInnerHTML"]',
  'Property[key.value="dangerouslySetInnerHTML"]',
  "AssignmentExpression[left.property.name=/^(inner|outer)HTML$/]",
  "AssignmentExpression[left.property.value=/^(inner|outer)HTML$/]",
  'CallExpression[callee.property.name="insertAdjacentHTML"]',
  'CallExpression[callee.property.value="insertAdjacentHTML"]',
];

/**
 * The files under `src/` that are for the component tests only: the tests, and the harnesses and cases they share.
 * `tsconfig.app.json` leaves the same files out of the production type check, and `vitest.config.ts` leaves them out
 * of the coverage.
 */
const testOnlyFiles = [
  "src/**/*.test.{ts,tsx}",
  "src/app/app-harness.tsx",
  "src/features/library/item-form-cases.tsx",
  "src/features/library/library-test-page.tsx",
  "src/features/library/section-cases.tsx",
  "src/features/resumes/composer-test-page.tsx",
  "src/features/resumes/resumes-test-page.tsx",
  "src/shared/testing/**/*.{ts,tsx}",
];

const testHelpersMessage = "Only the files for the component tests import @/shared/testing: its code is not for users.";

/**
 * The selector of an `import()` call whose path is the module of the test helpers, by its alias or from beside it.
 */
const testHelpersImportCall = "ImportExpression[source.value=/(^\\.\\.|(^|\\u002F)shared)\\u002Ftesting(\\u002F|$)/]";

/**
 * The files of the module that knows what a resume shows. It depends on nothing, so it can run anywhere.
 */
const resumeModuleFiles = "src/shared/resume/**/*.{ts,tsx}";

const resumeModuleMessage =
  "Hand it to the function as a value: src/shared/resume imports only its own files and sees no clock and no browser.";

/**
 * The paths that do not stay in the folder of the module: every one that does not start with a dot and a slash, and
 * every one that climbs out later.
 */
const outsideTheFolder = String.raw`^(?!\./)|/\.\.(/|$)`;

/**
 * The objects by which a function can learn what was not given to it: the time, chance, the browser and its stores.
 */
const outsideWorldGlobals = [
  "Date",
  "crypto",
  "performance",
  "window",
  "document",
  "navigator",
  "location",
  "localStorage",
  "sessionStorage",
  "fetch",
  "console",
  "globalThis",
  "self",
  "setTimeout",
  "setInterval",
  "queueMicrotask",
  "requestAnimationFrame",
];

/**
 * A ban on the paths of imports: a list of globs, or one regular expression.
 */
type PathPattern =
  { readonly group: string[]; readonly message: string } | { readonly regex: string; readonly message: string };

/**
 * What one ban adds to the lists of `no-restricted-imports` and `no-restricted-syntax`.
 */
interface SourceBan {
  readonly paths: readonly { readonly name: string; readonly message: string }[];
  readonly patterns: readonly PathPattern[];
  readonly syntax: readonly { readonly selector: string; readonly message: string }[];
}

const translationLibraryBan: SourceBan = {
  paths: translationLibraryPackages.map((name) => ({ name, message: translationLibraryMessage })),
  patterns: [{ group: translationLibraryPackages.map((name) => `${name}/*`), message: translationLibraryMessage }],
  syntax: [{ selector: translationLibraryImportCall, message: translationLibraryMessage }],
};

const editorPackagesBan: SourceBan = {
  paths: [],
  patterns: [{ group: ["@tiptap/*", "prosemirror-*"], message: editorPackagesMessage }],
  syntax: [{ selector: editorPackagesImportCall, message: editorPackagesMessage }],
};

const rawHtmlBan: SourceBan = {
  paths: [],
  patterns: [],
  syntax: rawHtmlSelectors.map((selector) => ({ selector, message: rawHtmlMessage })),
};

const testHelpersBan: SourceBan = {
  paths: [],
  patterns: [{ group: ["**/shared/testing", "../testing"], message: testHelpersMessage }],
  syntax: [{ selector: testHelpersImportCall, message: testHelpersMessage }],
};

const resumeModuleBan: SourceBan = {
  paths: [],
  patterns: [{ regex: outsideTheFolder, message: resumeModuleMessage }],
  syntax: ["ImportExpression", "TSImportType"].map((selector) => ({ selector, message: resumeModuleMessage })),
};

/**
 * Builds the two rules of a block from its bans. A later block replaces the options of an earlier one, so each file
 * of `src/` is in one block only, and the block of a module that may do one thing repeats every other ban.
 *
 * @param bans - The bans that hold in the block.
 * @returns Both rules at `error` with the lists of all the bans.
 */
const banRules = (bans: readonly SourceBan[]): Linter.RulesRecord => ({
  "no-restricted-imports": [
    "error",
    { paths: bans.flatMap(({ paths }) => paths), patterns: bans.flatMap(({ patterns }) => patterns) },
  ],
  "no-restricted-syntax": ["error", ...bans.flatMap(({ syntax }) => syntax)],
});

/**
 * Builds the blocks of a part of `src/`: one for its production files, which holds every ban, and one for its files of
 * {@link testOnlyFiles}, which holds the bans for every file only.
 *
 * @param name - The name of the block of the production files; the other block adds `-in-tests`.
 * @param part - The glob of the files, and the globs of the parts that have blocks of their own.
 * @param bans - The bans that hold in every file of the part.
 * @param productionBans - The bans that hold in its production files only, the one on the test helpers among them.
 * @returns Both blocks.
 */
const sourceBlocks = (
  name: string,
  part: { readonly files: string; readonly ignores?: readonly string[] },
  bans: readonly SourceBan[],
  productionBans: readonly SourceBan[] = [testHelpersBan],
): Linter.Config[] => {
  const ignores = [...(part.ignores ?? [])];
  return [
    {
      name,
      files: [part.files],
      ignores: [...ignores, ...testOnlyFiles],
      rules: banRules([...bans, ...productionBans]),
    },
    {
      name: `${name}-in-tests`,
      files: testOnlyFiles.map((testFiles) => [part.files, testFiles]),
      ...(ignores.length === 0 ? {} : { ignores }),
      rules: banRules(bans),
    },
  ];
};

const isPlugin = (value: unknown): value is ESLint.Plugin =>
  typeof value === "object" && value !== null && "rules" in value && "meta" in value;

/**
 * Checks at run time that a value is an ESLint plugin and returns it typed as one, for the two plugins whose static
 * types do not match `ESLint.Plugin`. eslint-plugin-boundaries is CommonJS and its `module.exports` is the plugin
 * itself, while its type declarations describe an ES module with a `default` export, so under NodeNext TypeScript
 * types the default import as that whole module. The app's local plugin is built with `@typescript-eslint/utils`,
 * whose rule types differ from ESLint's own rule types.
 *
 * @param name - The plugin's name, for the error message.
 * @param value - The imported plugin object.
 * @returns The plugin.
 */
const asPlugin = (name: string, value: unknown): ESLint.Plugin => {
  if (!isPlugin(value)) {
    throw new Error(`${name} did not load as an ESLint plugin.`);
  }
  return value;
};

const boundaries = asPlugin("eslint-plugin-boundaries", boundariesExports);

const localRules = asPlugin("the local plugin in tooling/eslint-rules", localRulesPlugin);

const isOff = (severity: Linter.RuleSeverity): boolean => severity === "off" || severity === 0;

const raiseToError = (entry: Linter.RuleEntry | undefined): Linter.RuleEntry | undefined => {
  if (entry === undefined) {
    return undefined;
  }
  if (Array.isArray(entry)) {
    const options: unknown[] = entry.slice(1);
    return isOff(entry[0]) ? entry : ["error", ...options];
  }
  return isOff(entry) ? entry : "error";
};

/**
 * Raises every rule a shared preset enables to `error`, so no rule of this config is a warning. A rule the preset
 * turns off stays off.
 */
const enabledRulesAsErrors = <T extends { readonly rules?: Partial<Linter.RulesRecord> | undefined }>(config: T): T =>
  config.rules === undefined
    ? config
    : {
        ...config,
        rules: Object.fromEntries(Object.entries(config.rules).map(([id, entry]) => [id, raiseToError(entry)])),
      };

export default defineConfig(
  {
    name: "user-app/ignores",
    ignores: [
      "src/api/generated/**",
      "public-dev/mockServiceWorker.js",
      "dist/**",
      "coverage/**",
      "playwright-report/**",
      "test-results/**",
      "blob-report/**",
      ".vitest/**",
      "proofs/**",
    ],
  },
  {
    name: "user-app/linter-options",
    linterOptions: {
      reportUnusedDisableDirectives: "error",
      reportUnusedInlineConfigs: "error",
    },
  },
  {
    name: "user-app/typescript",
    files: ["**/*.{ts,tsx}"],
    extends: [...tseslint.configs.strictTypeChecked, ...tseslint.configs.stylisticTypeChecked].map(
      enabledRulesAsErrors,
    ),
    languageOptions: {
      parserOptions: {
        projectService: true,
        tsconfigRootDir: import.meta.dirname,
      },
    },
    plugins: {
      "@stylistic": stylistic,
      jsdoc,
      tsdoc,
    },
    rules: {
      "no-restricted-exports": [
        "error",
        {
          restrictDefaultExports: {
            direct: true,
            named: true,
            defaultFrom: true,
            namedFrom: true,
            namespaceFrom: true,
          },
        },
      ],
      "jsdoc/require-jsdoc": [
        "error",
        {
          publicOnly: true,
          require: {
            FunctionDeclaration: true,
            ClassDeclaration: true,
            ArrowFunctionExpression: false,
            FunctionExpression: false,
            MethodDefinition: false,
          },
          contexts: [
            "ExportNamedDeclaration > VariableDeclaration",
            "ExportNamedDeclaration > TSTypeAliasDeclaration",
            "ExportNamedDeclaration > TSInterfaceDeclaration",
          ],
        },
      ],
      "tsdoc/syntax": "error",
      "@typescript-eslint/no-non-null-assertion": "error",
      "@stylistic/max-len": [
        "error",
        {
          code: maxLineLength,
          comments: maxLineLength,
          tabWidth: 2,
          ignoreUrls: false,
          ignoreStrings: false,
          ignoreTemplateLiterals: false,
          ignoreRegExpLiterals: false,
          ignoreComments: false,
          ignoreTrailingComments: false,
        },
      ],
    },
  },
  {
    name: "user-app/tool-config-default-exports",
    files: defaultExportConfigs,
    rules: {
      "no-restricted-exports": "off",
    },
  },
  {
    name: "user-app/module-indexes",
    files: ["src/**/index.{ts,tsx}"],
    plugins: {
      "check-file": checkFile,
    },
    rules: {
      "check-file/filename-blocklist": [
        "error",
        {
          "src/**/index.tsx": "index.ts",
          "src/{index.ts,!(api)/index.ts}": "index.ts",
          "src/api/*/**/index.ts": "index.ts",
          "src/app/**/index.ts": "index.ts",
          "src/{features,shared}/*/*/**/index.ts": "index.ts",
        },
        {
          errorMessage:
            'The index file "{{ target }}" matches "{{ pattern }}": a module has one index.ts, at its root ' +
            "(src/api/, src/features/<name>/, src/shared/<name>/), and the app shell has none.",
        },
      ],
    },
  },
  {
    name: "user-app/test-placement",
    files: ["src/**/*.spec.{ts,tsx}", "e2e/**/*.test.{ts,tsx}"],
    plugins: {
      "check-file": checkFile,
    },
    rules: {
      "check-file/filename-blocklist": [
        "error",
        {
          "src/**/*.spec.{ts,tsx}": "*.test.{ts,tsx}",
          "e2e/**/*.test.{ts,tsx}": "*.spec.ts",
        },
        {
          errorMessage:
            'The test file "{{ target }}" matches "{{ pattern }}": component tests are *.test.ts(x) beside their ' +
            "file under src/, and browser tests are *.spec.ts under e2e/.",
        },
      ],
    },
  },
  {
    name: "user-app/file-names",
    files: ["**/*.{ts,tsx}"],
    plugins: {
      "check-file": checkFile,
    },
    rules: {
      "check-file/filename-naming-convention": [
        "error",
        { "**/*.{ts,tsx}": "KEBAB_CASE" },
        { ignoreMiddleExtensions: true },
      ],
      "check-file/folder-naming-convention": [
        "error",
        {
          "src/**/": "KEBAB_CASE",
          "e2e/**/": "KEBAB_CASE",
          "tooling/**/": "KEBAB_CASE",
          "proofs/**/": "KEBAB_CASE",
        },
      ],
    },
  },
  {
    name: "user-app/boundaries",
    files: ["src/**/*.{ts,tsx}"],
    plugins: {
      boundaries,
    },
    settings: {
      "import/resolver": {
        typescript: {
          project: join(import.meta.dirname, "tsconfig.json"),
        },
      },
      "boundaries/root-path": import.meta.dirname,
      "boundaries/include": ["src/**/*"],
      "boundaries/elements": [
        { type: "generated", pattern: "src/api/generated" },
        { type: "api", pattern: "src/api" },
        { type: "app", pattern: "src/app" },
        { type: "feature", pattern: "src/features/*", capture: ["name"] },
        { type: "shared", pattern: "src/shared/*", capture: ["name"] },
      ],
    },
    rules: {
      "boundaries/no-unknown-files": "error",
      "boundaries/no-unknown-dependencies": "error",
      "boundaries/dependencies": [
        "error",
        {
          default: "disallow",
          policies: [
            {
              from: { element: { type: "app" } },
              allow: { to: { element: { type: ["feature", "shared", "api"], fileInternalPath: moduleIndex } } },
            },
            {
              from: { element: { type: "feature" } },
              allow: { to: { element: { type: ["shared", "api"], fileInternalPath: moduleIndex } } },
            },
            {
              from: { element: { type: "shared" } },
              allow: { to: { element: { type: ["shared", "api"], fileInternalPath: moduleIndex } } },
            },
            {
              from: { element: { type: "api" } },
              allow: { to: { element: { type: "generated" } } },
            },
            {
              from: { element: { type: "generated" } },
              allow: { to: { element: { type: ["api", "generated"] } } },
            },
          ],
        },
      ],
    },
  },
  sourceBlocks(
    "user-app/i18n-imports",
    {
      files: "src/**/*.{ts,tsx}",
      ignores: ["src/shared/i18n/**", "src/shared/formatted-text/**", "src/shared/resume/**"],
    },
    [translationLibraryBan, editorPackagesBan, rawHtmlBan],
  ),
  sourceBlocks("user-app/i18n-module", { files: "src/shared/i18n/**/*.{ts,tsx}" }, [editorPackagesBan, rawHtmlBan]),
  sourceBlocks("user-app/formatted-text-module", { files: "src/shared/formatted-text/**/*.{ts,tsx}" }, [
    translationLibraryBan,
    rawHtmlBan,
  ]),
  sourceBlocks(
    "user-app/resume-module",
    { files: resumeModuleFiles },
    [translationLibraryBan, editorPackagesBan, rawHtmlBan],
    [testHelpersBan, resumeModuleBan],
  ),
  {
    name: "user-app/resume-module-world",
    files: [resumeModuleFiles],
    ignores: testOnlyFiles,
    rules: {
      "no-restricted-globals": [
        "error",
        ...outsideWorldGlobals.map((name) => ({ name, message: resumeModuleMessage })),
      ],
      "no-restricted-properties": ["error", { object: "Math", property: "random", message: resumeModuleMessage }],
    },
  },
  {
    name: "user-app/function-bodies",
    files: ["*.config.ts", "src/**/*.{ts,tsx}", "e2e/**/*.{ts,tsx}", "tooling/**/*.{ts,tsx}"],
    plugins: {
      local: localRules,
    },
    rules: {
      "local/max-body-lines": "error",
      "local/no-body-comments": "error",
    },
  },
  {
    name: "user-app/components",
    files: ["src/**/*.{ts,tsx}"],
    plugins: {
      local: localRules,
    },
    rules: {
      "local/max-optional-props": "error",
    },
  },
  {
    name: "user-app/literal-text",
    files: ["src/**/*.tsx"],
    ignores: ["src/**/*.test.tsx", "src/api/generated/**"],
    plugins: {
      local: localRules,
    },
    rules: {
      "local/no-literal-text": "error",
    },
  },
  {
    name: "user-app/react",
    files: ["src/**/*.{ts,tsx}"],
    extends: [
      enabledRulesAsErrors(eslintReact.configs["recommended-type-checked"]),
      enabledRulesAsErrors(reactHooks.configs.flat["recommended-latest"]),
      ...tanstackQuery.configs["flat/recommended"].map(enabledRulesAsErrors),
    ],
  },
);
