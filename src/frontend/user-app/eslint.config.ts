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
  {
    name: "user-app/i18n-imports",
    files: ["src/**/*.{ts,tsx}"],
    ignores: ["src/shared/i18n/**"],
    rules: {
      "no-restricted-imports": [
        "error",
        {
          paths: translationLibraryPackages.map((name) => ({ name, message: translationLibraryMessage })),
          patterns: [
            {
              group: translationLibraryPackages.map((name) => `${name}/*`),
              message: translationLibraryMessage,
            },
          ],
        },
      ],
      "no-restricted-syntax": ["error", { selector: translationLibraryImportCall, message: translationLibraryMessage }],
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
