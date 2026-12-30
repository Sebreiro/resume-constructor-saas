import { ESLintUtils } from "@typescript-eslint/utils";

const rulesDocument =
  "https://github.com/Sebreiro/resume-constructor-saas/blob/main/src/frontend/user-app/docs/rules.md";

const ruleHeadings = new Map<string, string>([
  ["max-body-lines", "function-bodies-of-60-lines-or-fewer"],
  ["max-optional-props", "components-have-at-most-3-optional-props-of-their-own"],
  ["no-body-comments", "no-comments-inside-function-bodies"],
  ["no-literal-text", "screen-text-lives-in-the-translation-files"],
]);

/**
 * Creates a rule of the app's local ESLint plugin. The rule's docs URL points at its heading in `docs/rules.md`.
 */
export const createRule = ESLintUtils.RuleCreator((name) => `${rulesDocument}#${ruleHeadings.get(name) ?? name}`);
