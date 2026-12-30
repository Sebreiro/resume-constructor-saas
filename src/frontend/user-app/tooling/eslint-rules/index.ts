import { maxBodyLines } from "./max-body-lines.ts";
import { maxOptionalProps } from "./max-optional-props.ts";
import { noBodyComments } from "./no-body-comments.ts";
import { noLiteralText } from "./no-literal-text.ts";

/**
 * The app's local ESLint plugin, registered as `local` in `eslint.config.ts`: the rules that no published plugin
 * enforces the same way, which are the two that mirror the backend's member-body rules, the component prop cap, and
 * the rule that keeps screen text out of components and in the translation files.
 */
export const localRulesPlugin = {
  meta: { name: "local" },
  rules: {
    "max-body-lines": maxBodyLines,
    "max-optional-props": maxOptionalProps,
    "no-body-comments": noBodyComments,
    "no-literal-text": noLiteralText,
  },
};
