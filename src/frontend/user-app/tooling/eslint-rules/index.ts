import { maxBodyLines } from "./max-body-lines.ts";
import { maxOptionalProps } from "./max-optional-props.ts";
import { noBodyComments } from "./no-body-comments.ts";

/**
 * The app's local ESLint plugin, registered as `local` in `eslint.config.ts`: the rules that no published plugin
 * enforces the same way, which are the two that mirror the backend's member-body rules and the component prop cap.
 */
export const localRulesPlugin = {
  meta: { name: "local" },
  rules: {
    "max-body-lines": maxBodyLines,
    "max-optional-props": maxOptionalProps,
    "no-body-comments": noBodyComments,
  },
};
